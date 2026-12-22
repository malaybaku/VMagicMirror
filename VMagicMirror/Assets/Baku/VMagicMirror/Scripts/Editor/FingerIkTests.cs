using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Baku.VMagicMirror.Tests
{
    public class FingerIkTests
    {
        [TestCase(false, false)]
        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void ReachesKnownPadPosition(bool thumb, bool left)
        {
            var side = left ? -1 : 1;
            var direction = new Vector3(side, 0, thumb ? 1 : 0).normalized;
            var solver = new FingerIkSolver(direction * 0.05f, direction * 0.03f, direction * 0.02f, thumb, left);
            var desired = thumb ? new Vector4(62, 10, 25, 20) : new Vector4(-8, 28, 45, 26);
            var target = solver.Evaluate(desired).Pad;
            var result = solver.Solve(target, solver.Strike, out var weight);
            Assert.That(weight, Is.EqualTo(1));
            Assert.That(Vector3.Distance(result.Pad, target), Is.LessThan(0.002f));
        }

        [Test]
        public void ThumbCanMoveAcrossPalmForDPad()
        {
            // 手が小さいと十字キーの手前側で、親指の付け根を大きく開く必要がある。
            var solver = new FingerIkSolver(new Vector3(0.022f, -0.009f, 0.023f),
                new Vector3(0.013f, -0.003f, 0.009f), new Vector3(0.014f, -0.003f, 0.012f), true, false);
            var goal = solver.Evaluate(new Vector4(65, -54, 10, 6)).Pad;
            var result = solver.Solve(goal, new Vector4(55, -5, 24, 15), out var weight);
            Assert.That(weight, Is.EqualTo(1));
            Assert.That(Vector3.Distance(goal, result.Pad), Is.LessThan(0.002f));
        }

        [Test]
        public void MissingIndexRootFallsBackToDefaultThumbAxis()
        {
            var t = new GameObject().transform;
            try
            {
                var fingers = new[] { new[] { t, t, t }, new[] { t, t, null } };
                Assert.That(FingerRotationAxisGetter.GetFingerBendRotationAxis(0, fingers), Is.EqualTo(Vector3.down));
            }
            finally
            {
                Object.DestroyImmediate(t.gameObject);
            }
        }

        [Test]
        public void TouchpadClickMovesKnuckleAndKeepsOtherJointsRelaxed()
        {
            var finger = new FingerIkSolver(Vector3.right * 0.055f, Vector3.right * 0.028f,
                Vector3.right * 0.017f, false, false);
            var point = finger.Evaluate(FingerIkSolver.Touch).Pad;
            var hover = finger.SolveTouch(point + Vector3.up * 0.006f, Vector3.up);
            var click = finger.SolveTouch(point, Vector3.up);
            Assert.That(hover.Pad.y - click.Pad.y, Is.EqualTo(0.006f).Within(0.0005f));
            Assert.That(Quaternion.Angle(hover.Root, click.Root), Is.GreaterThan(4));
            Assert.That(hover.Middle, Is.EqualTo(click.Middle));
            Assert.That(hover.End, Is.EqualTo(click.End));
            Assert.That(Quaternion.Angle(Quaternion.identity, hover.Middle), Is.LessThan(10));
        }

        [Test]
        public void TouchpadRaisesThumbWhenPlaneIsReachable()
        {
            var thumb = new FingerIkSolver(new Vector3(0.01f, -0.014f, 0.009f),
                new Vector3(0.022f, -0.004f, 0.024f), new Vector3(0.014f, -0.003f, 0.013f), true, false);
            var point = Vector3.down * 0.024f;
            var pose = thumb.SolveTouch(point, Vector3.up);
            Assert.That(Mathf.Min(pose.Pad.y, thumb.Tip(pose).y), Is.EqualTo(point.y).Within(0.0005f));
        }

        [Test]
        public void TouchpadStopsThumbAtNeutralEvenWhenItPenetratesPlane()
        {
            var thumb = new FingerIkSolver(new Vector3(0.01f, -0.014f, 0.009f),
                new Vector3(0.022f, -0.004f, 0.024f), new Vector3(0.014f, -0.003f, 0.013f), true, false);
            var point = Vector3.down * 0.012f;
            var pose = thumb.SolveTouch(point, Vector3.up);
            Assert.That(Vector3.Angle(pose.Root * Vector3.up, Vector3.up), Is.LessThan(0.01f));
            Assert.That(thumb.Tip(pose).y, Is.LessThan(point.y));
        }

        [Test]
        public void TouchpadUsesPalmInsteadOfThumbRestPoseAsLimit()
        {
            var root = new Vector3(0.009f, -0.015f, 0.009f);
            var first = new Vector3(0.021f, -0.011f, 0.023f);
            var second = new Vector3(0.016f, -0.006f, 0.006f);
            var normal = new Vector3(0.08f, 1, -0.04f).normalized;
            var thumb = new FingerIkSolver(root, first, second, true, false, normal);
            var pose = thumb.SolveTouch(Vector3.zero, Vector3.up);
            var joint = pose.Root * first;
            Assert.That(joint.y, Is.GreaterThan(first.y));
            Assert.That(Vector3.Dot(joint.normalized, normal), Is.InRange(-0.1f, -0.06f));
            Assert.That(Vector3.Dot(thumb.Tip(pose) - root, normal), Is.LessThan(0));
        }

        [TestCase(0.5f, 8f / 12f)]
        [TestCase(0.8f, 0.8f)]
        [TestCase(1f, 1f)]
        [TestCase(1.3f, 1.3f)]
        [TestCase(2f, 17f / 12f)]
        public void HandScaleBoundsTypingAndTouchpadMotion(float ratio, float expected)
        {
            var wrist = new GameObject().transform;
            try
            {
                wrist.rotation = Quaternion.Euler(30, 100, 0);
                Transform Bone(Vector3 offset)
                {
                    var bone = new GameObject().transform;
                    bone.SetParent(wrist, false);
                    bone.localPosition = offset * ratio;
                    return bone;
                }
                var hand = new HandMeasurements(wrist, Bone(Vector3.right * 0.114f),
                    Bone(new Vector3(0.06f, 0, 0.022f)), Bone(new Vector3(0.05f, 0, -0.02f)),
                    Bone(Vector3.down * 0.013f));
                Assert.That(hand.PalmNormal.y, Is.EqualTo(1f).Within(1e-5f));
                Assert.That(hand.EstimatedWristToTip, Is.EqualTo(0.12f * expected).Within(1e-6f));
                Assert.That(hand.KeyApproachLift, Is.EqualTo(0.009f * expected).Within(1e-6f));
                Assert.That(hand.KeyReleaseLift, Is.EqualTo(0.015f * expected).Within(1e-6f));
                Assert.That(hand.TouchpadWristLift(0.06f, 0.08f), Is.EqualTo(0.006f * expected).Within(1e-6f));
                Assert.That(hand.TouchpadWristLift(0.01f, 0.08f), Is.EqualTo(0.013f * expected).Within(1e-6f));
                var height = 0.013f * ratio + 0.015f * expected;
                Assert.That(hand.TouchpadWristLift(height, 0.08f), Is.EqualTo(0.008f * expected).Within(1e-6f));
                Assert.That(hand.TouchpadWristLift(0.03f, 0.032f), Is.EqualTo(0.002f).Within(1e-6f));
            }
            finally
            {
                Object.DestroyImmediate(wrist.gameObject);
            }
        }

        [Test]
        public void TypingThumbFoldDependsOnOverhangRelativeToPalmWidth()
        {
            var wrist = new GameObject().transform;
            try
            {
                Transform Bone(float x, float z)
                {
                    var t = new GameObject().transform;
                    t.SetParent(wrist, false);
                    t.localPosition = new Vector3(x, 0, z);
                    return t;
                }
                var index = Bone(0.06f, 0.02f);
                var little = Bone(0.06f, -0.02f);
                var thumb = Bone(0.01f, 0.01f);
                var distal = Bone(0.05f, 0.038f);
                float Fold() => new HandMeasurements(wrist, null, index, little, thumb, distal).TypingThumbFold;

                Assert.That(Fold(), Is.Zero);
                distal.localPosition = new Vector3(0.05f, -0.015f, 0.05f);
                Assert.That(Fold(), Is.EqualTo(0.5f).Within(1e-5f));
                wrist.localScale = new Vector3(-1, 1, 1) * 0.7f;
                wrist.rotation = Quaternion.Euler(20, -65, 10);
                Assert.That(Fold(), Is.EqualTo(0.5f).Within(1e-5f));
                distal.localPosition = new Vector3(0.05f, -0.015f, 0.065f);
                Assert.That(Fold(), Is.EqualTo(1));
                Assert.That(new HandMeasurements(wrist, null, index, null, thumb, distal).TypingThumbFold, Is.Zero);
                Assert.That(new HandMeasurements(wrist, null, index, little, thumb, null).TypingThumbFold, Is.Zero);
            }
            finally
            {
                Object.DestroyImmediate(wrist.gameObject);
            }
        }

        [Test]
        public void MissingHandBonesKeepDefaultScaleAndDisablePalmCorrection()
        {
            var hand = new HandMeasurements(null, null, null, null, null);
            Assert.That(hand.Scale, Is.EqualTo(1f));
            Assert.That(hand.EstimatedWristToTip, Is.EqualTo(0.12f));
            Assert.That(hand.PalmNormal, Is.EqualTo(Vector3.zero));
        }

        [TestCase(false, false)]
        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void TypingThumbLowersFromRestWithoutUnfolding(bool left, bool wide)
        {
            var side = left ? -1 : 1;
            var root = wide ? new Vector3(0.002f * side, -0.007f, 0.018f) : new Vector3(0.009f * side, -0.015f, 0.009f);
            var first = wide ? new Vector3(0.032f * side, -0.003f, 0.033f) : new Vector3(0.021f * side, -0.011f, 0.023f);
            var second = wide ? new Vector3(0.021f * side, -0.002f, 0.019f) : new Vector3(0.016f * side, -0.006f, 0.006f);
            var palm = new Vector3(-0.05f * side, 1, -0.02f).normalized;
            var solver = new FingerIkSolver(root, first, second, true, left, palm);
            var thumb = new TypingThumb(solver, palm, wide ? 1 : 0, 1f);
            var rest = thumb.Rest;
            var previous = rest.Pad;
            for (var i = 0; i <= 10; i++)
            {
                var pose = thumb.Solve(0, thumb.StrikeOffset, Vector3.up, i * 0.1f);
                Assert.That(pose.Middle, Is.EqualTo(rest.Middle));
                Assert.That(pose.End, Is.EqualTo(rest.End));
                Assert.That(Vector3.Dot(pose.Pad - previous, palm), Is.LessThan(0.00001f));
                Assert.That(Mathf.Abs(pose.Pad.z - rest.Pad.z), Is.LessThan(0.005f));
                previous = pose.Pad;
            }
            Assert.That(rest.Pad.y - previous.y, Is.GreaterThan(0.006f));
            var hit = thumb.Solve(0, thumb.StrikeOffset, Vector3.up, 1);
            Assert.That(Vector3.ProjectOnPlane(hit.Pad - thumb.StrikeOffset, Vector3.up).magnitude, Is.LessThan(0.0001f));
            Assert.That(Mathf.Min(hit.Pad.y, solver.Tip(hit).y) - thumb.StrikeOffset.y, Is.InRange(0.004f, 0.007f));
        }

        [Test]
        public void RestingThumbOnlyLiftsAndStaysOnPalmSide()
        {
            var root = new Vector3(0.009f, -0.015f, 0.009f);
            var first = new Vector3(0.021f, -0.011f, 0.023f);
            var solver = new FingerIkSolver(root, first, new Vector3(0.016f, -0.006f, 0.006f), true, false);
            var thumb = new TypingThumb(solver, Vector3.up, 0, 1f);
            var tip = solver.Tip(thumb.Rest);
            Assert.That(tip.y, Is.GreaterThan(solver.Tip(solver.Evaluate(Vector4.zero)).y));
            foreach (var sample in new[] { thumb.Rest.Pad, tip })
            {
                Assert.That(thumb.ClearanceAngle(sample, sample - Vector3.up * 0.02f, Vector3.up), Is.Zero);
                var lift = thumb.ClearanceAngle(sample, sample, Vector3.up);
                var pose = thumb.Solve(lift, Vector3.zero, Vector3.up, 0);
                Assert.That(pose.Pad.y, Is.GreaterThan(thumb.Rest.Pad.y));
                Assert.That(solver.Tip(pose).y, Is.InRange(tip.y, root.y));
                Assert.That((pose.Root * first).y, Is.LessThan(0));
            }
        }

        [Test]
        public void ThumbStrikeLeavesRoomForSideOfThumb()
        {
            var thumb = new FingerIkSolver(new Vector3(0.01f, -0.014f, 0.009f),
                new Vector3(0.022f, -0.004f, 0.024f), new Vector3(0.014f, -0.003f, 0.013f), true, false);
            var target = thumb.Evaluate(thumb.Strike).Pad;
            var pose = thumb.SolveKey(target, Vector3.up, out var weight);
            Assert.That(weight, Is.EqualTo(1));
            Assert.That(pose.Pad.y - target.y, Is.GreaterThan(0.003f));
        }

        [TestCase(0.75f)]
        [TestCase(1.35f)]
        public void KeyClearanceFollowsHandScale(float scale)
        {
            float Clearance(float size)
            {
                var thumb = new FingerIkSolver(new Vector3(0.01f, -0.014f, 0.009f) * size,
                    new Vector3(0.022f, -0.004f, 0.024f) * size, new Vector3(0.014f, -0.003f, 0.013f) * size, true, false);
                var target = thumb.Evaluate(thumb.Strike).Pad;
                return thumb.SolveKey(target, Vector3.up, out _, size).Pad.y - target.y;
            }
            Assert.That(Clearance(scale), Is.EqualTo(Clearance(1f) * scale).Within(0.0005f));
        }

        [TestCase(-24)]
        [TestCase(0)]
        [TestCase(24)]
        public void StrikeKeepsEstimatedNailAboveSlopedKey(float tilt)
        {
            var solver = new FingerIkSolver(Vector3.right * 0.055f, Vector3.right * 0.028f,
                Vector3.right * 0.017f, false, false);
            var target = solver.Evaluate(solver.Strike).Pad;
            var normal = Quaternion.AngleAxis(tilt, Vector3.forward) * Vector3.up;
            var pose = solver.SolveKey(target, normal, out var weight);
            Assert.That(weight, Is.EqualTo(1));
            Assert.That(Vector3.Dot(solver.Tip(pose) - target, normal), Is.GreaterThanOrEqualTo(-0.0005f));
            Assert.That(Vector3.ProjectOnPlane(pose.Pad - target, normal).magnitude, Is.LessThan(0.002f));
        }

        [Test]
        public void GamepadSizeResetsToHandMeasurementsOnAllAxes()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Baku/VMagicMirror/Prefabs/Devices/GamePad.prefab");
            var pad = Object.Instantiate(prefab).GetComponent<GamepadProvider>();
            try
            {
                pad.SetLayoutByParameter(new DeviceLayoutAutoAdjustParameters());
                var scale = pad.transform.localScale.x;
                var position = pad.transform.localPosition;
                pad.transform.localScale *= 1.3f;
                var size = DeviceLayoutAutoAdjustParameters.HandSizeFactor(0.096f, 0.0344f);
                Assert.That(size.Value, Is.EqualTo(0.8f).Within(1e-5f));
                Assert.That(DeviceLayoutAutoAdjustParameters.HandSizeFactor(0.096f, 0), Is.EqualTo(size.Value).Within(1e-5f));
                Assert.That(DeviceLayoutAutoAdjustParameters.HandSizeFactor(0.096f, 0.043f), Is.GreaterThan(size.Value));
                Assert.That(DeviceLayoutAutoAdjustParameters.HandSizeFactor(0, 0), Is.Null);
                pad.SetLayoutByParameter(new DeviceLayoutAutoAdjustParameters
                {
                    ArmLengthFactor = 1.2f, GamepadSizeFactor = size.Value,
                });
                Assert.That(pad.transform.localScale, Is.EqualTo(Vector3.one * (scale * 0.8f)));
                Assert.That(pad.transform.localPosition.z, Is.EqualTo(position.z * 1.2f).Within(1e-5f));
            }
            finally
            {
                Object.DestroyImmediate(pad.gameObject);
            }
        }

        [Test]
        public void LegacyGamepadWidthIsAppliedOnceAcrossLayoutRoundTrips()
        {
            const string json = "{\"gamepad\":{\"scale\":{\"x\":0.8,\"y\":0.7,\"z\":1}},\"gamepadModelScale\":1.5}";
            var data = DeviceLayoutsData.FromJson(json);
            Assert.That(data.gamepad.scale, Is.EqualTo(Vector3.one * 1.2f));
            var saved = JsonUtility.ToJson(data);
            Assert.That(DeviceLayoutsData.FromJson(saved).gamepad.scale, Is.EqualTo(data.gamepad.scale));
        }

        [Test]
        public void MissingGamepadMultiplierKeepsWidthAndOtherDevicesKeepTheirOwnScale()
        {
            const string json = "{\"gamepad\":{\"scale\":{\"x\":0.8,\"y\":1,\"z\":1}},"
                + "\"keyboard\":{\"scale\":{\"x\":0.5,\"y\":1,\"z\":0.5}},"
                + "\"touchPad\":{\"scale\":{\"x\":1,\"y\":2,\"z\":3}}}";
            var data = DeviceLayoutsData.FromJson(json);
            Assert.That(data.gamepad.scale, Is.EqualTo(Vector3.one * 0.8f));
            Assert.That(data.keyboard.scale, Is.EqualTo(Vector3.one * 0.5f));
            Assert.That(data.touchPad.scale, Is.EqualTo(new Vector3(1, 2, 3)));
        }

        [Test]
        public void GamepadScaleMovesBothWristAnchorsAndFingerTargets()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Baku/VMagicMirror/Prefabs/Devices/GamePad.prefab");
            var pad = Object.Instantiate(prefab).GetComponent<GamepadProvider>();
            try
            {
                var left = pad.Contacts(true);
                var right = pad.Contacts(false);
                Assert.That(left.Thumb(GamepadKey.UP, Vector2.zero).z, Is.GreaterThan(left.down.z));
                Assert.That(right.Thumb(GamepadKey.A, Vector2.up), Is.EqualTo(right.down));
                Assert.That(right.Thumb(GamepadKey.Unknown, Vector2.right).x, Is.GreaterThan(right.stick.x));
                float WristSpacing() => Vector3.Distance(pad.GetLeftHand().Item1, pad.GetRightHand().Item1);
                var spacing = WristSpacing();
                var distance = Vector3.Distance(pad.ContactPosition(left.stick), pad.ContactPosition(right.stick));
                Assert.That(distance, Is.GreaterThan(0.03f));
                pad.transform.localScale *= 1.5f;
                Assert.That(Vector3.Distance(pad.ContactPosition(left.stick), pad.ContactPosition(right.stick)),
                    Is.EqualTo(1.5f * distance).Within(1e-5f));
                Assert.That(WristSpacing(), Is.EqualTo(1.5f * spacing).Within(1e-5f));
            }
            finally
            {
                Object.DestroyImmediate(pad.gameObject);
            }
        }

        [Test]
        public void GamepadThumbKeepsReachingWhenOrdinaryContactWouldDropOut()
        {
            var root = new Vector3(0.022f, -0.009f, 0.023f);
            var solver = new FingerIkSolver(root, new Vector3(0.013f, -0.003f, 0.009f),
                new Vector3(0.014f, -0.003f, 0.012f), true, false);
            var thumb = new GamepadThumb(solver);
            var direction = solver.Evaluate(new Vector4(35, 10, 0, 0)).Pad - root;
            var far = root + direction * 4;
            solver.Solve(far, solver.Strike, out var weight);
            Assert.That(weight, Is.Zero);

            var pose = thumb.Update(far, 1f / 60f);
            Assert.That(Vector3.Angle(pose.Pad - root, direction), Is.LessThan(5f));
            Assert.That((pose.Pad - root).magnitude, Is.GreaterThan(direction.magnitude * 0.95f));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void GamepadThumbTracksSmallStickMotionsAtJointLimit(bool left)
        {
            // 親指が掌側に下がり気味で、スティックを回す間に対立方向の回転が下限に達する手。
            var side = left ? -1 : 1;
            var solver = new FingerIkSolver(new Vector3(side * 0.009f, -0.015f, 0.009f),
                new Vector3(side * 0.021f, -0.010f, 0.023f), new Vector3(side * 0.016f, -0.006f, 0.006f), true, left);
            var thumb = new GamepadThumb(solver);
            var center = new Vector3(side * 0.058f, -0.022f, 0.032f);
            var first = thumb.Update(center + Vector3.right * 0.005f, 1f / 60f);
            var previous = first;
            var travel = 0f;
            for (var i = 1; i <= 120; i++)
            {
                var angle = i * Mathf.PI / 60f;
                var target = center + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * 0.005f;
                var pose = thumb.Update(target, 1f / 60f);
                Assert.That(Vector3.Distance(pose.Pad, previous.Pad), Is.LessThan(0.001f));
                Assert.That(Quaternion.Angle(pose.Root, previous.Root), Is.LessThan(3f));
                travel = Mathf.Max(travel, Vector3.Distance(first.Pad, pose.Pad));
                previous = pose;
            }
            Assert.That(travel, Is.GreaterThan(0.007f));
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void GamepadThumbFinishesButtonTransitionAndResetsOnRegrip(int fps)
        {
            var solver = new FingerIkSolver(new Vector3(0.022f, -0.009f, 0.023f),
                new Vector3(0.013f, -0.003f, 0.009f), new Vector3(0.014f, -0.003f, 0.012f), true, false);
            var thumb = new GamepadThumb(solver);
            var start = solver.Evaluate(new Vector4(55, -5, 24, 15)).Pad;
            var target = solver.Evaluate(new Vector4(65, -54, 10, 6)).Pad;
            var dt = 1f / fps;
            var previous = thumb.Update(start, dt);
            for (var i = 0; i < fps / 2; i++)
            {
                var pose = thumb.Update(target, dt);
                var limit = 720f * dt + 0.01f;
                Assert.That(Quaternion.Angle(previous.Root, pose.Root), Is.LessThan(limit));
                Assert.That(Quaternion.Angle(previous.Middle, pose.Middle), Is.LessThan(limit));
                Assert.That(Quaternion.Angle(previous.End, pose.End), Is.LessThan(limit));
                previous = pose;
            }
            Assert.That(Vector3.Distance(previous.Pad, target), Is.LessThan(0.001f));
            Assert.That(thumb.Update(target, dt).Pad, Is.EqualTo(previous.Pad));
            Assert.That(Vector3.Distance(thumb.Update(start, dt, reset: true).Pad, start), Is.LessThan(0.001f));
        }

        [Test]
        public void FullyExtendedFingerStaysFiniteAndDropsUnreachableContact()
        {
            var solver = new FingerIkSolver(Vector3.zero, Vector3.right * 0.03f, Vector3.right * 0.02f, false, false);
            var pose = solver.Solve(Vector3.right, Vector4.zero, out var weight);
            Assert.That(weight, Is.Zero);
            Assert.That(pose.Pad.magnitude, Is.InRange(0.05f, 0.07f));
        }
    }
}
