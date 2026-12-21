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
        public void ThumbStrikeLeavesRoomForSideOfThumb()
        {
            var thumb = new FingerIkSolver(new Vector3(0.01f, -0.014f, 0.009f),
                new Vector3(0.022f, -0.004f, 0.024f), new Vector3(0.014f, -0.003f, 0.013f), true, false);
            var target = thumb.Evaluate(thumb.Strike).Pad;
            var pose = thumb.SolveKey(target, Vector3.up, out var weight);
            Assert.That(weight, Is.EqualTo(1));
            Assert.That(pose.Pad.y - target.y, Is.GreaterThan(0.003f));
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
        public void GamepadSizeUsesHandMeasurementsAndPreservesManualMultiplier()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Baku/VMagicMirror/Prefabs/Devices/GamePad.prefab");
            var pad = Object.Instantiate(prefab).GetComponent<GamepadProvider>();
            try
            {
                pad.ModelScaleTarget.localScale = Vector3.one * 1.3f;
                pad.SetLayoutByParameter(new DeviceLayoutAutoAdjustParameters());
                var scale = pad.transform.localScale.x;
                var position = pad.transform.localPosition;
                var size = DeviceLayoutAutoAdjustParameters.HandSizeFactor(0.096f, 0.0344f);
                Assert.That(size.Value, Is.EqualTo(0.8f).Within(1e-5f));
                Assert.That(DeviceLayoutAutoAdjustParameters.HandSizeFactor(0.096f, 0), Is.EqualTo(size.Value).Within(1e-5f));
                Assert.That(DeviceLayoutAutoAdjustParameters.HandSizeFactor(0.096f, 0.043f), Is.GreaterThan(size.Value));
                Assert.That(DeviceLayoutAutoAdjustParameters.HandSizeFactor(0, 0), Is.Null);
                pad.SetLayoutByParameter(new DeviceLayoutAutoAdjustParameters
                {
                    ArmLengthFactor = 1.2f, GamepadSizeFactor = size.Value,
                });
                Assert.That(pad.transform.localScale.x, Is.EqualTo(scale * 0.8f).Within(1e-5f));
                Assert.That(pad.transform.localPosition.z, Is.EqualTo(position.z * 1.2f).Within(1e-5f));
                Assert.That(pad.ModelScaleTarget.localScale.x, Is.EqualTo(1.3f));
            }
            finally
            {
                Object.DestroyImmediate(pad.gameObject);
            }
        }

        [Test]
        public void GamepadTargetsFollowModelScaleAndStickInput()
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
                var wrist = pad.GetRightHand();
                var distance = Vector3.Distance(pad.ContactPosition(left.stick), pad.ContactPosition(right.stick));
                Assert.That(distance, Is.GreaterThan(0.03f));
                pad.ModelScaleTarget.localScale *= 1.5f;
                Assert.That(Vector3.Distance(pad.ContactPosition(left.stick), pad.ContactPosition(right.stick)),
                    Is.EqualTo(1.5f * distance).Within(1e-5f));
                Assert.That(pad.GetRightHand(), Is.EqualTo(wrist));
            }
            finally
            {
                Object.DestroyImmediate(pad.gameObject);
            }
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
