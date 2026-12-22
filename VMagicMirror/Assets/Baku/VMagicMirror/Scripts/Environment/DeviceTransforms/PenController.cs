using DG.Tweening;
using DG.Tweening.Core;
using DG.Tweening.Plugins.Options;
using R3;
using UnityEngine;
using Zenject;

namespace Baku.VMagicMirror
{
    /// <summary> ペンタブモードのときペンをいい感じに動かすやつ </summary>
    public class PenController : MonoBehaviour
    {
        private const float AnimationDuration = 0.3f;
        private const Ease AnimationEase = Ease.OutCubic;
        
        //厳格なペンの半分の長さ、に1mmだけオフセットをつけたもの。パーティクルを出すことを考慮して1mmだけずらします
        private const float ExactPenHalfLength = 0.0851f;
        //レイキャストでは少し大きな値にすることで、ペンがタブレットの手前に浮くようにする
        private const float RaycastPenHalfLength = 0.095f;
        
        [SerializeField] private Transform penRoot = null;
        [SerializeField] private MeshRenderer penMesh = null;

        private readonly struct Grip
        {
            public readonly Transform Wrist;
            public readonly Vector3 Offset;
            public readonly bool Valid;

            public Grip(Transform wrist, Transform index, Transform thumb)
            {
                Wrist = wrist;
                Valid = index != null && thumb != null;
                Offset = default;
                if (!Valid) return;

                // Tポーズで計測。人差し指の X に左右の符号が含まれる。
                var i = wrist.InverseTransformPoint(index.position);
                var t = wrist.InverseTransformPoint(thumb.position);
                Offset = new Vector3(i.x * 0.88f, i.y - Mathf.Abs(t.z) * 0.68f, i.z * 0.8f);
            }
        }

        private Grip _left;
        private Grip _right;
        private bool _leftHanded;
        private Grip Current => _leftHanded ? _left : _right;
        // X 軸まわりの回転は左右共通。
        private static readonly Quaternion GripRotation = Quaternion.AngleAxis(200f, Vector3.right);

        private bool _isVisible;
        private bool _handOnTablet;
        private bool _isPenVisible = true;
        private bool ShouldVisible => _handOnTablet && _isPenVisible && Current.Valid;

        private Collider _collider = null;
        
        private TweenerCore<Vector3, Vector3, VectorOptions> _tweener;

        [Inject]
        public void Initialize(IMessageReceiver receiver, IMessageSender sender, IVRMLoadable vrmLoadable,
            BodyMotionModeController motionMode)
        {
            receiver.AssignCommandHandler(VmmCommands.SetPenVisibility, message => SetDeviceVisibility(message.ToBoolean()));
            motionMode.IsLeftHanded.Subscribe(left =>
            {
                _leftHanded = left;
                // 消えかけのペンが反対の手に飛ばないよう、切り替え時は即座に隠す。
                HideImmediately();
                if (Current.Wrist != null) ReportSupport();
            }).AddTo(this);

            vrmLoadable.PreVrmLoaded += info =>
            {
                var bones = info.AvatarBones;
                _left = new Grip(bones.LeftHand, bones.LeftIndexIntermediate, bones.LeftThumbDistal);
                _right = new Grip(bones.RightHand, bones.RightIndexIntermediate, bones.RightThumbDistal);
                ReportSupport();
                UpdateVisibility();
            };

            vrmLoadable.VrmDisposing += () =>
            {
                HideImmediately();
                _left = _right = default;
                sender.SendCommand(MessageFactory.SetModelDoesNotSupportPen(false));
            };

            void ReportSupport() => sender.SendCommand(MessageFactory.SetModelDoesNotSupportPen(!Current.Valid));
        }

        private void HideImmediately()
        {
            _tweener?.Kill();
            _handOnTablet = _isVisible = false;
            penMesh.enabled = false;
        }

        /// <summary>
        /// ペンがめり込んではいけないペンタブのコライダーを割り当てます。
        /// </summary>
        /// <param name="penTabletCollider"></param>
        public void AssignPenTabletCollider(Collider penTabletCollider)
        {
            _collider = penTabletCollider;
        }
        
