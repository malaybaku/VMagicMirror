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
