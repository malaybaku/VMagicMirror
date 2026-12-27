using Baku.VMagicMirror.IK;
using Baku.VMagicMirror.IK.Utils;
using Baku.VMagicMirror.InterProcess;
using Baku.VMagicMirror.IpcMessage;
using NUnit.Framework;
using R3;
using UnityEditor;
using UnityEngine;

namespace Baku.VMagicMirror.Tests
{
    public class HandednessTests
    {
        [Test]
        public void MouseRequestsOnlyTheDominantHandAfterLiveSettingsChanges()
        {
            var root = new GameObject();
            var ipc = new IpcMessageDispatcher();
            using var motion = new BodyMotionModeController(ipc);
            motion.Initialize();
            try
            {
                var left = new ReactiveProperty<HandTargetType>(HandTargetType.AlwaysDown);
                var right = new ReactiveProperty<HandTargetType>(HandTargetType.AlwaysDown);
                var config = new HandIkRuntimeConfigs(motion, new(false), left, right,
                    new(KeyboardAndMouseMotionModes.KeyboardAndTouchPad), new(GamepadMotionModes.Gamepad),
                    new(WordToMotionDeviceAssign.None), (_, _) => true, () => false);
                var events = new HandIkInputEvents();
                var finger = root.AddComponent<FingerController>();
                var reactions = new HandIkReactionSources(root.AddComponent<ParticleStore>(), finger, null, null);
                var generator = new MouseMoveHandIKGenerator(
                    new HandIkGeneratorDependency(finger, reactions, config, events, null), null);
                var requests = new System.Collections.Generic.List<ReactedHand>();
                generator.LeftHandState.RequestToUse += state =>
                {
                    requests.Add(state.Hand);
                    left.Value = state.TargetType;
                };
                generator.RightHandState.RequestToUse += state =>
                {
                    requests.Add(state.Hand);
                    right.Value = state.TargetType;
                };

                events.RaiseMoveMouse(Vector3.zero);
                ChangeHand(true);
                events.RaiseOnMouseButton(MouseButtonEventNames.RUp);
                Assert.That(left.Value, Is.EqualTo(HandTargetType.AlwaysDown));
                events.RaiseOnMouseButton(MouseButtonEventNames.LDown);
                events.RaiseOnMouseButton(MouseButtonEventNames.LUp);
                ChangeHand(false);
                events.RaiseMoveMouse(Vector3.zero);
                Assert.That(requests, Is.EqualTo(new[]
                {
                    ReactedHand.Right, ReactedHand.Left, ReactedHand.Right,
                }));

                void ChangeHand(bool value)
                {
                    ipc.ReceiveCommand(new ReceivedCommand(MessageSerializer.Bool((ushort)VmmCommands.SetLeftHanded, value)));
                    ipc.Tick();
                }
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [TestCase(false, false)]
        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void PenGripTiltsAndPressesSymmetrically(bool press, bool tilt)
        {
            var right = PenTabletHandIKGenerator.WristRotation(false, press, tilt);
            var left = PenTabletHandIKGenerator.WristRotation(true, press, tilt);
            Assert.That(Quaternion.Angle(MathUtil.MirrorX(right), left), Is.LessThan(0.1f));
            Assert.That(Vector3.Dot(left * Quaternion.AngleAxis(200, Vector3.right) * Vector3.up, Vector3.down),
                Is.GreaterThan(0.5f));
        }

        [TestCase(0.7f, 0.4f)]
        [TestCase(-0.8f, -0.1f)]
        [TestCase(0f, 0f)]
        public void PresentationRespectsBodyAndShoulderOnEitherSide(float x, float z)
        {
            var target = new Vector3(x, 1.3f, z);
            var shoulder = new Vector3(0.12f, 1.2f, 0f);
            var right = PresentationHandIKGenerator.GetTarget(target, shoulder, 0.5f, false, 0.2f);
            var left = PresentationHandIKGenerator.GetTarget(MathUtil.MirrorX(target),
                MathUtil.MirrorX(shoulder), 0.5f, true, 0.2f);
            Assert.That(left.x, Is.LessThan(0f));
            Assert.That(left.z, Is.GreaterThanOrEqualTo(0f));
            Assert.That(new Vector2(left.x, left.z).magnitude, Is.GreaterThanOrEqualTo(0.19999f));
            Assert.That(left, Is.EqualTo(MathUtil.MirrorX(right)));
        }

        [Test]
        public void KeyboardShowsEitherHalfWithoutDeactivatingItsRoot()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Baku/VMagicMirror/Prefabs/Devices/Keyboard.prefab");
            var keyboard = Object.Instantiate(prefab);
            try
            {
                var view = keyboard.GetComponent<KeyboardVisibilityView>();
                view.Setup(null);
                var left = keyboard.GetComponent<MeshRenderer>();
                var right = keyboard.transform.Find("Keyboard_RightSide").GetComponent<MeshRenderer>();
                view.SetUsage(KeyboardUsage.BothHands);
                Assert.That(left.enabled || right.enabled, Is.False);
                view.SetVisibility(true, immediate: true);
                view.SetUsage(KeyboardUsage.RightHandOnly);
                Assert.That(left.enabled, Is.False);
                Assert.That(right.enabled && right.gameObject.activeInHierarchy, Is.True);
                view.SetUsage(KeyboardUsage.LeftHandOnly);
                Assert.That(left.enabled && left.gameObject.activeInHierarchy, Is.True);
                Assert.That(right.enabled, Is.False);
                view.SetUsage(KeyboardUsage.BothHands);
                Assert.That(left.enabled && right.enabled, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(keyboard);
            }
        }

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
