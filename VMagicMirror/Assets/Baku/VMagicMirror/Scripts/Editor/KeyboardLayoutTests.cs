using System.Collections.Generic;
using System.Windows.Forms;
using Baku.VMagicMirror.IK;
using Deform;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Baku.VMagicMirror.Tests
{
    public class KeyboardLayoutTests
    {
        [Test]
        public void EveryKeyHasVisibleTargetsOnBothHalves()
        {
            var keys = KeyboardLayout.KeysById;
            Assert.That(keys.Count, Is.EqualTo(KeyboardLayout.RowCount * KeyboardLayout.ColumnsPerSide * 2));
            var slots = new HashSet<(bool, int, int)>();
            foreach (var key in keys.Values)
            {
                var input = key.Id.ToString();
                Assert.That(slots.Add((key.IsLeft, key.Row, key.Column)), Is.True, input);
                Assert.That(key.Finger, Is.InRange(key.IsLeft ? 0 : 5, key.IsLeft ? 4 : 9), input);
                Assert.That(KeyboardKeyMapper.Resolve(input).Id, Is.EqualTo(key.Id), input);

                var left = KeyboardKeyMapper.Resolve(input, KeyboardUsage.LeftHandOnly);
                Assert.That(left.IsLeft, Is.True, input);
                Assert.That(left.Row, Is.EqualTo(key.Row), input);
                Assert.That(left.Column, Is.EqualTo(key.Column), input);

                var right = KeyboardKeyMapper.Resolve(input, KeyboardUsage.RightHandOnly);
                Assert.That(right.IsLeft, Is.False, input);
                Assert.That(right.Finger, Is.InRange(5, 9), input);
                Assert.That(right.LeftHandId, Is.EqualTo(left.Id), input);
                Assert.That(right.Row, Is.EqualTo(key.Row), input);
                Assert.That(right.Column, Is.EqualTo(key.Column), input);
            }
        }

        [TestCase(KeyboardAndMouseMotionModes.KeyboardAndTouchPad, false, KeyboardUsage.BothHands)]
        [TestCase(KeyboardAndMouseMotionModes.KeyboardAndTouchPad, true, KeyboardUsage.BothHands)]
        [TestCase(KeyboardAndMouseMotionModes.Presentation, true, KeyboardUsage.RightHandOnly)]
        [TestCase(KeyboardAndMouseMotionModes.Presentation, false, KeyboardUsage.LeftHandOnly)]
        [TestCase(KeyboardAndMouseMotionModes.PenTablet, true, KeyboardUsage.RightHandOnly)]
        [TestCase(KeyboardAndMouseMotionModes.PenTablet, false, KeyboardUsage.LeftHandOnly)]
        public void KeyboardFollowsTheFreeHand(KeyboardAndMouseMotionModes mode, bool left, KeyboardUsage expected)
            => Assert.That(mode.GetKeyboardUsage(left), Is.EqualTo(expected));

        [Test]
        public void OneHandedTypingUsesTheFingerOfTheDestinationKey()
        {
            var key = KeyboardKeyMapper.Resolve("NumPad5", KeyboardUsage.RightHandOnly);
            Assert.That(key.Id, Is.EqualTo(Keys.D8));
            Assert.That(key.Finger, Is.EqualTo(FingerConsts.RightMiddle));
            Assert.That(KeyboardKeyMapper.Resolve("unknown", KeyboardUsage.RightHandOnly).IsLeft, Is.False);
        }

        [Test]
        public void RandomTypingAndNumberPadHaveDirectTargets()
        {
            foreach (var input in RandomKeyboardKeys.RandomKeyNames)
            {
                Assert.That(KeyboardKeyMapper.Resolve(input).Id.ToString(), Is.EqualTo(input));
            }
            for (var i = 0; i < 10; i++)
            {
                var target = KeyboardKeyMapper.Resolve("NumPad" + i);
                Assert.That(target.Id, Is.EqualTo(Keys.D0 + i));
                Assert.That(KeyboardKeyMapper.Resolve("NumPad" + i, KeyboardUsage.LeftHandOnly).Id, Is.EqualTo(target.LeftHandId));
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
            => Assert.That(KeyboardKeyMapper.Resolve(input).Id, Is.EqualTo(expected));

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

        [TestCase(true)]
        [TestCase(false)]
        public void TypingWithEitherHandStopsBothHandsUntilReleaseAndDelay(bool left)
        {
            var idle = new TypingIdleMotion();
            idle.Update(2.5f, false, false, false);
            Assert.That(idle.HomeWeight(left), Is.Zero);
            idle.Update(0.5f, false, false, false);
            Assert.That(idle.HomeWeight(left), Is.EqualTo(0.5f));
            var interrupted = idle.OffsetInKeys(!left);
            idle.Update(0.1f, left, !left, false);
            idle.Update(6f, left, !left, false);
            Assert.That(idle.HomeWeight(left), Is.Zero);
            Assert.That(idle.OffsetInKeys(left), Is.EqualTo(Vector3.zero));
            Assert.That(idle.OffsetInKeys(!left), Is.EqualTo(interrupted));
            idle.Update(2.5f, false, false, false);
            Assert.That(idle.HomeWeight(!left), Is.EqualTo(0.5f));
            Assert.That(idle.OffsetInKeys(!left), Is.EqualTo(interrupted));
            idle.Update(1f, false, false, false);
            Assert.That(idle.HomeWeight(left), Is.EqualTo(1f));
            Assert.That(idle.HomeWeight(!left), Is.EqualTo(1f));
        }

        [Test]
        public void IdleSlowsAfterThreeSecondsAndResumesAtFullSpeedWithoutJumping()
        {
            var idle = new TypingIdleMotion();
            var normal = new TypingIdleMotion();
            idle.Update(2.5f + 3f, false, false, false);
            normal.Update(2.5f + 3f, false, false, false);

            // 右手の打鍵で比較用の左手を同じ位置から等速で再開させる。
            normal.Update(0.1f, false, true, false);
            normal.Update(2.5f, false, false, false);
            void AssertSamePosition() => Assert.That(
                Vector3.Distance(idle.OffsetInKeys(true), normal.OffsetInKeys(true)), Is.LessThan(0.000001f));

            // 3～4秒は平均0.7倍、以降は0.4倍。
            for (var i = 0; i < 8; i++) idle.Update(0.125f, false, false, false);
            normal.Update(0.7f, false, false, false);
            AssertSamePosition();
            idle.Update(2.5f, false, false, false);
            normal.Update(1f, false, false, false);
            AssertSamePosition();
            idle.Update(0.1f, false, true, false);
            idle.Update(2.5f + 1f, false, false, false);
            normal.Update(1f, false, false, false);
            AssertSamePosition();
        }

        [Test]
        public void LoweringHandsFadesNoiseWithoutReturningToLastKey()
        {
            var idle = new TypingIdleMotion();
            idle.Update(4f, false, false, false);
            var start = idle.OffsetInKeys(true);
            idle.Update(0.25f, false, false, true);
            Assert.That(idle.OffsetInKeys(true), Is.EqualTo(start * 0.5f));
            idle.Update(0.25f, false, false, true);
            Assert.That(idle.OffsetInKeys(true), Is.EqualTo(Vector3.zero));
            Assert.That(idle.OffsetInKeys(false), Is.EqualTo(Vector3.zero));
            Assert.That(idle.HomeWeight(true), Is.EqualTo(1f));
            idle.Update(5f, false, false, true);
            Assert.That(idle.OffsetInKeys(true), Is.EqualTo(Vector3.zero));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void IdleMotionVariesOutwardAndAwayFromCurvedKeys(bool left)
        {
            var keyboard = LoadKeyboard();
            var outer = keyboard.GetLocalPose(KeyboardLayout.KeysById[left ? Keys.LShiftKey : Keys.Enter]);
            var idle = new TypingIdleMotion();
            idle.Update(3.5f, false, false, false);
            // ホーム到着から自動手下げまでの約7秒間で、横方向にも十分な移動があること。
            var min = Mathf.Abs(idle.OffsetInKeys(left).x);
            var max = min;
            for (var i = 0; i < 70; i++)
            {
                idle.Update(0.1f, false, false, false);
                var offset = idle.OffsetInKeys(left);
                Assert.That(left ? -offset.x : offset.x, Is.InRange(0.12f, 2.06f));
                Assert.That(offset.y, Is.InRange(0.12f, 1.03f));
                Assert.That(Vector3.Dot(offset, outer.up), Is.Positive);
                min = Mathf.Min(min, Mathf.Abs(offset.x));
                max = Mathf.Max(max, Mathf.Abs(offset.x));
            }
            Assert.That(max - min, Is.InRange(1f, 2f));
        }

        [Test]
        public void IdleOffsetFollowsScaledKeySpacingAndKeyboardRotation()
        {
            var parent = new GameObject();
            try
            {
                parent.transform.localScale = Vector3.one * 1.5f;
                var keyboard = Object.Instantiate(LoadKeyboard(), parent.transform);
                var t = keyboard.transform;
                t.rotation = Quaternion.Euler(-40f, 15f, 5f);
                var f = keyboard.GetLocalPose(KeyboardLayout.KeysById[Keys.F]).position;
                var g = keyboard.GetLocalPose(KeyboardLayout.KeysById[Keys.G]).position;
                var idle = new TypingIdleMotion();
                idle.Update(3.5f, false, false, false);
                var offset = idle.OffsetInKeys(true);
                foreach (var scale in new[] { 0.25f, 0.5f, 1f })
                {
                    t.localScale = Vector3.one * scale;
                    var pitch = Vector3.Dot(t.TransformPoint(g) - t.TransformPoint(f), t.right);
                    var expected = (t.right * offset.x + t.up * offset.y) * pitch;
                    Assert.That(Vector3.Distance(keyboard.KeyUnitsToWorldOffset(offset), expected), Is.LessThan(1e-6f));
                }
            }
            finally
            {
                Object.DestroyImmediate(parent);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TextureProjectionUsesOneAvatarFacingRectangleAndRestoresKeyUvs(bool deform)
        {
            // 2:1の矩形を左右に分ける。キー間の隙間にも画像上の距離がある。
            var keyUv = new[] { Vector2.zero, Vector2.one };
            var left = new Mesh { vertices = new[] { new Vector3(-2, 1, 0), new Vector3(-1, 0, 2) }, uv = keyUv };
            var right = new Mesh { vertices = new[] { new Vector3(1, 0, 0), new Vector3(2, 1, 2) }, uv = keyUv };
            var leftFilter = new GameObject("Left").AddComponent<MeshFilter>();
            var rightFilter = new GameObject("Right").AddComponent<MeshFilter>();
            var material = new Material(Resources.Load<Material>("Materials/Key"));
            var square = new Texture2D(4, 4);
            var wide = new Texture2D(8, 2);
            try
            {
                left.RecalculateBounds();
                right.RecalculateBounds();
                leftFilter.sharedMesh = left;
                rightFilter.sharedMesh = right;
                if (deform)
                {
                    foreach (var filter in new[] { leftFilter, rightFilter })
                    {
                        var magnet = filter.gameObject.AddComponent<MagnetDeformer>();
                        var deformable = filter.gameObject.AddComponent<Deformable>();
                        deformable.AddDeformer(magnet);
                        Assert.That(filter.sharedMesh, Is.Not.SameAs(deformable.GetOriginalMesh()));
                    }
                }
                var projection = new KeyboardTextureProjection(left, leftFilter, right, rightFilter);
                projection.Apply(material, square);
                Assert.That(left.uv, Is.EqualTo(new[] { Vector2.zero, new Vector2(0.25f, 1) }));
                Assert.That(right.uv, Is.EqualTo(new[] { new Vector2(0.75f, 0), Vector2.one }));
                Assert.That(leftFilter.sharedMesh.uv, Is.EqualTo(left.uv));
                Assert.That(rightFilter.sharedMesh.uv, Is.EqualTo(right.uv));
                Assert.That(material.mainTextureScale, Is.EqualTo(new Vector2(1, 0.5f)));
                Assert.That(material.mainTextureOffset, Is.EqualTo(new Vector2(0, 0.25f)));

                projection.Apply(material, wide);
                Assert.That(material.mainTextureScale, Is.EqualTo(new Vector2(0.5f, 1)));
                Assert.That(material.mainTextureOffset, Is.EqualTo(new Vector2(0.25f, 0)));

                if (deform)
                {
                    var deformable = leftFilter.GetComponent<Deformable>();
                    leftFilter.GetComponent<MagnetDeformer>().Factor = 1f;
                    deformable.ForceImmediateUpdate();
                    Assert.That(leftFilter.sharedMesh.vertices, Is.Not.EqualTo(left.vertices));
                    Assert.That(leftFilter.sharedMesh.uv, Is.EqualTo(left.uv));
                    // 再有効化で描画用メッシュが作り直されても、次の切り替えが反映される。
                    deformable.enabled = false;
                    deformable.enabled = true;
                    Assert.That(leftFilter.sharedMesh.uv, Is.EqualTo(left.uv));
                }

                projection.Apply(material, null);
                Assert.That(left.uv, Is.EqualTo(keyUv));
                Assert.That(right.uv, Is.EqualTo(keyUv));
                Assert.That(leftFilter.sharedMesh.uv, Is.EqualTo(keyUv));
                Assert.That(rightFilter.sharedMesh.uv, Is.EqualTo(keyUv));
                Assert.That(material.mainTextureScale, Is.EqualTo(Vector2.one));
                Assert.That(material.mainTextureOffset, Is.EqualTo(Vector2.zero));
            }
            finally
            {
                Object.DestroyImmediate(leftFilter.gameObject);
                Object.DestroyImmediate(rightFilter.gameObject);
                Object.DestroyImmediate(left);
                Object.DestroyImmediate(right);
                Object.DestroyImmediate(material);
                Object.DestroyImmediate(square);
                Object.DestroyImmediate(wide);
            }
        }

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