        // ペン単体について表示したいかどうか、というのを更新する。
        // NOTE: これにtrueを渡しても実際にペンタブモードになってなければペンは出ない。
        private void SetDeviceVisibility(bool visible)
        {
            _isPenVisible = visible;
            UpdateVisibility();
        }

        /// <summary>
        /// 利き手がペンタブの上にあるかどうか、という点から表示状態を更新します。
        /// </summary>
        /// <param name="isOn"></param>
        public void SetHandIsOnPenTablet(bool isOn)
        {
            _handOnTablet = isOn;
            UpdateVisibility();
        }

        public Vector3 GetTipPosition() => penRoot.position + penRoot.up * ExactPenHalfLength;

        // 手首の高さを保ったまま、ペン先の面内位置をカーソルに合わせる。
        internal Vector3 WristOffset(Quaternion rotation, Vector3 normal, float height)
        {
            if (!Current.Valid) return normal * height;
            var grip = rotation * Vector3.Scale(Current.Wrist.lossyScale, Current.Offset);
            var axis = rotation * GripRotation * Vector3.up;
            var distance = (height + Vector3.Dot(grip, normal)) / Mathf.Max(0.1f, -Vector3.Dot(axis, normal));
            var slide = Mathf.Max(0, RaycastPenHalfLength - distance);
            var tip = grip + axis * (ExactPenHalfLength - slide);
            return normal * height - Vector3.ProjectOnPlane(tip, normal);
        }
        
        // 手首の最終姿勢からペンを決定する。表示アニメーション中のscaleや前フレームの指IKを参照しない。
        internal void UpdatePose()
        {
            if (!Current.Valid || (!_handOnTablet && !penMesh.enabled)) return;
            var pos = Current.Wrist.TransformPoint(Current.Offset);
            penRoot.rotation = Current.Wrist.rotation * GripRotation;

            //NOTE: ペン先が明らかに突き抜けていれば手前に戻す。レイキャストの方向にだけ注意
            var up = penRoot.up;
            if (_collider.Raycast(
                new Ray(pos + up * RaycastPenHalfLength, -up), out var hit, 10f
                ))
            {
                penRoot.position = pos - up * hit.distance;
            }
            else
            {
                penRoot.position = pos;
            }
        }

        internal void ApplyContacts(FingerContacts contacts, bool left, float weight)
        {
            if (!Current.Valid) return;

            // 貫通補正でペンが軸方向に動いても握る場所は手元に残す。
            var axis = penRoot.up;
            var along = Vector3.Dot(Current.Wrist.TransformPoint(Current.Offset) - penRoot.position, axis);
            var grip = penRoot.position + axis * Mathf.Clamp(along, -0.06f, 0.06f);
            const float radius = 0.004f; // Hen_Pen.obj
            var first = left ? FingerConsts.LeftThumb : FingerConsts.RightThumb;
            var x = penRoot.right * (left ? -radius : radius);
            var z = penRoot.forward * radius;
            contacts.Reach(first, grip - x - axis * 0.006f, weight, new Vector4(50, 20, 25, 15));
            contacts.Reach(first + 1, grip + x * 0.6f - z * 0.8f, weight, new Vector4(0, 25, 55, 35));
            contacts.Reach(first + 2, grip + z + axis * 0.012f, weight, new Vector4(0, 38, 55, 32));
        }

        private void UpdateVisibility()
        {
            if (_isVisible == ShouldVisible)
            {
                return;
            }

            //Deformer使うほどでもないのでscaleで適当にやってます
            _tweener?.Kill();
            _isVisible = ShouldVisible;
            if (_isVisible)
            {
                penRoot.localScale = new Vector3(1, 0, 1);
                penMesh.enabled = true;
                _tweener = penRoot
                    .DOScaleY(1f, AnimationDuration)
                    .SetEase(AnimationEase);
            }
            else
            {
                _tweener = penRoot
                    .DOScaleY(0f, AnimationDuration)
                    .SetEase(AnimationEase)
                    .OnComplete(() => penMesh.enabled = false);
            }
        }
    }
}
