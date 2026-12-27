using Baku.VMagicMirror.InterProcess;
using Baku.VMagicMirror.IpcMessage;
using Deform;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Baku.VMagicMirror.Tests
{
    public class DeviceVisibilityTests
    {
        [Test]
        public void OnlyTheLatestSettingsAreShownAfterStartup()
        {
            var ipc = new IpcMessageDispatcher();
            using var devices = new DeviceVisibilityRepository(ipc);
            devices.Initialize();
            Check(false, false, false, false);

            // 初期設定が複数フレームに分かれて届いても、途中の値で表示しない。
            Send(VmmCommands.HidVisibility, true);
            Send(VmmCommands.SetPenVisibility, true);
            Send(VmmCommands.GamepadVisibility, true);
            Send(VmmCommands.MidiControllerVisibility, true);
            Check(false, false, false, false);
            Send(VmmCommands.HidVisibility, false);
            Send(VmmCommands.SetPenVisibility, false);
            Check(false, false, false, false);

            ipc.ReceiveCommand(new ReceivedCommand(MessageSerializer.None((ushort)VmmCommands.StartupEnded)));
            ipc.Tick();
            Check(false, false, true, true);

            Send(VmmCommands.HidVisibility, true);
            Send(VmmCommands.SetPenVisibility, true);
            Send(VmmCommands.GamepadVisibility, false);
            Send(VmmCommands.MidiControllerVisibility, false);
            Check(true, true, false, false);

            void Send(VmmCommands command, bool value)
            {
                ipc.ReceiveCommand(new ReceivedCommand(MessageSerializer.Bool((ushort)command, value)));
                ipc.Tick();
            }

            void Check(bool hid, bool pen, bool gamepad, bool midi)
            {
                Assert.That(devices.HidVisible.CurrentValue, Is.EqualTo(hid));
                Assert.That(devices.PenVisible.CurrentValue, Is.EqualTo(pen));
                Assert.That(devices.GamepadVisible.CurrentValue, Is.EqualTo(gamepad));
                Assert.That(devices.MidiControllerVisible.CurrentValue, Is.EqualTo(midi));
            }
        }

        [Test]
        public void StartupWithoutOverridesKeepsDeviceDefaults()
        {
            var ipc = new IpcMessageDispatcher();
            using var devices = new DeviceVisibilityRepository(ipc);
            devices.Initialize();
            ipc.ReceiveCommand(new ReceivedCommand(MessageSerializer.None((ushort)VmmCommands.StartupEnded)));
            ipc.Tick();
            Assert.That(devices.HidVisible.CurrentValue, Is.True);
            Assert.That(devices.PenVisible.CurrentValue, Is.True);
            Assert.That(devices.GamepadVisible.CurrentValue, Is.False);
            Assert.That(devices.MidiControllerVisible.CurrentValue, Is.False);
        }

        [TestCase("Keyboard", 2)]
        [TestCase("TouchPad", 1)]
        [TestCase("PenTablet", 1)]
        public void DeviceMeshesStartCollapsedBeforeVisibilitySetup(string name, int meshCount)
        {
            // DeformはOnEnableで初回と次フレーム用の変形を計算する。
            // SetupでFactorを設定するだけでは初回表示時に展開済みメッシュが一瞬見える。
            var path = $"Assets/Baku/VMagicMirror/Prefabs/Devices/{name}.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var magnets = prefab.GetComponentsInChildren<MagnetDeformer>();
            Assert.That(magnets, Has.Length.EqualTo(meshCount));
            foreach (var magnet in magnets)
            {
                Assert.That(magnet.Factor, Is.EqualTo(1f), magnet.name);
            }
        }

        [Test]
        public void MidiKnobWaitsForTheControllersMagnetBeforeItsFirstUpdate()
        {
            const string path = "Assets/Baku/VMagicMirror/Prefabs/Devices/DeviceItems/MidiKnob.prefab";
            var knob = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.That(knob.GetComponentInChildren<Deformable>().enabled, Is.False);
        }

        [TestCase("TouchPad")]
        [TestCase("PenTablet")]
        [TestCase("GamePad")]
        [TestCase("ArcadeStick")]
        [TestCase("CarHandle")]
        public void SetupHidesMeshesBeforeTheFirstFrame(string name)
        {
            var path = $"Assets/Baku/VMagicMirror/Prefabs/Devices/{name}.prefab";
            var device = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            try
            {
                switch (name)
                {
                    case "GamePad": device.GetComponent<GamepadVisibilityView>().Setup(null); break;
                    case "ArcadeStick": device.GetComponent<ArcadeStickVisibilityView>().Setup(null); break;
                    case "CarHandle": device.GetComponent<CarHandleVisibilityView>().Setup(null); break;
                    default: device.GetComponent<DeviceVisibilityBase>().Setup(null); break;
                }
                var renderers = device.GetComponentsInChildren<Renderer>();
                Assert.That(renderers, Is.Not.Empty);
                foreach (var renderer in renderers)
                {
                    Assert.That(renderer.enabled, Is.False, renderer.name);
                }
            }
            finally
            {
                Object.DestroyImmediate(device);
            }
        }
    }
}
