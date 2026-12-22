using System;
using System.Collections;
using Baku.VMagicMirror.IK.Utils;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Baku.VMagicMirror.IK
{
    public class ClapMotionHandIKGenerator : HandIkGeneratorBase
    {
        private const int ClapCountMin = 6;
        private const int ClapCountMax = 12;
        
        private readonly ClapMotionHandIkState _leftState;
        private readonly ClapMotionHandIkState _rightState;
        public override IHandIkState LeftHandState => _leftState;
        public override IHandIkState RightHandState => _rightState;

        private readonly ClapMotionKeyPoseCalculator _keyPoseCalculator = new ClapMotionKeyPoseCalculator();
        private readonly ClapMotionTimeTableGenerator _timeTableGenerator = new ClapMotionTimeTableGenerator();
        private readonly ClapMotionPoseInterpolator _poseInterpolator;
        private readonly ClapMotionElbowController _elbowController;
        private readonly ClapFingerController _fingerController;

        private readonly ColliderBasedAvatarParamLoader _avatarParamLoader;
        
        private ClapMotionBodyFollow _bodyFollow;
        private HandPoses _referencePoses;
        private HandPoses _worldPoses;
        private Coroutine _clapCoroutine;
        private bool _leftLeads;

        public bool ClapMotionRunning { get; private set; }
        
        
        public float MotionDuration => _timeTableGenerator.TotalDuration;
        private float _clapTime = 0f;

        public ClapMotionHandIKGenerator(
            HandIkGeneratorDependency dependency, 
            IVRMLoadable vrmLoadable,
            ElbowMotionModifier elbowMotionModifier,
            ColliderBasedAvatarParamLoader avatarParamLoader
            ) : base(dependency)
        {
            _avatarParamLoader = avatarParamLoader;

            _poseInterpolator = new ClapMotionPoseInterpolator(_keyPoseCalculator);
            _fingerController = new ClapFingerController(Dependency.Reactions.FingerController);
            _elbowController = new ClapMotionElbowController(elbowMotionModifier, Dependency.Component);
            
            _leftState = new ClapMotionHandIkState(this, ReactedHand.Left);
            _rightState = new ClapMotionHandIkState(this, ReactedHand.Right);
            vrmLoadable.VrmLoaded += OnVrmLoaded;
            vrmLoadable.VrmDisposing += OnVrmDisposed;
        }

        
        public void RunClapMotion()
        {
            if (_bodyFollow == null)
            {
                return;
            }

            //NOTE: 既に拍手中の場合はモーションのつなげ方に配慮する。
            // - 最初の拍手中 -> 連続で呼びすぎなので無視
            // - それ以降 -> 初動のモーションがやりすぎにならない点にだけ配慮して実行し、ほぼ繋がってるビジュアルにする
            var isAlreadyRunning = ClapMotionRunning;
            if (isAlreadyRunning)
            {
                var (index, _) = _timeTableGenerator.GetClapIndexAndRate(_clapTime);
                //最初の拍手中なので無視
                if (index <= 0)
                {
                    return;
                }
            }

            var motionScale = Random.Range(0.75f, 1f);
            var clapCount = Random.Range(ClapCountMin, ClapCountMax);
            _keyPoseCalculator.MotionScale = motionScale;
            _keyPoseCalculator.HandOffset = _avatarParamLoader.MeanOffset;

            // 手下げなどの開始姿勢には既に体の移動が含まれる。再実行時は補正前の軌道をそのまま引き継ぐ。
            if (!isAlreadyRunning)
            {
                // 連続再生中は構え、指、肘をまとめて同じ利き手に保つ。
                _leftLeads = Dependency.Config.IsLeftHanded.CurrentValue &&
                    Dependency.Config.MotionMode.CurrentValue != BodyMotionMode.GameInputLocomotion;
                _referencePoses = _bodyFollow.ToReference(
                    Dependency.HandIkGetter.GetLeft(), Dependency.HandIkGetter.GetRight());
            }
            _poseInterpolator.Refresh(_referencePoses, isAlreadyRunning, clapCount, _leftLeads);

            _timeTableGenerator.Calculate(
                _referencePoses,
                _poseInterpolator.FirstDistantPoses,
                clapCount,
                motionScale
                );

            _worldPoses = _bodyFollow.ToWorld(_referencePoses);
            
            ClapMotionRunning = true;
            _leftState.RaiseRequest();
            _rightState.RaiseRequest();

            if (_clapCoroutine != null)
            {
                StopCoroutine(_clapCoroutine);
            }
            _clapCoroutine = StartCoroutine(ClapCoroutine());
        }

        private void OnVrmLoaded(VrmLoadedInfo info)
        {
            _keyPoseCalculator.SetupAvatarBodyParameter(info.AvatarBones);
            var headHeight = info.AvatarBones.Head.position.y;
            //0を入れると0除算になるので一応避けておく
            _timeTableGenerator.HeadHeight = Mathf.Max(headHeight, 0.1f);
            _bodyFollow = new ClapMotionBodyFollow(info);
        }

        private void OnVrmDisposed()
        {
            _bodyFollow?.Dispose();
            _bodyFollow = null;
            if (_clapCoroutine != null)
            {
                StopCoroutine(_clapCoroutine);
                _clapCoroutine = null;
            }
            if (ClapMotionRunning)
            {
                ReturnToPreviousState();
            }
        }

        private void OnEnterState()
        {
            _fingerController.Enable(_leftLeads);
        }

        private void OnQuitState()
        {
            _fingerController.Release();
            //この時間は割と適当でもよいが、HandIkIntegrator.HandIkToggleDurationAfterClapに近い値だと無難
            _elbowController.ResetElbowModify(0.6f);
        }

        private IEnumerator ClapCoroutine()
        {
            // 拍手中の再リクエストではステートに入り直さないため、毎回ここで肘の開始位置を取る。
            _elbowController.Begin(_poseInterpolator.FirstCenterPoses, _leftLeads);
            _clapTime = 0f;
            var stateExited = false;
            while (!stateExited || _clapTime < _timeTableGenerator.TotalDuration)
            {
                var (index, rate) = _timeTableGenerator.GetClapIndexAndRate(_clapTime);
                var isEntry = index == ClapMotionTimeTableGenerator.EntryIndex;
                _referencePoses = isEntry
                    ? _poseInterpolator.GetEntryPose(rate)
                    : _poseInterpolator.GetClap(index, rate);

                // ステートを抜けた後は手のIKだけをブレンド元として更新し、指の解放と肘の戻しを妨げない。
                if (!stateExited)
                {
                    _fingerController.UpdatePose(isEntry ? 0f : rate);
                    if (isEntry)
                    {
                        _elbowController.ApplyEntry(_poseInterpolator.FirstDistantPoses, rate);
                    }
                    else
                    {
                        _elbowController.Follow(_referencePoses, Time.deltaTime);
                    }
                }

                if (_clapTime > _timeTableGenerator.MotionStateDuration && !stateExited)
                {
                    stateExited = true;
                    //ステートを戻すが、動作はもう少し続く
                    ReturnToPreviousState();
                }

                _clapTime += Time.deltaTime;
                yield return null;
            }
            _clapCoroutine = null;
        }

        private void ReturnToPreviousState()
        {
            ClapMotionRunning = false;
            _leftState.RaisePrevStateRequest();
            _rightState.RaisePrevStateRequest();
        }

        // 拍手後のブレンド中も、拍手側の姿勢だけに体の動きを反映する。
        public override void LateUpdate()
        {
            if (_bodyFollow != null)
            {
                _worldPoses = _bodyFollow.ToWorld(_referencePoses);
            }
        }
        
        //NOTE: private classだし…ということで相互参照を許容している
        private class ClapMotionHandIkState : IHandIkState
        {
            public ClapMotionHandIkState(ClapMotionHandIKGenerator parent, ReactedHand hand)
            {
                _parent = parent;
                Hand = hand;
            }

            private readonly ClapMotionHandIKGenerator _parent;
            private HandPose Pose => Hand == ReactedHand.Right ? _parent._worldPoses.Right : _parent._worldPoses.Left;
            public IHandIkState PrevState { get; private set; }

            //ブレンド処理をスキップさせ、自力でぜんぶ軌道生成する
            public bool SkipEnterIkBlend => true;

            public Vector3 Position => Pose.Position;
            public Quaternion Rotation => Pose.Rotation;
            public ReactedHand Hand { get; }
            public HandTargetType TargetType => HandTargetType.ClapMotion;

            public event Action<IHandIkState> RequestToUse;
            
            public void RaiseRequest() => RequestToUse?.Invoke(this);

            public void RaisePrevStateRequest()
            {
                if (PrevState != null)
                {
                    RequestToUse?.Invoke(PrevState);
                }
            }

            public void Enter(IHandIkState prevState)
            {
                //拍手し終えたときの遷移先はデフォルトでは遷移元である、ということ
                if (prevState != this)
                {
                    PrevState = prevState;
                }

                //NOTE: 二重呼び出しの防止のため、右手からだけ通知
                if (Hand == ReactedHand.Right)
                {
                    _parent.OnEnterState();
                }
            }

            public void Quit(IHandIkState nextState)
            {
                //NOTE: 二重呼び出しの防止のため、右手からだけ通知
                if (Hand == ReactedHand.Right)
                {
                    _parent.OnQuitState();
                }
            }
        }
    }
}
