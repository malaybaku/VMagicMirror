using R3;
using UnityEngine;

namespace Baku.VMagicMirror.IK
{
    /// <summary>ペン先の目標から利き手の手首の姿勢を求める。</summary>
    public class PenTabletHandIKGenerator : PointerHandIkGenerator
    {
        private const float SpeedFactor = 12f;
        private const float PressOffset = 0.01f;

        protected override void OnEnter(bool left)
        {
            _penTablet.SetHandOnPenTablet(true);
            Dependency.Reactions.FingerController.PenTabletHand = left ? ReactedHand.Left : ReactedHand.Right;
        }

        protected override void OnQuit(bool left, HandTargetType next)
        {
            CancelClick();
            _penTablet.SetHandOnPenTablet(false);
            Dependency.Reactions.FingerController.PenTabletHand = ReactedHand.None;
        }

        public bool EnableUpdate { get; set; } = true;

        private readonly PenController _pen;
        private float _leftWristHeight;
        private float _rightWristHeight;
        
        private readonly PenTabletProvider _penTablet;
        
        private readonly Subject<string> _mouseClickMotionStarted = new();
        public Observable<string> MouseClickMotionStarted => _mouseClickMotionStarted;

        //左クリック中かどうか。trueの場合、押し込み動作が発生
        private bool _isLeftButtonDown = false;
        //右、中クリック中かどうか。どちらかがtrueの場合、回転として反映
        private bool _isRightButtonDown = false;
        private bool _isMidButtonDown = false;

        internal void CancelClick() => _isLeftButtonDown = _isRightButtonDown = _isMidButtonDown = false;
        
        public PenTabletHandIKGenerator(
            HandIkGeneratorDependency dependency, IVRMLoadable vrmLoadable, PenTabletProvider penTabletProvider, PenController pen
            ) : base(dependency, HandTargetType.PenTablet)
        {
            _penTablet = penTabletProvider;
            _pen = pen;

            vrmLoadable.PreVrmLoaded += info =>
            {
                var bones = info.AvatarBones;
                _leftWristHeight = WristHeight(bones.LeftHand, bones.LeftLittleDistal);
                _rightWristHeight = WristHeight(bones.RightHand, bones.RightLittleDistal);
                ResetPointer();
            };

            // 小指がペンタブにめり込まない高さを T ポーズで計測する。
            static float WristHeight(Transform wrist, Transform little) =>
                (little != null ? wrist.position.z - little.position.z : 0.05f) +
                PressOffset + HandMeasurements.DefaultWristHeight;

            dependency.Events.MoveMouse += _ =>
            {
                if (dependency.Config.KeyboardAndMouseMotionMode.CurrentValue == KeyboardAndMouseMotionModes.PenTablet &&
                    RequestHand())
                {
                    dependency.Reactions.ParticleStore.RequestPenTabletMoveParticle(
                        _penTablet.GetPenTipPosition(), _penTablet.GetRawRotation());
                }
            };

            dependency.Events.OnMouseButton += eventName =>
            {
                if (dependency.Config.KeyboardAndMouseMotionMode.CurrentValue != KeyboardAndMouseMotionModes.PenTablet ||
                    !RequestHandForButton(eventName)) return;

                switch (eventName)
                {
                    case MouseButtonEventNames.LDown:
                        _isLeftButtonDown = true;
                        break;
                    case MouseButtonEventNames.LUp:
                        _isLeftButtonDown = false;
                        break;
                    case MouseButtonEventNames.RDown:
                        _isRightButtonDown = true;
                        break;
                    case MouseButtonEventNames.RUp:
                        _isRightButtonDown = false;
                        break;
                    case MouseButtonEventNames.MDown:
                        _isMidButtonDown = true;
                        break;
                    case MouseButtonEventNames.MUp:
                        _isMidButtonDown = false;
                        break;
                }

                dependency.Reactions.ParticleStore.RequestPenTabletClickParticle();
                _mouseClickMotionStarted.OnNext(eventName);
            };
        }

        public override void Update()
        {
            if (!EnableUpdate) return;

            var rotation = _penTablet.GetBaseRotation() *
                WristRotation(IsLeft, _isLeftButtonDown, _isRightButtonDown || _isMidButtonDown);
            var height = IsLeft ? _leftWristHeight : _rightWristHeight;
            var target = _penTablet.GetPosFromScreenPoint() + _pen.WristOffset(rotation, _penTablet.Normal, height);
            var t = NeedsReset ? 1f : SpeedFactor * Time.deltaTime;
            HandPose.Position = Vector3.Lerp(HandPose.Position, target, t);
            HandPose.Rotation = Quaternion.Slerp(HandPose.Rotation, rotation, t);
            NeedsReset = false;
        }

        public static Quaternion WristRotation(bool left, bool pressed, bool tilt)
        {
            var rotation = Quaternion.AngleAxis(pressed ? 0f : -10f, Vector3.right) *
                Quaternion.AngleAxis(tilt ? -35f : -40f, Vector3.forward) *
                Quaternion.AngleAxis(-90f, Vector3.up);
            return left ? MathUtil.MirrorX(rotation) : rotation;
        }
    }
}

