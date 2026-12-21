using System;
using System.Collections;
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

        //手を正面方向に向くよう補正するファクター。1に近いほど手が正面向きになる
        private const float WristForwardFactor = 0.5f;

        //NOTE: HandIkIntegratorから初期化で入れてもらう
        public AlwaysDownHandIkGenerator DownHand { get; set; } 
        public HandIkGeneratorDependency Dependency { get; private set; }

        private readonly Subject<(ReactedHand hand, string key)> _keyDownMotionStarted = new();
        public Observable<(ReactedHand hand, string key)> KeyDownMotionStarted => _keyDownMotionStarted;
        
        #region settings (WPFから飛んでくる想定のもの)

        /// <summary>手首から指先までの距離[m]。キーボードを打ってる位置をそれらしく補正するために使う。</summary>
        public float HandToTipLength { get; set; } = 0.12f;

        /// <summary>キーボードに対する手のY方向オフセット[m]。大きくするとタイピング動作が大げさになる。</summary>
        public float YOffsetAlways { get; set; } = 0.03f;

        /// <summary>打鍵直後のキーボードに対する手のY方向オフセット[m]。</summary>
        public float YOffsetAfterKeyDown { get; set; } = 0.02f;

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
        
        //要るかなコレ。なくてもいいのでは？
        private Coroutine _leftHandMoveCoroutine = null;
        private Coroutine _rightHandMoveCoroutine = null;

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

        private bool IsLeftHandOnly => Dependency.Config.KeyboardAndMouseMotionMode.CurrentValue
            is KeyboardAndMouseMotionModes.Presentation or KeyboardAndMouseMotionModes.PenTablet;

        private void OnKeyDown(string keyName)
        {
            var key = _keyboard.GetKeyTargetData(keyName, IsLeftHandOnly);
            var hand = key.IsLeftHand ? ReactedHand.Left : ReactedHand.Right;
            if (!Dependency.Config.CheckCoolDown(hand, HandTargetType.Keyboard))
            {
                return;
            }

            if (key.IsLeftHand)
            {
                _leftCurrentKey = (keyName, key.Id);
            }
            else
            {
                _rightCurrentKey = (keyName, key.Id);
            }

            MoveHand(key, true);
            if (!Dependency.Config.IsAlwaysHandDown.CurrentValue)
            {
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

            // 押下中にペンタブ等へ切り替わったら、右手をキーボードへ呼び戻さない。
            if (key.IsLeftHand || !IsLeftHandOnly)
            {
                MoveHand(key, false);
            }
        }

        private void MoveHand(KeyboardProvider.KeyTargetData key, bool isDown)
        {
            var targetPos = key.PositionWithOffset +
                YOffsetAlways * _keyboard.KeyboardUp -
                HandToTipLength * _keyboard.KeyboardForward;
            var target = key.IsLeftHand ? IKTargets.LHand : IKTargets.RHand;
            var routine = isDown ? KeyDownRoutine(target, targetPos) : KeyUpRoutine(target, targetPos);

            if (key.IsLeftHand)
            {
                UpdateLeftHandCoroutine(routine);
                _leftHandState.RaiseRequest();
                if (Dependency.Config.LeftTarget.CurrentValue == HandTargetType.Keyboard)
                {
                    ResetLeftHandDownTimeout(false);
                }
            }
            else
            {
                UpdateRightHandCoroutine(routine);
                _rightHandState.RaiseRequest();
                if (Dependency.Config.RightTarget.CurrentValue == HandTargetType.Keyboard)
                {
                    ResetRightHandDownTimeout(false);
                }
            }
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

        private void Update()
        {
            UpdateLeft();
            UpdateRight();
            
            void UpdateLeft()
            {
                if (EnableHandDownTimeout)
                {
                    _leftHandNoInputCount += Time.deltaTime;
                }
                else
                {
                    _leftHandNoInputCount = 0f;
                }
                
                if (Dependency.Config.CheckKeyboardAndMouseHandsCanMoveDown())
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
                if (EnableHandDownTimeout)
                {
                    _rightHandNoInputCount += Time.deltaTime;
                }
                else
                {
                    _rightHandNoInputCount = 0f;
                }

                if (Dependency.Config.CheckKeyboardAndMouseHandsCanMoveDown())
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

        private IEnumerator KeyDownRoutine(IKTargets target, Vector3 targetPos)
        {
            bool isLeftHand = (target == IKTargets.LHand);
            IKDataRecord ikTarget = isLeftHand ? _leftHand : _rightHand;
            //NOTE: 第2項は手首を正面に向けるための前処理みたいなファクターです
            var keyboardRot = 
                _keyboard.GetKeyboardRotation() * 
                Quaternion.AngleAxis(isLeftHand ? 90 : -90, Vector3.up);
            var keyboardRootPos = _keyboard.transform.position;
            var keyboardUp = _keyboard.KeyboardUp;

            float startTime = Time.time;
            Vector3 startPos = ikTarget.Position;
            float startVertical = Vector3.Dot(startPos - keyboardRootPos, keyboardUp);
            float targetVertical = Vector3.Dot(targetPos - keyboardRootPos, keyboardUp);
            
            while (Time.time - startTime < keyboardMotionDuration)
            {
                float rate = (Time.time - startTime) / keyboardMotionDuration;

                Vector3 lerpApproach = Vector3.Lerp(startPos, targetPos, horizontalApproachCurve.Evaluate(rate));
                //Y成分に相当するところをキャンセルしておく
                lerpApproach -= keyboardUp * Vector3.Dot(lerpApproach - keyboardRootPos, keyboardUp);

                if (rate >= 0.5f)
                {
                    break;
                }

                //アプローチ中: 垂直方向のカーブのつけかたをいい感じにする。
                float verticalTarget = Mathf.Lerp(
                    startVertical, targetVertical, verticalApproachCurve.Evaluate(rate)
                    );
                float vertical = Mathf.Lerp(
                    Vector3.Dot(ikTarget.Position - keyboardRootPos, keyboardUp),
                    verticalTarget,
                    keyboardVerticalWeightCurve.Evaluate(rate)
                    );
                ikTarget.Position = lerpApproach + keyboardUp * vertical;
                
                //一応Lerpしてるけどあんまり必要ないかもね
                ikTarget.Rotation = Quaternion.Slerp(
                    ikTarget.Rotation,
                    keyboardRot,
                    0.2f
                );

                yield return null;
            }

            //最後: キーを押し下げてるときの位置にぴったりあわせて終わり
            ikTarget.Position = targetPos; 
            ikTarget.Rotation = keyboardRot;
            
        }

        private IEnumerator KeyUpRoutine(IKTargets target, Vector3 targetPos)
        {
            bool isLeftHand = (target == IKTargets.LHand);
            IKDataRecord ikTarget = isLeftHand ? _leftHand : _rightHand;
            //NOTE: 第2項は手首を正面に向けるための前処理みたいなファクターです
            var keyboardRot = 
                _keyboard.GetKeyboardRotation() * 
                Quaternion.AngleAxis(isLeftHand ? 90 : -90, Vector3.up);
            var keyboardRootPos = _keyboard.transform.position;
            var keyboardUp = _keyboard.KeyboardUp;

            float startTime = Time.time;
            float targetVertical = Vector3.Dot(targetPos - keyboardRootPos, keyboardUp);
            
            while (Time.time - startTime < keyboardMotionDuration)
            {
                //NOTE: 歴史的経緯により、+0.5することで後半の動作をするように仕向ける
                float rate = (Time.time - startTime) / keyboardMotionDuration + 0.5f;

                //NOTE: キー上げの時点で水平方向が合ってなかった場合、ぴったり合わせてしまう(あえてlerpしない)
                Vector3 lerpApproach = targetPos;
                //Y成分に相当するところをキャンセルしておく
                lerpApproach -= keyboardUp * Vector3.Dot(lerpApproach - keyboardRootPos, keyboardUp);

                //離れるとき: キーボードから垂直方向に手を引き上げる。Lerpの係数は1から0に戻っていくことに注意
                float vertical = Mathf.Lerp(
                    targetVertical + YOffsetAfterKeyDown, 
                    targetVertical,
                    verticalApproachCurve.Evaluate(rate));
                ikTarget.Position = lerpApproach + keyboardUp * vertical;
                
                //一応Lerpしてるけどあんまり必要ないかもね
                ikTarget.Rotation = Quaternion.Slerp(
                    ikTarget.Rotation,
                    keyboardRot,
                    0.2f
                );

                if (rate >= 1.0f)
                {
                    break;
                }

                yield return null;
            }

            //最後: ピッタリ合わせておしまい
            ikTarget.Position = targetPos + keyboardUp * YOffsetAfterKeyDown; 
            ikTarget.Rotation = keyboardRot;
            
        }
        
        private void UpdateLeftHandCoroutine(IEnumerator routine)
        {
            if (_leftHandMoveCoroutine != null)
            {
                StopCoroutine(_leftHandMoveCoroutine);
            }
            _leftHandMoveCoroutine = StartCoroutine(routine);
        }

        private void UpdateRightHandCoroutine(IEnumerator routine)
        {
            if (_rightHandMoveCoroutine != null)
            {
                StopCoroutine(_rightHandMoveCoroutine);
            }
            _rightHandMoveCoroutine = StartCoroutine(routine);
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


