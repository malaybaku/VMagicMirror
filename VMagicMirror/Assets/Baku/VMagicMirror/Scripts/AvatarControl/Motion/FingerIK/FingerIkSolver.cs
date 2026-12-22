using UnityEngine;

namespace Baku.VMagicMirror
{
    // ControlRigの手首座標系で計算する。角度は付け根の開き、付け根・中間・末節の曲げの順。
    // 親指のみ、開きの代わりに対立方向への回転を使う。
    public sealed class FingerIkSolver
    {
        public readonly struct Pose
        {
            public readonly Quaternion Root, Middle, End;
            public readonly Vector3 Pad;

            public Pose(Quaternion root, Quaternion middle, Quaternion end, Vector3 pad)
                => (Root, Middle, End, Pad) = (root, middle, end, pad);
        }

        private readonly Vector3 _root, _first, _second, _pad, _tip;
        private readonly Vector3 _openAxis, _bendAxis;
        private readonly bool _thumb;
        private readonly float _length;
        private readonly float _thumbLimit;

        public FingerIkSolver(Vector3 root, Vector3 first, Vector3 second, bool thumb, bool left,
            Vector3 palmNormal = default)
        {
            _root = root;
            _first = first;
            _second = second;
            _thumb = thumb;
            var side = left ? -1f : 1f;
            _openAxis = thumb ? Vector3.right : Vector3.up * side;
            _bendAxis = thumb ? Vector3.up * side : Vector3.Cross(first + second, Vector3.down).normalized;

            // Distalの原点は指先ではない。隣の指節から末節の長さと指腹の厚みを推定する。
            var padDirection = Vector3.Cross(_bendAxis, second).normalized;
            _pad = second * (thumb ? 0.72f : 0.65f) + padDirection * (second.magnitude * 0.28f);
            // 押下時には指腹より先の爪側が先に面に触れる場合がある。
            _tip = second * (thumb ? 1.16f : 1.06f);
            _length = first.magnitude + second.magnitude + _pad.magnitude;
            if (_length < 0.001f) throw new System.ArgumentException("Invalid finger length");
            if (thumb && palmNormal != Vector3.zero) _thumbLimit = ThumbLimit(palmNormal);
        }

        public Vector4 Strike => _thumb ? new Vector4(38, 5, 10, 10) : new Vector4(0, 15, 24, 14);
        public static readonly Vector4 Touch = new(0, 16, 8, 5);
        private static readonly Vector4 ThumbMin = new(-15, -56, 0, 0);
        private static readonly Vector4 ThumbMax = new(105, 55, 65, 70);

        internal Vector3 Root => _root;
        internal Vector3 First => _first;
        internal float Length => _length;

        public Vector3 Tip(Pose pose) =>
            pose.Pad + pose.Root * (pose.Middle * (pose.End * (_tip - _pad)));

        // キー中央に指腹を向け、指先が面の下に出る分だけ法線方向に逃がす。
        public Pose SolveKey(Vector3 target, Vector3 normal, out float weight, float scale = 1f)
        {
            var pose = Solve(target, Strike, out weight);
            var depth = Vector3.Dot(pose.Pad - Tip(pose), normal);
            // 横向きでキーを押す親指は側面の厚みも見込む。
            var margin = (_thumb ? 0.004f : 0.001f) * scale;
            var lift = Mathf.Clamp(depth + margin, margin, 0.009f * scale);
            return Solve(target + normal * lift, Strike, out weight);
        }

        private static Vector4 TouchThumb(float opposition) => new(opposition, -8, 8, 6);

        // Tポーズの親指の向きはモデルごとに異なる。付け根から次の関節・指先への
        // 両方向が手の平面より4度以上掌側に残る限界を、読み込み時に一度だけ求める。
        private float ThumbLimit(Vector3 palmNormal)
        {
            var pose = Evaluate(TouchThumb(0));
            var first = (pose.Root * _first).normalized;
            var tip = (Tip(pose) - _root).normalized;
            if (first.z < 0.1f || tip.z < 0.1f) return 0;
            var limit = -Mathf.Sin(4f * Mathf.Deg2Rad);
            var low = -30f;
            var high = 25f;
            for (var i = 0; i < 10; i++)
            {
                var angle = (low + high) * 0.5f;
                var normal = Quaternion.AngleAxis(-angle, _openAxis) * palmNormal;
                if (Mathf.Max(Vector3.Dot(normal, first), Vector3.Dot(normal, tip)) > limit) low = angle;
                else high = angle;
            }
            return high;
        }

        // パッドでは指を伸ばし気味に保ち、面内で指腹が少し滑るのを許す。
        // 親指はパッドに埋まっても手の甲側に反らさない。平面を求められなければ従来の0度まで。
        public Pose SolveTouch(Vector3 point, Vector3 normal)
        {
            var angles = _thumb ? TouchThumb(_thumbLimit + 8f) : Touch;
            var pose = Evaluate(angles);
            for (var i = 0; i < 4; i++)
            {
                var padHeight = Vector3.Dot(pose.Pad - point, normal);
                var tipHeight = Vector3.Dot(Tip(pose) - point, normal);
                var height = Mathf.Min(padHeight, tipHeight);
                if (_thumb)
                {
                    var joint = _root + pose.Root * _first;
                    height = Mathf.Min(height, Vector3.Dot(joint - point, normal));
                    if (height >= 0 || angles.x <= _thumbLimit) break;
                }
                if (Mathf.Abs(height) < 0.0002f) break;
                var axis = _thumb ? _openAxis : _bendAxis;
                var slope = Vector3.Dot(Vector3.Cross(axis, pose.Pad - _root), normal);
                if (slope >= -0.001f) break;
                var step = Mathf.Clamp(-height / slope * Mathf.Rad2Deg, -20f, 20f);
                if (_thumb) angles.x = Mathf.Max(angles.x + step, _thumbLimit);
                else angles.y = Mathf.Clamp(angles.y + step, -12f, 36f);
                pose = Evaluate(angles);
            }
            return pose;
        }

