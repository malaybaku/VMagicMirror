using DG.Tweening;
using DG.Tweening.Core;
using DG.Tweening.Plugins.Options;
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

        private bool _hasModel = false;
        private bool _hasValidFinger = false;
        private Transform _rightWrist = null;
        private Vector3 _gripOffset;
        private static readonly Quaternion GripRotation = Quaternion.AngleAxis(200f, Vector3.right);


        private bool _isVisible = false;
        //モデルに指がないから(他の条件はクリアしてるけど)ペンを非表示にしてる、というフラグ。
        //指なしモデル→指ありモデルに切り替わったときにペンを再表示するために使います
        private bool _penMeshDisabledBecauseOfInvalidFinger = false;
        
        private bool _isRightHandOnPenTablet = false;
        private bool _isPenVisible = true;
        private bool ShouldVisible => _isRightHandOnPenTablet && _isPenVisible;

        private Collider _collider = null;
        
        private TweenerCore<Vector3, Vector3, VectorOptions> _tweener;

        private IMessageSender _sender;

        [Inject]
        public void Initialize(IMessageReceiver receiver, IMessageSender sender, IVRMLoadable vrmLoadable)
        {
            _sender = sender;
            receiver.AssignCommandHandler(
                VmmCommands.SetPenVisibility,
                message => SetDeviceVisibility(message.ToBoolean())
                );
            
            vrmLoadable.PreVrmLoaded += info =>
            {
                _rightWrist = info.AvatarBones.RightHand;
                var index = info.AvatarBones.RightIndexIntermediate;
                var thumb = info.AvatarBones.RightThumbDistal;
                _hasValidFinger = index != null && thumb != null;
                if (_hasValidFinger)
                {
                    // Tポーズで計測。手の奥行きは人差し指、幅と握り込み量は親指を基準にする。
                    var i = _rightWrist.InverseTransformPoint(index.position);
                    var t = _rightWrist.InverseTransformPoint(thumb.position);
                    _gripOffset = new Vector3(i.x * 0.88f, i.y - Mathf.Abs(t.z) * 0.68f, i.z * 0.8f);
                }
                _hasModel = true;
                _sender.SendCommand(MessageFactory.SetModelDoesNotSupportPen(!_hasValidFinger));
            };

            vrmLoadable.VrmDisposing += () =>
            {
                _hasModel = false;
                _hasValidFinger = false;
                _rightWrist = null;
                _gripOffset = Vector3.zero;
                //モデルがロードされてないならサポート外警告は不要、とする。分かりやすいので
                _sender.SendCommand(MessageFactory.SetModelDoesNotSupportPen(false));
            };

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
        /// 右手がペンタブの上にあるかどうか、という点から表示状態を更新します。
        /// </summary>
        /// <param name="isOn"></param>
        public void SetHandIsOnPenTablet(bool isOn)
        {
            _isRightHandOnPenTablet = isOn;
            UpdateVisibility();
        }

        public Vector3 GetTipPosition() => penRoot.position + penRoot.up * ExactPenHalfLength;

        // ペン先の面内位置をカーソルに合わせる。面からの高さは従来どおり手の設定で決める。
        internal Vector3 WristOffset(Quaternion rotation, Vector3 normal, float height)
        {
            if (!_hasValidFinger) return normal * height;
            var grip = rotation * Vector3.Scale(_rightWrist.lossyScale, _gripOffset);
            var axis = rotation * GripRotation * Vector3.up;
            var distance = (height + Vector3.Dot(grip, normal)) / Mathf.Max(0.1f, -Vector3.Dot(axis, normal));
            var slide = Mathf.Max(0, RaycastPenHalfLength - distance);
            var tip = grip + axis * (ExactPenHalfLength - slide);
            return normal * height - Vector3.ProjectOnPlane(tip, normal);
        }
        
        private void Update()
        {
            if (!_hasModel)
            {
                return;
            }

            //NOTE: 指がないとペンの位置が決まらんから勘弁してくれ～！というガード
            if (!_hasValidFinger)
            {
                _penMeshDisabledBecauseOfInvalidFinger = true;
                penMesh.enabled = false;
                return;
            }

            //NOTE: このif文を通るのは「指ボーンがないモデルの後に指ボーンがあるモデルを読み込んだ」みたいなケース。
            //珍しいパターンのはずなためアニメーションせず、素朴に再表示だけやる
            if (_isVisible && _penMeshDisabledBecauseOfInvalidFinger)
            {
                penMesh.enabled = true;
                _penMeshDisabledBecauseOfInvalidFinger = false;
            }
        }

        // 手首の最終姿勢からペンを決定する。表示アニメーション中のscaleや前フレームの指IKを参照しない。
        internal void UpdatePose()
        {
            if (!_hasValidFinger || (!_isRightHandOnPenTablet && !penMesh.enabled)) return;
            var pos = _rightWrist.TransformPoint(_gripOffset);
            penRoot.rotation = _rightWrist.rotation * GripRotation;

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

        internal void ApplyContacts(FingerContacts contacts, float weight)
        {
            if (!_hasValidFinger) return;

            // 貫通補正でペンが軸方向に動いても握る場所は手元に残す。
            var axis = penRoot.up;
            var along = Vector3.Dot(_rightWrist.TransformPoint(_gripOffset) - penRoot.position, axis);
            var grip = penRoot.position + axis * Mathf.Clamp(along, -0.06f, 0.06f);
            const float radius = 0.004f; // Hen_Pen.obj
            var x = penRoot.right * radius;
            var z = penRoot.forward * radius;
            contacts.Reach(FingerConsts.RightThumb, grip - x - axis * 0.006f, weight, new Vector4(50, 20, 25, 15));
            contacts.Reach(FingerConsts.RightIndex, grip + x * 0.6f - z * 0.8f, weight, new Vector4(0, 25, 55, 35));
            contacts.Reach(FingerConsts.RightMiddle, grip + z + axis * 0.012f, weight, new Vector4(0, 38, 55, 32));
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
