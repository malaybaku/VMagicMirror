using System;

namespace Baku.VMagicMirror.IK
{
    // ステートと購読先は物理的な左右に固定し、入力を要求する側だけを切り替える。
    public abstract class PointerHandIkGenerator : HandIkGeneratorBase
    {
        private readonly State _left;
        private readonly State _right;

        protected PointerHandIkGenerator(HandIkGeneratorDependency dependency, HandTargetType type)
            : base(dependency)
        {
            _left = new State(this, ReactedHand.Left, type);
            _right = new State(this, ReactedHand.Right, type);
        }

        public sealed override IHandIkState LeftHandState => _left;
        public sealed override IHandIkState RightHandState => _right;

        protected bool IsLeft => Dependency.Config.IsLeftHanded.CurrentValue;
        private State Current => IsLeft ? _left : _right;
        protected IKDataRecord HandPose => Current;
        protected bool NeedsReset { get; set; } = true;
        internal void ResetPointer() => NeedsReset = true;

        // 追跡中・拍手中など、要求が拒否された場合は指やパーティクルを動かさない。
        protected bool RequestHand()
        {
            Current.Request();
            return Dependency.Config.DominantTarget == Current.TargetType;
        }

        protected bool RequestHandForButton(string button)
        {
            // 以前の利き手やデバイスで押したボタンの解放だけで、新しい手を呼び戻さない。
            if (button is MouseButtonEventNames.LUp or MouseButtonEventNames.MUp or MouseButtonEventNames.RUp)
                return Dependency.Config.DominantTarget == Current.TargetType;

            return RequestHand();
        }

        protected abstract void OnEnter(bool left);
        protected abstract void OnQuit(bool left, HandTargetType next);

        private sealed class State : IKDataRecord, IHandIkState
        {
            private readonly PointerHandIkGenerator _owner;

            public State(PointerHandIkGenerator owner, ReactedHand hand, HandTargetType type)
                => (_owner, Hand, TargetType) = (owner, hand, type);

            public ReactedHand Hand { get; }
            public HandTargetType TargetType { get; }
            public bool SkipEnterIkBlend => false;
            public event Action<IHandIkState> RequestToUse;
            public void Request() => RequestToUse?.Invoke(this);
            public void Enter(IHandIkState prevState) => _owner.OnEnter(Hand == ReactedHand.Left);
            public void Quit(IHandIkState nextState) => _owner.OnQuit(Hand == ReactedHand.Left, nextState.TargetType);
        }
    }
}