        public Pose Evaluate(Vector4 angles)
        {
            var root = Quaternion.AngleAxis(angles.x, _openAxis) * Quaternion.AngleAxis(angles.y, _bendAxis);
            var middle = Quaternion.AngleAxis(angles.z, _bendAxis);
            var end = Quaternion.AngleAxis(angles.w, _bendAxis);
            return new Pose(root, middle, end, _root + root * (_first + middle * (_second + end * _pad)));
        }

        public Pose Solve(Vector3 target, Vector4 seed, out float weight)
        {
            var pose = FindPose(target, seed, false, out _, out var errorSquared);
            // 通常の接触は、大きく外れるときにFKへ戻す。
            weight = Mathf.InverseLerp(0.65f, 0.12f, Mathf.Sqrt(errorSquared) / _length);
            return pose;
        }

        // 次の探索を続けられるよう、最終反復ではなく採用した姿勢の角度を返す。
        internal Pose TrackThumb(Vector3 target, Vector4 seed, out Vector4 bestAngles)
            => FindPose(target, seed, true, out bestAngles, out _);

        private Pose FindPose(Vector3 target, Vector4 seed, bool tracking, out Vector4 bestAngles, out float bestError)
        {
            var angles = seed;
            bestAngles = seed;
            var best = Evaluate(angles);
            bestError = (target - best.Pad).sqrMagnitude;
            var pose = best;
            // スティックと十字キーを行き来する親指は、他の指より探索する角度が大きい。
            var iterations = _thumb ? 8 : 5;
            // スティックの微小な移動が数フレーム分まとめて反映されないよう、追従時は早期終了の閾値を下げる。
            var tolerance = tracking ? 0.00005f : 0.0005f;
            for (var i = 0; i < iterations && bestError > tolerance * tolerance; i++)
            {
                var middle = _root + pose.Root * _first;
                var end = middle + pose.Root * (pose.Middle * _second);
                var bend = pose.Root * _bendAxis;
                var a = Vector3.Cross(_openAxis, pose.Pad - _root);
                var b = Vector3.Cross(bend, pose.Pad - _root);
                var c = Vector3.Cross(bend, pose.Pad - middle);
                var d = Vector3.Cross(bend, pose.Pad - end);
                var residual = target - pose.Pad;
                if (tracking)
                {
                    // 可動限界の外向きにしか誤差を減らせない軸を除き、残った軸で追う。
                    // 全軸で解いた後に角度を切り詰めるだけだと、限界付近で指先が跳ねる。
                    a = MovableAxis(a, residual, angles.x, ThumbMin.x, ThumbMax.x);
                    b = MovableAxis(b, residual, angles.y, ThumbMin.y, ThumbMax.y);
                    c = MovableAxis(c, residual, angles.z, ThumbMin.z, ThumbMax.z);
                    d = MovableAxis(d, residual, angles.w, ThumbMin.w, ThumbMax.w);
                }
                var delta = Step(a, b, c, d, residual, _length * 0.075f);
                angles += delta * Mathf.Min(Mathf.Rad2Deg, 28f / Mathf.Max(0.001f, delta.magnitude));
                if (_thumb)
                {
                    angles = Vector4.Min(ThumbMax, Vector4.Max(ThumbMin, angles));
                }
                else
                {
                    angles.x = Mathf.Clamp(angles.x, -20, 20);
                    angles.y = Mathf.Clamp(angles.y, -12, 90);
                    angles.z = Mathf.Clamp(angles.z, 0, 105);
                    angles.w = Mathf.Clamp(angles.w, 0, Mathf.Min(75, 12 + angles.z * 0.9f));
                }
                pose = Evaluate(angles);
                var error = (target - pose.Pad).sqrMagnitude;
                if (error < bestError)
                {
                    best = pose;
                    bestAngles = angles;
                    bestError = error;
                }
            }
            return best;
        }

        private static Vector3 MovableAxis(Vector3 derivative, Vector3 residual, float angle, float min, float max)
        {
            if (angle > min && angle < max) return derivative;
            var direction = Vector3.Dot(derivative, residual);
            return (angle <= min && direction < 0) || (angle >= max && direction > 0)
                ? Vector3.zero : derivative;
        }

        // 減衰最小二乗法。Jの列は各回転軸に対する指腹位置の微分。
        // J^T (J J^T + λ² I)^-1 e を3行の外積で求め、反復中の配列確保を避ける。
        private static Vector4 Step(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 error, float damping)
        {
            var x = new Vector4(a.x, b.x, c.x, d.x);
            var y = new Vector4(a.y, b.y, c.y, d.y);
            var z = new Vector4(a.z, b.z, c.z, d.z);
            var l = damping * damping;
            var r0 = new Vector3(x.sqrMagnitude + l, Vector4.Dot(x, y), Vector4.Dot(x, z));
            var r1 = new Vector3(r0.y, y.sqrMagnitude + l, Vector4.Dot(y, z));
            var r2 = new Vector3(r0.z, r1.z, z.sqrMagnitude + l);
            var cofactor = Vector3.Cross(r1, r2);
            var v = (error.x * cofactor + error.y * Vector3.Cross(r2, r0) + error.z * Vector3.Cross(r0, r1))
                / Vector3.Dot(r0, cofactor);
            return x * v.x + y * v.y + z * v.z;
        }
    }
}
