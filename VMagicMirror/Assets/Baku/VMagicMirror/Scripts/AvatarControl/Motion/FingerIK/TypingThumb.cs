using UnityEngine;

namespace Baku.VMagicMirror
{
    // キーボード専用。横の開きと先の2関節を固定し、付け根の1軸で待機・貫通回避・打鍵を行う。
    public sealed class TypingThumb
    {
        private readonly FingerIkSolver _solver;
        private readonly Vector3 _axis;
        private readonly float _minAngle;
        private readonly float _scale;
        private const float PressAngle = 9f;
        private const float ContactMargin = 0.00525f;

        public readonly FingerIkSolver.Pose Rest;
        private readonly FingerIkSolver.Pose _strike;

        public TypingThumb(FingerIkSolver solver, Vector3 palmNormal, float fold, float scale)
        {
            _solver = solver;
            _scale = scale;
            var pose = solver.Evaluate(Vector4.Lerp(new Vector4(0, 9, 10, 10), new Vector4(0, 24, 12, 6), fold));
            var tip = solver.Tip(pose) - solver.Root;
            var forward = Vector3.ProjectOnPlane(tip, palmNormal).normalized;
            _axis = Vector3.Cross(forward, -palmNormal);

            // 手のひらを基準に、Tポーズで下を向く親指も起こす。
            // 第2関節と指先の両方が掌側に残る範囲でのみ、さらに持ち上げられる。
            float DownAngle(Vector3 direction) => Mathf.Atan2(-Vector3.Dot(direction, palmNormal),
                Vector3.Dot(direction, forward)) * Mathf.Rad2Deg;
            var tipAngle = DownAngle(tip);
            var limit = Mathf.Clamp(2f - Mathf.Min(tipAngle, DownAngle(pose.Root * solver.First)), -32f, 25f);
            // もともと浅い場合は下げず、手の甲側に反る場合だけ下限まで戻す。
            var rest = Mathf.Max(limit, Mathf.Min(8f - tipAngle, 0));
            _minAngle = limit - rest;
            Rest = Rotate(pose, rest);
            _strike = Rotate(Rest, PressAngle);
        }

        private FingerIkSolver.Pose Rotate(FingerIkSolver.Pose pose, float angle)
        {
            var rotation = Quaternion.AngleAxis(angle, _axis);
            return new FingerIkSolver.Pose(rotation * pose.Root, pose.Middle, pose.End,
                _solver.Root + rotation * (pose.Pad - _solver.Root));
        }

        // 指の側面の厚みを見込んだ打点。これがキー中央に来るように手首を置く。
        public Vector3 StrikeOffset
        {
            get
            {
                var depth = Mathf.Max(0, _strike.Pad.y - _solver.Tip(_strike).y);
                return _strike.Pad - Vector3.up * (depth + ContactMargin * _scale);
            }
        }

        // 指腹・指先のそれぞれの直下にあるキーに対して、必要な分だけ待機姿勢から起こす。
        public float ClearanceAngle(Vector3 sample, Vector3 point, Vector3 normal)
        {
            var gap = Vector3.Dot(sample - point, normal) - 0.010f * _scale;
            if (gap >= 0) return 0;
            return Mathf.Clamp(Correction(sample, normal, gap), _minAngle, 0);
        }

        public FingerIkSolver.Pose Solve(float clearanceAngle, Vector3 target, Vector3 normal, float press)
        {
            if (press <= 0) return clearanceAngle < 0 ? Rotate(Rest, clearanceAngle) : Rest;

            // 手首の追従遅れやキーの傾きによる高さのずれだけを吸収する。
            var tip = _solver.Tip(_strike);
            var contact = Vector3.Dot(_strike.Pad - tip, normal) > 0 ? tip : _strike.Pad;
            var gap = Vector3.Dot(contact - target, normal) - ContactMargin * _scale;
            var angle = Mathf.Clamp(PressAngle + Correction(contact, normal, gap), _minAngle, PressAngle + 6f);
            return Rotate(Rest, Mathf.Lerp(clearanceAngle, angle, press));
        }

        private float Correction(Vector3 sample, Vector3 normal, float gap)
        {
            var slope = Vector3.Dot(Vector3.Cross(_axis, sample - _solver.Root), normal);
            return slope < -0.001f ? -gap / slope * Mathf.Rad2Deg : 0;
        }
    }
}
