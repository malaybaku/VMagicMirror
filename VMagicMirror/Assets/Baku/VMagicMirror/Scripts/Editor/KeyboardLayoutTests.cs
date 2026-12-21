using System.Collections.Generic;
using System.Windows.Forms;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Baku.VMagicMirror.Tests
{
    public class KeyboardLayoutTests
    {
        [Test]
        public void EveryKeyHasAVisibleLeftHandTarget()
        {
            var keys = KeyboardLayout.KeysById;
            Assert.That(keys.Count, Is.EqualTo(KeyboardLayout.RowCount * KeyboardLayout.ColumnsPerSide * 2));
            var slots = new HashSet<(bool, int, int)>();
            foreach (var key in keys.Values)
            {
                var input = key.Id.ToString();
                Assert.That(slots.Add((key.IsLeft, key.Row, key.Column)), Is.True, input);
                Assert.That(key.Finger, Is.InRange(key.IsLeft ? 0 : 5, key.IsLeft ? 4 : 9), input);
                Assert.That(KeyboardKeyMapper.Resolve(input, false).Id, Is.EqualTo(key.Id), input);

                var left = KeyboardKeyMapper.Resolve(input, true);
                Assert.That(left.IsLeft, Is.True, input);
                Assert.That(left.Row, Is.EqualTo(key.Row), input);
                Assert.That(left.Column, Is.EqualTo(key.Column), input);
            }
        }

        [Test]
        public void RandomTypingAndNumberPadHaveDirectTargets()
        {
            foreach (var input in RandomKeyboardKeys.RandomKeyNames)
            {
                Assert.That(KeyboardKeyMapper.Resolve(input, false).Id.ToString(), Is.EqualTo(input));
            }
            for (var i = 0; i < 10; i++)
            {
                var target = KeyboardKeyMapper.Resolve("NumPad" + i, false);
                Assert.That(target.Id, Is.EqualTo(Keys.D0 + i));
                Assert.That(KeyboardKeyMapper.Resolve("NumPad" + i, true).Id, Is.EqualTo(target.LeftHandId));
            }
        }

        [TestCase("Return", Keys.Enter)]
        [TestCase("Oem1", Keys.OemSemicolon)]
        [TestCase("Oem102", Keys.OemBackslash)]
        [TestCase("Decimal", Keys.OemPeriod)]
        [TestCase("Add", Keys.Oemplus)]
        [TestCase("Subtract", Keys.OemMinus)]
        [TestCase("Multiply", Keys.D8)]
        [TestCase("Divide", Keys.OemQuestion)]
        [TestCase("Clear", Keys.D5)]
        [TestCase("Unknown", Keys.LControlKey)]
        public void MapsInputToKey(string input, Keys expected)
            => Assert.That(KeyboardKeyMapper.Resolve(input, false).Id, Is.EqualTo(expected));

        [Test]
        public void ExtraCenterGapPreservesOneContinuousBowl()
        {
            var geometry = new KeyboardGeometry { curveHeight = 0.024f, curveTilt = 12f };
            Pose GetPose(Keys id) => geometry.GetLocalPose(KeyboardLayout.KeysById[id]);
            var inner = GetPose(Keys.H);
            var outer = GetPose(Keys.Enter);
            geometry.extraCenterGap = 0.032f;
            var g = GetPose(Keys.G);
            var h = GetPose(Keys.H);
            Assert.That(h.position.x - g.position.x, Is.EqualTo(geometry.pitch.x + geometry.extraCenterGap).Within(1e-6f));
            Assert.That(h.position.x - inner.position.x, Is.EqualTo(geometry.extraCenterGap / 2).Within(1e-6f));
            Assert.That(h.position.y, Is.GreaterThan(inner.position.y));
            Assert.That(h.position.y, Is.EqualTo(g.position.y).Within(1e-6f));
            Assert.That(h.up.x, Is.Negative);
            Assert.That(g.up.x, Is.Positive);
            Assert.That(GetPose(Keys.Enter).position.y, Is.EqualTo(outer.position.y).Within(1e-6f));
        }

        private static KeyboardProvider LoadKeyboard()
            => AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Baku/VMagicMirror/Prefabs/Devices/Keyboard.prefab").GetComponent<KeyboardProvider>();

        [Test]
        public void InitialRotationRaisesTheBackAndFacesTheAvatar()
        {
            var rotation = LoadKeyboard().InitialRotation;
            Assert.That((rotation * Vector3.forward).y, Is.Positive);
            Assert.That((rotation * Vector3.up).z, Is.Negative);
        }

        [Test]
        public void PrefabLayoutCentersHomeKeysAndSeparatesKeyCaps()
        {
            var keyboard = LoadKeyboard();
            Pose GetPose(Keys id) => keyboard.GetLocalPose(KeyboardLayout.KeysById[id]);

            var f = GetPose(Keys.F).position;
            var j = GetPose(Keys.J).position;
            Assert.That(f.x, Is.EqualTo(-j.x).Within(0.00001f));
            Assert.That(f.y, Is.EqualTo(j.y).Within(0.00001f));
            Assert.That(f.z, Is.EqualTo(j.z).Within(0.00001f));
            Assert.That(GetPose(Keys.Enter).position.y, Is.GreaterThan(GetPose(Keys.L).position.y));

            var centers = new List<Vector3>();
            foreach (var key in KeyboardLayout.KeysById.Values)
            {
                var pose = GetPose(key.Id);
                Assert.That(key.IsLeft ? -pose.position.x : pose.position.x, Is.Positive, key.Id.ToString());
                Assert.That(pose.up.y, Is.GreaterThan(0.8f), key.Id.ToString());
                foreach (var other in centers)
                {
                    // KeyRoot の一辺はローカル座標で 0.025 m。
                    Assert.That(Vector3.Distance(other, pose.position), Is.GreaterThan(0.025f), key.Id.ToString());
                }
                centers.Add(pose.position);
            }
        }
    }
}
