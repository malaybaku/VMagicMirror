using System.Collections.Generic;
using System.Windows.Forms;
using Baku.VMagicMirror.Installer;
using UnityEngine;
using Zenject;

namespace Baku.VMagicMirror
{
    [RequireComponent(typeof(MeshFilter))]
    public sealed class KeyboardProvider : MonoBehaviour
    {
        [SerializeField] private Transform keyPrefab = null;
        [SerializeField] private MeshFilter rightHandMeshFilter = null;
        [SerializeField] private Vector3 initialPosition = Vector3.zero;
        [SerializeField] private Vector3 initialRotation = Vector3.zero;
        [SerializeField] private float initialScale = 0.5f;
        
        [SerializeField] private KeyboardGeometry geometry = new();

        private KeyboardVisibilityView _visibilityView = null;
        public KeyboardVisibilityView GetVisibilityView()
        {
            if (_visibilityView == null)
            {
                _visibilityView = GetComponent<KeyboardVisibilityView>();
            }
            return _visibilityView;
        }
        
        public Pose GetPose() => new(transform.position, transform.rotation);

        // 起動時と体格補正時で、同じキーボードの傾きを使う。
        public Quaternion InitialRotation => Quaternion.Euler(initialRotation);
        
        private readonly Dictionary<Keys, Pose> _keys = new();
        private Mesh _leftMesh;
        private Mesh _rightMesh;

        [Inject]
        public void Initialize(IDevicesRoot parent) => transform.parent = parent.Transform;

        private void Awake()
        {
            if (keyPrefab != null)
            {
                InitializeKeys();
                
                var t = transform;
                t.position = initialPosition;
                t.localRotation = InitialRotation;
                t.localScale = Vector3.one * initialScale;
            }
        }

#if UNITY_EDITOR
        private void OnValidate() => geometry?.Validate();

        private void OnDrawGizmosSelected()
        {
            foreach (var key in KeyboardLayout.KeysById.Values)
            {
                var pose = GetLocalPose(key);
                var position = transform.TransformPoint(pose.position);
                Gizmos.color = key.IsLeft ? Color.cyan : Color.yellow;
                Gizmos.DrawRay(position, transform.rotation * pose.up * 0.012f);
                Gizmos.DrawLine(position, position + FingerNumberToOffset(key.Finger));
                UnityEditor.Handles.Label(position, key.Id.ToString());
            }
        }
#endif

        public Pose GetLocalPose(KeyboardKey key) => geometry.GetLocalPose(key);

        private void InitializeKeys()
        {
            var builder = new KeyboardMeshBuilder(keyPrefab);
            foreach (var key in KeyboardLayout.KeysById.Values)
            {
                var pose = GetLocalPose(key);
                _keys.Add(key.Id, pose);
                builder.Add(pose, key.IsLeft);
            }

            (_leftMesh, _rightMesh) = builder.Build();
            GetComponent<MeshFilter>().sharedMesh = _leftMesh;
            rightHandMeshFilter.sharedMesh = _rightMesh;
            var material = HIDMaterialUtil.Instance.GetKeyMaterial();
            GetComponent<MeshRenderer>().sharedMaterial = material;
            rightHandMeshFilter.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private void OnDestroy()
        {
            Destroy(_leftMesh);
            Destroy(_rightMesh);
        }

        /// <summary>
        /// キーボードのワールド回転を取得します。
        /// </summary>
        /// <returns></returns>
        public Quaternion GetKeyboardRotation() => transform.rotation;

        /// <summary>キーボード座標での前方向ワールド座標ベースで取得します。</summary>
        public Vector3 KeyboardForward => transform.forward;
        /// <summary>キーボード座標での上方向をワールド座標ベースで取得します。</summary>
        public Vector3 KeyboardUp => transform.up;

        public KeyTargetData GetKeyTargetData(string key, bool isLeftHandOnly = false)
            => GetKeyTargetData(KeyboardKeyMapper.Resolve(key, isLeftHandOnly).Id);

        internal KeyTargetData GetKeyTargetData(Keys id)
        {
            var key = KeyboardLayout.KeysById[id];
            var pose = _keys[id];
            var t = transform;
            return new KeyTargetData(key.Id, key.Finger, t.TransformPoint(pose.position), t.rotation * pose.rotation);
        }

        // 現行の手首用の補正はワールド座標で固定。キー表面の姿勢は指先用に別途保持する。
        private static Vector3 FingerNumberToOffset(int fingerNumber)
        {
            const float unit = 0.015f;
            var offset = fingerNumber switch
            {
                FingerConsts.LeftThumb or FingerConsts.LeftIndex or FingerConsts.RightLittle => -2,
                FingerConsts.RightRing => -1,
                FingerConsts.LeftRing => 1,
                FingerConsts.RightThumb or FingerConsts.RightIndex or FingerConsts.LeftLittle => 2,
                _ => 0,
            };
            return Vector3.right * (unit * offset);
        }

        public readonly struct KeyTargetData
        {
            public readonly Keys Id;
            public readonly int FingerNumber;
            public readonly Vector3 Position;
            public readonly Quaternion Rotation;
            public Vector3 Normal => Rotation * Vector3.up;
            public Vector3 Forward => Rotation * Vector3.forward;
            public Vector3 PositionWithOffset => Position + FingerNumberToOffset(FingerNumber);
            public bool IsLeftHand => FingerNumber < FingerConsts.RightThumb;

            public KeyTargetData(Keys id, int finger, Vector3 position, Quaternion rotation)
                => (Id, FingerNumber, Position, Rotation) = (id, finger, position, rotation);
        }
    }
}
