using UnityEngine;

namespace Baku.VMagicMirror
{
    // 1モデル分の指。FKを毎フレーム先に適用し、腕IK後に接触が必要な指だけ上書きする。
    internal sealed class FingerContacts
    {
        private readonly Chain[] _chains = new Chain[10];

        public FingerContacts(VRMAvatarBones bones, Transform[][] fingers)
        {
            _hands[0] = new HandMeasurements(bones.LeftHand, bones.LeftMiddleDistal,
                bones.LeftIndexProximal, bones.LeftLittleProximal, bones.LeftThumbProximal, bones.LeftThumbDistal);
            _hands[1] = new HandMeasurements(bones.RightHand, bones.RightMiddleDistal,
                bones.RightIndexProximal, bones.RightLittleProximal, bones.RightThumbProximal, bones.RightThumbDistal);

            for (var i = 0; i < fingers.Length; i++)
            {
                var left = i < FingerConsts.RightThumb;
                var wrist = left ? bones.LeftHand : bones.RightHand;
                var f = fingers[i];
                if (wrist == null || f[0] == null || f[1] == null || f[2] == null) continue;

                var root = wrist.InverseTransformPoint(f[2].position);
                var first = wrist.InverseTransformVector(f[1].position - f[2].position);
                var second = wrist.InverseTransformVector(f[0].position - f[1].position);
                if (!Valid(first) || !Valid(second) || Vector3.Cross(first + second, Vector3.down).sqrMagnitude < 1e-6f)
                    continue;

                var hand = _hands[i / 5];
                var solver = new FingerIkSolver(root, first, second, i % 5 == 0, left, hand.PalmNormal);
                _chains[i] = new Chain(wrist, f, solver, hand, i % 5 == 0);
            }

            for (var side = 0; side < _hands.Length; side++)
            {
                var first = side * 5;
                if (_chains[first + 1] is not { } index) continue;
                var maxHeight = index.TouchReach();
                if (_chains[first + 2] is { } middle)
                    maxHeight = Mathf.Min(maxHeight, middle.TouchReach());
                _touchpadLift[side] = _hands[side].TouchpadWristLift(-index.TouchOffset.y, maxHeight);
            }
        }

        private static bool Valid(Vector3 segment) => segment.sqrMagnitude is > 1e-6f and < 0.04f;

        public Vector3? StrikeOffset(int finger) => _chains[finger]?.StrikeOffset;
        public HandMeasurements Hand(bool left) => _hands[left ? 0 : 1];
        public float HandLength(bool left) => Hand(left).Length;
        public Vector3? Pad(int finger) => _chains[finger]?.Pad;

        public Vector3? TouchpadWristOffset(bool left, Quaternion rotation, Vector3 normal)
        {
            if (_chains[left ? FingerConsts.LeftIndex : FingerConsts.RightIndex] is not { } index) return null;
            return -(rotation * index.TouchOffset) + normal * _touchpadLift[left ? 0 : 1];
        }

        public void Reach(int finger, Vector3 target, float weight, Vector4? seed = null)
        {
            if (weight > 0f) _chains[finger]?.Reach(target, weight, seed);
        }

        public void ApplyGamepadThumb(bool left, Vector3 target, float weight, float deltaTime)
            => _chains[left ? FingerConsts.LeftThumb : FingerConsts.RightThumb]?.ApplyGamepadThumb(target, weight, deltaTime);

        public bool ApplyTypingThumb(bool left, KeyboardProvider keyboard, KeyboardUsage usage,
            Vector3 target, Vector3 normal, float press, float weight)
            => _chains[left ? FingerConsts.LeftThumb : FingerConsts.RightThumb]
                ?.ApplyTypingThumb(keyboard, usage, target, normal, press, weight) ?? false;

        public void PressKey(int finger, Vector3 target, Vector3 normal, float weight)
        {
            if (weight > 0f) _chains[finger]?.Reach(target, weight, null, normal);
        }

        public void TouchPad(bool left, Vector3 point, Vector3 normal, float indexLift, float middleLift, float weight)
        {
            if (weight <= 0) return;
            var first = left ? FingerConsts.LeftThumb : FingerConsts.RightThumb;
            _chains[first + 1]?.Touch(point + normal * indexLift, normal, weight);
            _chains[first + 2]?.Touch(point + normal * middleLift, normal, weight);
            _chains[first]?.Touch(point + normal * (0.009f * Hand(left).Scale), normal, weight);
            ClearSurface(first + 3, point, normal, weight);
            ClearSurface(first + 4, point, normal, weight);
        }

        // 接触させない指は貫通している分だけ浮かせる。
        public void ClearSurface(int finger, Vector3 point, Vector3 normal, float weight)
        {
            if (Pad(finger) is not { } pad) return;
            var depth = Vector3.Dot(point - pad, normal) + 0.002f;
            if (depth > 0 && depth < 0.04f)
            {
                Reach(finger, pad + normal * depth, weight, new Vector4(0, 10, 10, 10));
            }
        }

        private readonly HandMeasurements[] _hands = new HandMeasurements[2];
        private readonly float[] _touchpadLift = new float[2];

#if UNITY_EDITOR
        public void DrawContacts()
        {
            foreach (var chain in _chains) chain?.DrawContact();
        }
#endif

        private sealed class Chain
        {
            private readonly Transform _wrist;
            private readonly Transform[] _bones;
            private readonly FingerIkSolver _solver;
            private readonly Vector3 _padLocal;
            private readonly float _keyScale;
            private readonly TypingThumb _typingThumb;
            private readonly GamepadThumb _gamepadThumb;
            private int _lastGamepadFrame = -1;
            public readonly Vector3 StrikeOffset;
            public readonly Vector3 TouchOffset;
            public Vector3 Pad => _bones[0].TransformPoint(_padLocal);

