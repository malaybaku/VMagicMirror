using R3;
using UnityEngine;

namespace Baku.VMagicMirror.IK
{
    /// <summary>タッチパッドを操作する手首と指の姿勢を求める。</summary>
    public class MouseMoveHandIKGenerator : PointerHandIkGenerator
    {
        private const float SpeedFactor = 12f;
        private readonly IKDataRecord _hand = new();

        private readonly Subject<string> _mouseClickMotionStarted = new();
        public Observable<string> MouseClickMotionStarted => _mouseClickMotionStarted;

        protected override void OnEnter(bool left) => ResetHandDownTimeout(true);

        protected override void OnQuit(bool left, HandTargetType next)
        {
            _index = _middle = default;
            if (next != HandTargetType.Keyboard) ReleaseFingers(left);
        }

        internal void CancelClick(bool releaseFingers)
        {
            _index = _middle = default;
            if (releaseFingers) ReleaseFingers(IsLeft);
        }

        private void ReleaseFingers(bool left)
        {
            var fingers = Dependency.Reactions.FingerController;
            if (left) fingers.ReleaseLeftHandTyping();
            else fingers.ReleaseRightHandTyping();
        }

        public bool EnableUpdate { get; set; } = true;
        
        /// <summary> 直近で参照したタッチパッドのワールド座標。 </summary>
        public Vector3 ReferenceTouchpadPosition { get; private set; }

        /// <summary> 一定時間入力がないとき手降ろし姿勢に遷移すべきかどうか </summary>
        public bool EnableHandDownTimeout { get; set; } = true;
        
        private readonly TouchPadProvider _touchPad;

        //NOTE: HandIkIntegratorから初期化で入れてもらう
        public AlwaysDownHandIkGenerator DownHand { get; set; }

        /// <summary> マウス入力が一定時間以上ないと立つフラグ </summary>
        public bool IsNoInputTimeOutReached => _noInputCount > HandIKIntegrator.AutoHandDownDuration;

        private Click _index, _middle;

        // 短いクリックも手がパッドに着いた後に1フレームは接触させる。別の指の押下で中断できる。
        private struct Click
        {
            private bool _pending;
            public bool Down;
            private float _press;

            public void Start() => _pending = Down = true;
            public void Cancel() => _pending = Down = false;

            public float Lift(float distance, bool ready)
            {
                _press = Mathf.MoveTowards(_press, Down || _pending ? 1 : 0, Time.deltaTime * 16);
                if (ready && _press >= 1) _pending = false;
                // 指腹の推定よりも少し厚みがあるモデルを考慮する。
                return Mathf.Lerp(distance, 0.0013f, _press);
            }
        }

        //入力(マウス移動 or ボタン操作)がない時間のカウント。
        private float _noInputCount = 0f;

        //この値で手下げ姿勢と手上げ姿勢をブレンドする。
        private float _handBlendRate = 1f;

        public MouseMoveHandIKGenerator(HandIkGeneratorDependency dependency, TouchPadProvider touchPadProvider)
            : base(dependency, HandTargetType.Mouse)
        {
            _touchPad = touchPadProvider;
            
            //読み方はそのままで、タッチパッドを使いたいときマウス移動イベントが届いたらマウスに切り替えたくなる
            dependency.Events.MoveMouse += _ =>
            {
                if (dependency.Config.KeyboardAndMouseMotionMode.CurrentValue == KeyboardAndMouseMotionModes.KeyboardAndTouchPad &&
                    RequestHand())
                {
                    dependency.Reactions.ParticleStore.RequestMouseMoveParticle(ReferenceTouchpadPosition);
                    ResetHandDownTimeout(false);
                }
            };

            dependency.Events.OnMouseButton += eventName =>
            {
                if (dependency.Config.KeyboardAndMouseMotionMode.CurrentValue == KeyboardAndMouseMotionModes.KeyboardAndTouchPad &&
                    RequestHandForButton(eventName))
                {
                    dependency.Reactions.FingerController.OnMouseButton(eventName, IsLeft);
                    switch (eventName)
                    {
                        case MouseButtonEventNames.LDown:
                        case MouseButtonEventNames.MDown:
                            _index.Start();
                            _middle.Cancel();
                            break;
                        case MouseButtonEventNames.RDown:
                            _middle.Start();
                            _index.Cancel();
                            break;
                        case MouseButtonEventNames.LUp:
                        case MouseButtonEventNames.MUp:
                            _index.Down = false;
                            break;
                        case MouseButtonEventNames.RUp:
                            _middle.Down = false;
                            break;
                    }
                    dependency.Reactions.ParticleStore.RequestMouseClickParticle();
                    ResetHandDownTimeout(false);
                    _mouseClickMotionStarted.OnNext(eventName);
                }
            };
        }

        public override void Update()
        {
            if (!EnableUpdate) return;

            ReferenceTouchpadPosition = _touchPad.GetHandTipPosFromScreenPoint();
            var fingers = Dependency.Reactions.FingerController;
            var rotation = _touchPad.GetWristRotation(IsLeft);
            var offset = fingers.Contacts?.TouchpadWristOffset(IsLeft, rotation, -_touchPad.transform.forward)
                ?? _touchPad.GetOffsetVector(HandMeasurements.DefaultWristHeight, fingers.EstimatedWristToTip(IsLeft));
            var t = NeedsReset ? 1f : SpeedFactor * Time.deltaTime;
            _hand.Position = Vector3.Lerp(_hand.Position, ReferenceTouchpadPosition + offset, t);
            _hand.Rotation = Quaternion.Slerp(_hand.Rotation, rotation, t);
            NeedsReset = false;
            UpdateTimeout();
        }

        internal void ApplyContacts(FingerContacts contacts, bool left, float weight)
        {
            weight *= Mathf.SmoothStep(0, 1, _handBlendRate);
            var t = _touchPad.transform;
            var indexLift = _index.Lift(0.006f, weight >= 0.99f);
            var middleLift = _middle.Lift(0.011f, weight >= 0.99f);
            contacts.TouchPad(left, t.position, -t.forward, indexLift, middleLift, weight);
        }

        private void UpdateTimeout()
        {
            if (EnableHandDownTimeout)
            {
                _noInputCount += Time.deltaTime;
            }
            else
            {
                //NOTE: タイムアウトの値をリセットし続ける: この方がブレンディングが飛ばないため性質がよい
                _noInputCount = 0f;
            }
            
            if (Dependency.Config.CheckKeyboardAndMouseHandsCanMoveDown())
            {
                _handBlendRate = Mathf.Max(0f, _handBlendRate - HandIKIntegrator.HandDownBlendSpeed * Time.deltaTime);
            }
            else
            {
                _handBlendRate = Mathf.Min(1f, _handBlendRate + HandIKIntegrator.HandUpBlendSpeed * Time.deltaTime);
            }

            var down = IsLeft ? DownHand.LeftHand : DownHand.RightHand;
            var rate = Mathf.SmoothStep(0, 1, _handBlendRate);
            HandPose.Position = Vector3.Lerp(down.Position, _hand.Position, rate);
            HandPose.Rotation = Quaternion.Slerp(down.Rotation, _hand.Rotation, rate);
        }

        public void ResetHandDownTimeout(bool refreshIkImmediate)
        {
            _noInputCount = 0;
            if (refreshIkImmediate)
            {
                _handBlendRate = 1f;
                HandPose.Position = _hand.Position;
                HandPose.Rotation = _hand.Rotation;
            }
        }
    }
}

