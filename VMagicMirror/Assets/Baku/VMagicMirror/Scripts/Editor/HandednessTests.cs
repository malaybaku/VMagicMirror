using NUnit.Framework;
using UnityEngine;

namespace Baku.VMagicMirror.Tests
{
    public class HandednessTests
    {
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
