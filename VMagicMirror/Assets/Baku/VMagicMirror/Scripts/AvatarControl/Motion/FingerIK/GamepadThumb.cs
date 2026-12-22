using UnityEngine;

namespace Baku.VMagicMirror
{
    // 手首座標で前回の姿勢から追う。届かないときもFKに戻さず、可動域内で目標方向を向く。
    public sealed class GamepadThumb
    {
        private static readonly Vector4 InitialAngles = new(55, -5, 24, 15);
        private const float DegreesPerSecond = 720f;
        private readonly FingerIkSolver _solver;
        private Vector4 _angles;
        private Vector3 _lastTarget;
        private FingerIkSolver.Pose _pose;
        private bool _initialized;
        private bool _settled;

        public GamepadThumb(FingerIkSolver solver) => _solver = solver;

        public FingerIkSolver.Pose Update(Vector3 target, float deltaTime, bool reset = false)
        {
            var start = reset || !_initialized;
            target = _solver.Root + Vector3.ClampMagnitude(target - _solver.Root, _solver.Length);
            if (!start && _settled && (target - _lastTarget).sqrMagnitude < 0.0001f * 0.0001f)
                return _pose;

            var pose = _solver.TrackThumb(target, start ? InitialAngles : _angles, out var goal);
            // 持ち替え時は手全体のブレンドに任せる。追従中は目標が止まっても制限分を動き切る。
            _angles = start ? goal : Vector4.MoveTowards(_angles, goal, DegreesPerSecond * deltaTime);
            _settled = _angles == goal;
            _pose = _settled ? pose : _solver.Evaluate(_angles);
            _lastTarget = target;
            _initialized = true;
            return _pose;
        }
    }
}
