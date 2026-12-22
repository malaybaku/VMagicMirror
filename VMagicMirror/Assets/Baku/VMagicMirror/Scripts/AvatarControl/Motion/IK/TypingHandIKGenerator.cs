using System;
using System.Windows.Forms;
using R3;
using UnityEngine;

namespace Baku.VMagicMirror.IK
{
    //TODO: できればコレもMonoBehaviourじゃなくしておきたい…
    
    /// <summary>タイピング入力に基づいて、腕IKの出力値を計算します。</summary>
    public class TypingHandIKGenerator : MonoBehaviour
    {
        private readonly IKDataRecord _leftHand = new IKDataRecord();
        private readonly IKDataRecord _blendedLeftHand = new IKDataRecord();
        // public IIKData LeftHand => _blendedLeftHand;
        private TypingHandIkState _leftHandState;
        public IHandIkState LeftHand => _leftHandState;

        private readonly IKDataRecord _rightHand = new IKDataRecord();
        private readonly IKDataRecord _blendedRightHand = new IKDataRecord();
        // public IIKData RightHand => _blendedRightHand;
        private TypingHandIkState _rightHandState;
        public IHandIkState RightHand => _rightHandState;
        private readonly TypingIdleMotion _idle = new();

        //NOTE: HandIkIntegratorから初期化で入れてもらう
        public AlwaysDownHandIkGenerator DownHand { get; set; } 
        public HandIkGeneratorDependency Dependency { get; private set; }

        private readonly Subject<(ReactedHand hand, string key)> _keyDownMotionStarted = new();
        public Observable<(ReactedHand hand, string key)> KeyDownMotionStarted => _keyDownMotionStarted;
        
        #region settings (WPFから飛んでくる想定のもの)

        /// <summary> 一定時間タイピングしなかった場合に手降ろし姿勢に遷移すべきかどうか </summary>
        public bool EnableHandDownTimeout { get; set; } = true;

        /// <summary> 左手のタイピング入力が一定時間ないと立つフラグ </summary>
        public bool LeftHandTimeOutReached => _leftHandNoInputCount > HandIKIntegrator.AutoHandDownDuration;
        
        /// <summary> 右手のタイピング入力が一定時間ないと立つフラグ </summary>
        public bool RightHandTimeOutReached => _rightHandNoInputCount > HandIKIntegrator.AutoHandDownDuration;
            
        #endregion

        #region 静的に決め打ちするもの

        [SerializeField]
        private AnimationCurve horizontalApproachCurve = new AnimationCurve(new Keyframe[]
        {
            new Keyframe(0.0f, 1, -1, -1),
            new Keyframe(0.5f, 0, -1, 0),
            new Keyframe(1.0f, 0, 0, 0),
        });

        [SerializeField]
        private AnimationCurve verticalApproachCurve = new AnimationCurve(new Keyframe[]
        {
            new Keyframe(0.0f, 1, 0, 0),
            new Keyframe(0.5f, 0, -1, 1),
            new Keyframe(1.0f, 1, 0, 0),
        });

        //高さ方向のブレンディング用のウェイト: このウェイトにより、高速で打鍵するときもある程度手が上下する
        [SerializeField]
        private AnimationCurve keyboardVerticalWeightCurve = new AnimationCurve(new Keyframe[]
        {
            new Keyframe(0, 0.2f),
            new Keyframe(0.5f, 1.0f),
        });

        [SerializeField]
        private float keyboardMotionDuration = 0.25f;

        #endregion

        private KeyboardProvider _keyboard = null;
        
        // 各手の直近の入力と、押下時に解決した打鍵先。NumPad0 と D0 などは打鍵先が同じでも区別する。
        private (string input, Keys id) _leftCurrentKey;
        private (string input, Keys id) _rightCurrentKey;

        //入力(キーの上げ下げ)がない時間のカウント。
        private float _leftHandNoInputCount = 0f;
        private float _rightHandNoInputCount = 0f;

        //この値で手下げ姿勢と手上げ姿勢をブレンドする。
        private float _leftHandBlendRate = 1f;
        private float _rightHandBlendRate = 1f;