            private Vector3 _lastTarget;
            private Vector3 _lastNormal;
            private Vector4 _lastSeed;
            private FingerIkSolver.Pose _pose;
            private float _confidence;
            private bool _cached;

#if UNITY_EDITOR
            private int _frame = -1;
            private Vector3 _target;
            private Vector3 _fk;

            public void DrawContact()
            {
                if (_frame < Time.frameCount - 1) return;
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireSphere(_fk, 0.002f);
                Gizmos.color = Color.green;
                Gizmos.DrawWireSphere(_target, 0.003f);
                Gizmos.color = Color.white;
                Gizmos.DrawSphere(Pad, 0.0015f);
                Gizmos.color = Color.red;
                Gizmos.DrawLine(Pad, _target);
            }
#endif

            public Chain(Transform wrist, Transform[] bones, FingerIkSolver solver, HandMeasurements hand, bool thumb)
            {
                _wrist = wrist;
                _bones = bones;
                _solver = solver;
                if (thumb) _gamepadThumb = new GamepadThumb(solver);
                // キーの余裕幅は手首のローカル座標で適用するため、Transformの拡縮分を除く。
                _keyScale = hand.Scale / Mathf.Max(0.001f, Mathf.Abs(wrist.lossyScale.x));
                if (thumb && hand.PalmNormal != Vector3.zero)
                    _typingThumb = new TypingThumb(solver, hand.PalmNormal, hand.TypingThumbFold, _keyScale);
                StrikeOffset = Vector3.Scale(wrist.lossyScale, _typingThumb?.StrikeOffset ?? solver.Evaluate(solver.Strike).Pad);
                TouchOffset = Vector3.Scale(wrist.lossyScale, solver.Evaluate(FingerIkSolver.Touch).Pad);
                _padLocal = bones[0].InverseTransformPoint(wrist.TransformPoint(solver.Evaluate(Vector4.zero).Pad));
            }

            public float TouchReach()
            {
                var angles = FingerIkSolver.Touch;
                angles.y = 30f;
                var pose = _solver.Evaluate(angles);
                return -_wrist.lossyScale.y * Mathf.Min(pose.Pad.y, _solver.Tip(pose).y);
            }

            public bool ApplyTypingThumb(KeyboardProvider keyboard, KeyboardUsage usage,
                Vector3 target, Vector3 keyNormal, float press, float weight)
            {
                if (_typingThumb == null) return false;
                var rest = _typingThumb.Rest;
                var lift = press >= 1 ? 0 : Mathf.Min(Clearance(rest.Pad), Clearance(_solver.Tip(rest)));
                var pose = _typingThumb.Solve(lift, _wrist.InverseTransformPoint(target),
                    _wrist.InverseTransformDirection(keyNormal), press);
                Apply(pose, weight, press > 0 ? target : _wrist.TransformPoint(pose.Pad));
                return true;

                float Clearance(Vector3 sample)
                {
                    if (!keyboard.TryGetSurface(_wrist.TransformPoint(sample), usage, out var point, out var normal))
                        return 0;
                    return _typingThumb.ClearanceAngle(sample, _wrist.InverseTransformPoint(point),
                        _wrist.InverseTransformDirection(normal));
                }
            }

            public void Touch(Vector3 target, Vector3 normal, float weight)
            {
                var pose = _solver.SolveTouch(_wrist.InverseTransformPoint(target), _wrist.InverseTransformDirection(normal));
                var pad = _wrist.TransformPoint(pose.Pad);
                Apply(pose, weight, pad + normal * Vector3.Dot(target - pad, normal));
            }

            public void ApplyGamepadThumb(Vector3 target, float weight, float deltaTime)
            {
                // キーボード等から持ち替えたときは前の握り方を引き継がない。
                var pose = _gamepadThumb.Update(_wrist.InverseTransformPoint(target), deltaTime,
                    _lastGamepadFrame != Time.frameCount - 1);
                _lastGamepadFrame = Time.frameCount;
                Apply(pose, weight, target);
            }

            public void Reach(Vector3 target, float weight, Vector4? seed, Vector3 keyNormal = default)
            {
                var local = _wrist.InverseTransformPoint(target);
                var normal = _wrist.InverseTransformDirection(keyNormal);
                var initial = seed ?? _solver.Strike;
                // 握り続けているときなど、手首に対して0.25mm未満の変化は無視する。
                if (!_cached || initial != _lastSeed || normal != _lastNormal ||
                    (local - _lastTarget).sqrMagnitude > 0.00025f * 0.00025f)
                {
                    _pose = normal == Vector3.zero
                        ? _solver.Solve(local, initial, out _confidence)
                        : _solver.SolveKey(local, normal, out _confidence, _keyScale);
                    _lastNormal = normal;
                    _lastSeed = initial;
                    _lastTarget = local;
                    _cached = true;
                }

                Apply(_pose, weight * _confidence, target);
            }

            private void Apply(FingerIkSolver.Pose pose, float rate, Vector3 target)
            {
#if UNITY_EDITOR
                _frame = Time.frameCount;
                _target = target;
                _fk = Pad;
#endif
                _bones[2].localRotation = Quaternion.Slerp(_bones[2].localRotation, pose.Root, rate);
                _bones[1].localRotation = Quaternion.Slerp(_bones[1].localRotation, pose.Middle, rate);
                _bones[0].localRotation = Quaternion.Slerp(_bones[0].localRotation, pose.End, rate);
            }
        }
    }
}
