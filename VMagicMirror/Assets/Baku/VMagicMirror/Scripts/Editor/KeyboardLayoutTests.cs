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

        [TestCase(false)]
        [TestCase(true)]
        public void PrefabLayoutCentersHomeKeysAndSeparatesKeyCaps(bool split)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Baku/VMagicMirror/Prefabs/Devices/Keyboard.prefab");
            var keyboard = prefab.GetComponent<KeyboardProvider>();
            Pose GetPose(Keys id) => keyboard.GetLocalPose(KeyboardLayout.KeysById[id], split);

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