        //NOTE: こう書いた方がDRY原則っぽくなるので一応。
        private const float HandDownBlendSpeed = HandIKIntegrator.HandDownBlendSpeed;
        private const float HandUpBlendSpeed = HandIKIntegrator.HandUpBlendSpeed;

        /// <summary>
        /// HandIkIntegratorの初期化で呼ばれることで、ステートを生成します。
        /// Awake ~ Startの間のどこかで呼ばれればOK、みたいな処理です
        /// </summary>
        public void SetUp(KeyboardProvider provider, HandIkGeneratorDependency dependency)
        {
            _keyboard = provider;
            Dependency = dependency;
            _leftHandState = new TypingHandIkState(this, ReactedHand.Left);
            _rightHandState = new TypingHandIkState(this, ReactedHand.Right);

            dependency.Events.KeyDown += OnKeyDown;
            dependency.Events.KeyUp += OnKeyUp;
        }
        
        private void Start()
        {
            //IKの初期値があまりに変になるのを防ぐ
            _leftHand.Position = _keyboard.GetKeyTargetData("F").PositionWithOffset;
            _leftHand.Rotation = Quaternion.Euler(0, 90, 0);
            
            _rightHand.Position = _keyboard.GetKeyTargetData("J").PositionWithOffset;
            _rightHand.Rotation = Quaternion.Euler(0, -90, 0);
        }

        private KeyboardUsage Usage => Dependency.Config.KeyboardAndMouseMotionMode.CurrentValue
            .GetKeyboardUsage(Dependency.Config.IsLeftHanded.CurrentValue);

        internal void CancelInput()
        {
            _leftCurrentKey = _rightCurrentKey = default;
            _leftHandState.CancelStroke();
            _rightHandState.CancelStroke();
        }

        private void OnKeyDown(string keyName)
        {
            var key = _keyboard.GetKeyTargetData(keyName, Usage);
            var hand = key.IsLeftHand ? ReactedHand.Left : ReactedHand.Right;
            if (!Dependency.Config.CheckCoolDown(hand, HandTargetType.Keyboard))
            {
                return;
            }

            // 拍手やトラッキング中に遷移を断られた手には、押下状態を残さない。
            if (MoveHand(key, true) && !Dependency.Config.IsAlwaysHandDown.CurrentValue)
            {
                if (key.IsLeftHand) _leftCurrentKey = (keyName, key.Id);
                else _rightCurrentKey = (keyName, key.Id);
                Dependency.Reactions.FingerController.HoldTypingKey(key.FingerNumber);
            }

            Dependency.Reactions.ParticleStore.RequestKeyboardParticleStart(key.Position);
            _keyDownMotionStarted.OnNext((hand, keyName));
        }

        private void OnKeyUp(string keyName)
        {
            // 同じ手で次のキーを押していたら古い入力の解放は無視する。
            Keys id;
            if (keyName == _leftCurrentKey.input)
            {
                id = _leftCurrentKey.id;
                _leftCurrentKey = default;
            }
            else if (keyName == _rightCurrentKey.input)
            {
                id = _rightCurrentKey.id;
                _rightCurrentKey = default;
            }
            else
            {
                return;
            }

            // 押下後に配置が変わっても同じキー・同じ指を解放する。
            var key = _keyboard.GetKeyTargetData(id);
            var hand = key.IsLeftHand ? ReactedHand.Left : ReactedHand.Right;
            if (!Dependency.Config.CheckCoolDown(hand, HandTargetType.Keyboard))
            {
                return;
            }

            if (!Dependency.Config.IsAlwaysHandDown.CurrentValue)
            {
                Dependency.Reactions.FingerController.ReleaseTypingKey(key.FingerNumber);
            }

            // 押下中にペンタブ等へ切り替わったら、利き手をキーボードへ呼び戻さない。
            if (Usage.Includes(key.IsLeftHand))
            {
                MoveHand(key, false);
            }
            else
            {
                var state = key.IsLeftHand ? _leftHandState : _rightHandState;
                if (state.HasKey) state.SetKey(id, false);
            }
        }

