using NUnit.Framework;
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
        public void FullyExtendedFingerStaysFiniteAndDropsUnreachableContact()
        {
            var solver = new FingerIkSolver(Vector3.zero, Vector3.right * 0.03f, Vector3.right * 0.02f, false, false);
            var pose = solver.Solve(Vector3.right, Vector4.zero, out var weight);
            Assert.That(weight, Is.Zero);
            Assert.That(pose.Pad.magnitude, Is.InRange(0.05f, 0.07f));
        }
    }
}
