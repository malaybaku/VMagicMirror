using System.Collections.Generic;
using System.Windows.Forms;
using Baku.VMagicMirror.Installer;
using R3;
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
        private DeviceTextureController _textures;

        [Inject]
        public void Initialize(IDevicesRoot parent, DeviceTextureController textures)
        {
            transform.parent = parent.Transform;
            _textures = textures;
            var material = textures.GetMaterial(DeviceTexture.Key);
            GetComponent<MeshRenderer>().sharedMaterial = material;
            rightHandMeshFilter.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private void Start()
        {
            if (_leftMesh == null) return;
            var projection = new KeyboardTextureProjection(
                _leftMesh, GetComponent<MeshFilter>(), _rightMesh, rightHandMeshFilter);
            var material = _textures.GetMaterial(DeviceTexture.Key);
            _textures.EntireKeyboardTexture
                .Subscribe(texture => projection.Apply(material, texture))
                .AddTo(this);
        }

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

        // 隣り合う列の中心間隔を1単位とし、現在のキーボードの拡縮と回転を反映する。
        public Vector3 KeyUnitsToWorldOffset(Vector3 offset) => transform.TransformVector(offset * geometry.pitch.x);

        public KeyTargetData GetKeyTargetData(string key, KeyboardUsage usage = KeyboardUsage.BothHands)
            => GetKeyTargetData(KeyboardKeyMapper.Resolve(key, usage).Id);

        internal KeyTargetData GetKeyTargetData(Keys id)
        {
            var key = KeyboardLayout.KeysById[id];
            var pose = _keys[id];
            var t = transform;
            return new KeyTargetData(key.Id, key.Finger, t.TransformPoint(pose.position), t.rotation * pose.rotation);
        }

        // 非打鍵指の直下にあるキーを探す。キー間の隙間は近い側の面として扱う。
        internal bool TryGetSurface(Vector3 pad, KeyboardUsage usage, out Vector3 point, out Vector3 normal)
        {
            var t = transform;
            var local = t.InverseTransformPoint(pad);
            var nearest = float.PositiveInfinity;
            var surface = default(Pose);
            foreach (var pair in _keys)
            {
                var delta = pair.Value.position - local;
                var distance = delta.x * delta.x + delta.z * delta.z;
                if (distance >= nearest || !usage.Includes(KeyboardLayout.KeysById[pair.Key].IsLeft)) continue;
                nearest = distance;
                surface = pair.Value;
            }
            point = t.TransformPoint(surface.position);
            normal = t.rotation * surface.up;
            return nearest < geometry.pitch.sqrMagnitude * 0.36f;
        }

        // 指ボーンがない場合の従来の手首用補正。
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