        private bool MoveHand(KeyboardProvider.KeyTargetData key, bool isDown)
        {
            var state = key.IsLeftHand ? _leftHandState : _rightHandState;
            state.RaiseRequest();
            var active = key.IsLeftHand ? Dependency.Config.LeftTarget : Dependency.Config.RightTarget;
            if (active.CurrentValue != HandTargetType.Keyboard) return false;

            if (key.IsLeftHand) ResetLeftHandDownTimeout(false);
            else ResetRightHandDownTimeout(false);
            state.SetKey(key.Id, isDown);
            return true;
        }

        public void ResetLeftHandDownTimeout(bool refreshIkImmediate)
        {
            _leftHandNoInputCount = 0f;
            if (refreshIkImmediate)
            {
                _leftHandBlendRate = 1f;
                _blendedLeftHand.Position = _leftHand.Position;
                _blendedLeftHand.Rotation = _leftHand.Rotation;
            }
        }

        public void ResetRightHandDownTimeout(bool refreshIkImmediate)
        {
            _rightHandNoInputCount = 0f;
            if (refreshIkImmediate)
            {
                _rightHandBlendRate = 1f;
                _blendedRightHand.Position = _rightHand.Position;
                _blendedRightHand.Rotation = _rightHand.Rotation;
            }
        }

        internal void UpdateHands(bool leftReady, bool rightReady)
        {
            _leftHandNoInputCount = EnableHandDownTimeout ? _leftHandNoInputCount + Time.deltaTime : 0f;
            _rightHandNoInputCount = EnableHandDownTimeout ? _rightHandNoInputCount + Time.deltaTime : 0f;
            var lowering = Dependency.Config.CheckKeyboardAndMouseHandsCanMoveDown();
            if (Dependency.Config.KeyboardAndMouseMotionMode.CurrentValue != KeyboardAndMouseMotionModes.None)
            {
                _idle.Update(Time.deltaTime, _leftHandState.IsTyping, _rightHandState.IsTyping, lowering);
            }

            _leftHandState.UpdateStroke(_leftHand, leftReady && _leftHandBlendRate >= 0.99f);
            _rightHandState.UpdateStroke(_rightHand, rightReady && _rightHandBlendRate >= 0.99f);
            UpdateLeft();
            UpdateRight();
            
            void UpdateLeft()
            {
                if (lowering)
                {
                    _leftHandBlendRate = Mathf.Max(0f, _leftHandBlendRate - HandDownBlendSpeed * Time.deltaTime);
                }
                else
                {
                    _leftHandBlendRate = Mathf.Min(1f, _leftHandBlendRate + HandUpBlendSpeed * Time.deltaTime);
                }

                //NOTE: 多くの場合ブレンド計算しないほうが計算が軽い
                if (_leftHandBlendRate > 0.999f)
                {
                    _blendedLeftHand.Position = _leftHand.Position;
                    _blendedLeftHand.Rotation = _leftHand.Rotation;
                }
                else if (_leftHandBlendRate < 0.001f)
                {
                    _blendedLeftHand.Position = DownHand.LeftHand.Position;
                    _blendedLeftHand.Rotation = DownHand.LeftHand.Rotation;
                }
                else
                {
                    var rate = Mathf.SmoothStep(0, 1, _leftHandBlendRate);
                    _blendedLeftHand.Position = Vector3.Lerp(
                        DownHand.LeftHand.Position, _leftHand.Position, rate
                        );
                    _blendedLeftHand.Rotation = Quaternion.Slerp(
                        DownHand.LeftHand.Rotation, _leftHand.Rotation, rate
                        );
                }
            }
            
            void UpdateRight()
            {
                if (lowering)
                {
                    _rightHandBlendRate = Mathf.Max(0f, _rightHandBlendRate - HandDownBlendSpeed * Time.deltaTime);
                }
                else
                {
                    _rightHandBlendRate = Mathf.Min(1f, _rightHandBlendRate + HandUpBlendSpeed * Time.deltaTime);
                }

                //NOTE: 多くの場合ブレンド計算しないほうが計算が軽い
                if (_rightHandBlendRate > 0.999f)
                {
                    _blendedRightHand.Position = _rightHand.Position;
                    _blendedRightHand.Rotation = _rightHand.Rotation;
                }
                else if (_rightHandBlendRate < 0.001f)
                {
                    _blendedRightHand.Position = DownHand.RightHand.Position;
                    _blendedRightHand.Rotation = DownHand.RightHand.Rotation;
                }
                else
                {
                    var rate = Mathf.SmoothStep(0, 1, _rightHandBlendRate);
                    _blendedRightHand.Position = Vector3.Lerp(
                        DownHand.RightHand.Position, _rightHand.Position, rate
                        );
                    _blendedRightHand.Rotation = Quaternion.Slerp(
                        DownHand.RightHand.Rotation, _rightHand.Rotation, rate
                        );
                }
            }
        }

