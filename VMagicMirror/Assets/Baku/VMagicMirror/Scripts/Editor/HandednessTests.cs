using Baku.VMagicMirror.IK;
using Baku.VMagicMirror.IK.Utils;
using NUnit.Framework;
using UnityEngine;

namespace Baku.VMagicMirror.Tests
{
    public class HandednessTests
    {
        [Test]
        public void LeftClapMirrorsEveryBeatButKeepsTheActualStartingHands()
        {
            var start = new HandPoses(HandPose.FromPosition(Vector3.up), HandPose.FromPosition(Vector3.right));
            var right = new ClapMotionPoseInterpolator(new ClapMotionKeyPoseCalculator());
            var left = new ClapMotionPoseInterpolator(new ClapMotionKeyPoseCalculator());
            var state = Random.state;
            try
            {
                Random.InitState(1320);
                right.Refresh(start, false, 6, false);
                Random.InitState(1320);
                left.Refresh(start, false, 6, true);
            }
            finally
            {
                Random.state = state;
            }

            Assert.That(left.GetEntryPose(0).Left.Position, Is.EqualTo(start.Left.Position));
            Assert.That(left.GetEntryPose(0).Right.Position, Is.EqualTo(start.Right.Position));
            for (var i = 0; i < 6; i++)
            {
                foreach (var t in new[] { 0f, 0.15f, 0.3f, 0.7f, 1f })
                {
                    var a = right.GetClap(i, t);
                    var b = left.GetClap(i, t);
                    AssertMirror(a.Left, b.Right);
                    AssertMirror(a.Right, b.Left);
                }
            }

            static void AssertMirror(HandPose a, HandPose b)
            {
                Assert.That(Vector3.Distance(MathUtil.MirrorX(a.Position), b.Position), Is.LessThan(1e-5f));
                Assert.That(Quaternion.Angle(MathUtil.MirrorX(a.Rotation), b.Rotation), Is.LessThan(0.1f));
            }
        }

        [Test]
        public void MirroringPreservesScaleAndReturnsToTheOriginalLayout()
        {
            var root = new GameObject();
            try
            {
                var devices = new Transform[3];
                var rot = Quaternion.Euler(40f, 30f, -15f);
                var scale = new Vector3(0.15f, 0.2f, 1f);
                for (var i = 0; i < devices.Length; i++)
                {
                    var t = devices[i] = new GameObject().transform;
                    t.parent = root.transform;
                    t.SetPositionAndRotation(new Vector3(0.1f * i, 1f, 0.25f), rot);
                    t.localScale = scale;
                }

                for (var pass = 0; pass < 2; pass++)
                {
                    DeviceTransformController.MirrorDeviceLayout(devices[0], devices[1], devices[2]);
                    var sign = pass == 0 ? -1f : 1f;
                    var expected = Quaternion.Euler(40f, sign * 30f, sign * -15f);
                    for (var i = 0; i < devices.Length; i++)
                    {
                        Assert.That(devices[i].position, Is.EqualTo(new Vector3(sign * 0.1f * i, 1f, 0.25f)));
                        Assert.That(Quaternion.Angle(devices[i].rotation, expected), Is.LessThan(0.1f));
                        Assert.That(devices[i].localScale, Is.EqualTo(scale));
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