        private float WristLift(float phase) => phase > 0.5f
            ? HandMeasurements.KeyWristLift * (1 - verticalApproachCurve.Evaluate(phase))
            : 0;

        internal void ApplyContacts(FingerContacts contacts, bool left, float weight)
        {
            if (!Usage.Includes(left)) return;
            var state = left ? _leftHandState : _rightHandState;
            weight *= Mathf.SmoothStep(0, 1, left ? _leftHandBlendRate : _rightHandBlendRate);
            if (weight <= 0) return;

            var key = state.HasKey ? _keyboard.GetKeyTargetData(state.Key) : default;
            var first = left ? 0 : 5;
            var press = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.24f, 0.5f, state.Phase));
            var release = Mathf.SmoothStep(0, 1, (state.Phase - 0.5f) * 2);
            // 親指は待機姿勢から直接押し下げる。離鍵時は手首と一緒に目標を上げてキーを追わせない。
            var thumbPress = state.HasKey && key.FingerNumber == first
                ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.1f, 0.5f, state.Phase)) * (1 - release)
                : 0;
            var thumbTarget = key.Position + _keyboard.KeyboardUp * WristLift(state.Phase);
            var thumbApplied = contacts.ApplyTypingThumb(left, _keyboard, Usage,
                thumbTarget, key.Normal, thumbPress, weight);
            if (!state.HasKey) return;

            // 手のひらを計測できないモデルでは、親指にも従来の打鍵IKを使う。
            for (var i = thumbApplied ? first + 1 : first; i < first + 5; i++)
            {
                if (contacts.Pad(i) is not { } pad) continue;
                if (i == key.FingerNumber && state.Phase < 1f)
                {
                    // 接近中は手と一緒に指を浮かせ、押下直前にだけ打点へ寄せる。
                    var hand = contacts.Hand(left);
                    var lift = hand.KeyApproachLift * Mathf.Sin(Mathf.PI * Mathf.Min(1, 2 * state.Phase));
                    var goal = Vector3.Lerp(pad + key.Normal * lift, key.Position + key.Normal * (release * hand.KeyReleaseLift), press);
                    contacts.PressKey(i, goal, key.Normal, weight * (1 - release));
                }
                else if (_keyboard.TryGetSurface(pad, Usage, out var point, out var normal))
                {
                    contacts.ClearSurface(i, point, normal, weight);
                }
            }
        }

        private sealed class TypingHandIkState : IHandIkState
        {
            public TypingHandIkState(TypingHandIKGenerator parent, ReactedHand hand)
            {
                _parent = parent;
                Hand = hand;
                _data = hand == ReactedHand.Right ? _parent._blendedRightHand : _parent._blendedLeftHand;
            }

            private readonly TypingHandIKGenerator _parent;
            private readonly IIKData _data;

            // 前半が接近、0.5で保持、後半が解放。短押しでも一度は接触し、連打時は最新の入力で置き換える。
            public bool HasKey { get; private set; }
            public bool IsTyping => HasKey && Phase < 1f;
            public Keys Key { get; private set; }
            public float Phase { get; private set; }
            private bool _released;
            private Vector3 _startPosition;
            private Quaternion _startRotation;

            public void SetKey(Keys key, bool down)
            {
                if (down || !HasKey || Key != key)
                {
                    Key = key;
                    HasKey = true;
                    var hand = Hand == ReactedHand.Left ? _parent._leftHand : _parent._rightHand;
                    _startPosition = hand.Position;
                    _startRotation = hand.Rotation;
                    Phase = down ? 0f : 0.5f;
                }
                _released = !down;
            }

            private Pose WristPose(Keys id)
            {
                var keyboard = _parent._keyboard;
                var key = keyboard.GetKeyTargetData(id);
                var face = Quaternion.Slerp(keyboard.GetKeyboardRotation(), key.Rotation, 0.2f);
                var rotation = face * Quaternion.AngleAxis(key.IsLeftHand ? 90 : -90, Vector3.up);
                var fingers = _parent.Dependency.Reactions.FingerController;
                var target = fingers.Contacts?.StrikeOffset(key.FingerNumber) is { } strike
                    ? key.Position - rotation * strike
                    : key.PositionWithOffset + keyboard.KeyboardUp * HandMeasurements.DefaultWristHeight
                        - keyboard.KeyboardForward * fingers.EstimatedWristToTip(key.IsLeftHand);
                return new Pose(target, rotation);
            }

            public void UpdateStroke(IKDataRecord hand, bool ready)
            {
                if (!HasKey) return;
                var keyboard = _parent._keyboard;
                var up = keyboard.KeyboardUp;
                var left = Hand == ReactedHand.Left;
                var idle = _parent._idle;
                var homeWeight = idle.HomeWeight(left);
                var homeKey = left ? Keys.F : Keys.J;
                var pose = WristPose(homeWeight >= 1f ? homeKey : Key);
                if (homeWeight > 0f)
                {
                    // ホームも通常の打鍵と同じ手の計測値・キーボード配置から求める。
                    if (homeWeight < 1f && Key != homeKey)
                    {
                        var home = WristPose(homeKey);
                        pose.position = Vector3.Lerp(pose.position, home.position, homeWeight);
                        pose.rotation = Quaternion.Slerp(pose.rotation, home.rotation, homeWeight);
                    }
                    pose.position += keyboard.KeyUnitsToWorldOffset(idle.OffsetInKeys(left));
                }
                var target = pose.position;
                var rotation = pose.rotation;

                var step = Time.deltaTime / Mathf.Max(0.001f, _parent.keyboardMotionDuration);
                if (Phase < 0.5f) Phase = Mathf.Min(0.5f, Phase + step);
                else if (_released && ready) Phase = Mathf.Min(1f, Phase + step);

                if (Phase < 0.5f)
                {
                    var t = _parent.horizontalApproachCurve.Evaluate(Phase);
                    var position = Vector3.Lerp(_startPosition, target, t);
                    var vertical = Vector3.Lerp(_startPosition, target, _parent.verticalApproachCurve.Evaluate(Phase));
                    var filtered = Vector3.Lerp(hand.Position, vertical, _parent.keyboardVerticalWeightCurve.Evaluate(Phase));
                    hand.Position = position + up * Vector3.Dot(filtered - position, up);
                    hand.Rotation = Quaternion.Slerp(_startRotation, rotation, t);
                }
                else
                {
                    hand.Position = target + up * _parent.WristLift(Phase);
                    hand.Rotation = rotation;
                }
            }

            public bool SkipEnterIkBlend => false;
            public void RaiseRequest() => RequestToUse?.Invoke(this);

            public Vector3 Position => _data.Position;
            public Quaternion Rotation => _data.Rotation;
            public ReactedHand Hand { get; }
            public HandTargetType TargetType => HandTargetType.Keyboard;

            public event Action<IHandIkState> RequestToUse;
            
            public void Enter(IHandIkState prevState)
            {
                if (Hand == ReactedHand.Right)
                {
                    _parent.ResetRightHandDownTimeout(true);
                }
                else
                {
                    _parent.ResetLeftHandDownTimeout(true);
                }
            }

            public void Quit(IHandIkState nextState)
            {
                if (Hand == ReactedHand.Left) _parent._leftCurrentKey = default;
                else _parent._rightCurrentKey = default;
                HasKey = false;
                CancelStroke();
            }

            public void CancelStroke()
            {
                // 接近中なら打鍵を中止する。すでに押していたら離鍵まで進め、手首を低い位置に残さない。
                if (Phase < 0.5f) HasKey = false;
                _released = true;
                if (Hand == ReactedHand.Right)
                {
                    _parent.Dependency.Reactions.FingerController.ReleaseRightHandTyping();
                }
                else
                {
                    _parent.Dependency.Reactions.FingerController.ReleaseLeftHandTyping();
                }
            }
        }
    }
}


