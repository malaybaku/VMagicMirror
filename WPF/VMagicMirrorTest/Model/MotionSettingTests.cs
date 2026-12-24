using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Baku.VMagicMirror;
using Baku.VMagicMirror.IpcMessage;
using Baku.VMagicMirrorConfig.ViewModel;
using System.Xml.Serialization;
using NUnit.Framework;

namespace Baku.VMagicMirrorConfig.Test
{
    public class MotionSettingTests
    {
        private sealed class TestIpc : IMessageSender, IMessageReceiver
        {
            public List<Message> Messages { get; } = new();
            public void SendMessage(Message message) => Messages.Add(message);
            public Task<string> QueryMessageAsync(Message message) => throw new NotSupportedException();
            public void Start() { }
            public void Stop() { }
            public event Action<CommandReceivedData> ReceivedCommand { add { } remove { } }
            public event EventHandler<QueryReceivedEventArgs> ReceivedQuery { add { } remove { } }
        }

        [Test]
        public void ToggleLeftHandedCommandSetsHandednessBeforeMirroringOnce()
        {
            var ipc = new TestIpc();
            var motion = new MotionSettingModel(ipc, ipc);
            var layout = new LayoutSettingModel(ipc, ipc);
            var toggle = MotionSettingViewModel.CreateToggleLeftHandedCommand(motion, layout);

            toggle.Execute(null);
            Assert.That(motion.Save().IsLeftHanded, Is.True);
            toggle.Execute(null);
            Assert.That(motion.Save().IsLeftHanded, Is.False);
            Assert.That(ipc.Messages.ConvertAll(m => m.Command), Is.EqualTo(new[]
            {
                VmmCommands.SetLeftHanded, VmmCommands.MirrorDeviceLayout,
                VmmCommands.SetLeftHanded, VmmCommands.MirrorDeviceLayout,
            }));
            Assert.That(MessageDeserializer.ToBool(ipc.Messages[0].Data), Is.True);
            Assert.That(MessageDeserializer.ToBool(ipc.Messages[2].Data), Is.False);
        }

        [Test]
        public void ProgrammaticHandednessChangesDoNotMirrorLayout()
        {
            var ipc = new TestIpc();
            var motion = new MotionSettingModel(ipc, ipc);
            motion.IsLeftHanded.Value = true;
            motion.IsLeftHanded.Value = true;
            motion.IsLeftHanded.Value = false;
            Assert.That(ipc.Messages.ConvertAll(m => m.Command),
                Is.EqualTo(new[] { VmmCommands.SetLeftHanded, VmmCommands.SetLeftHanded }));
        }

        [Test]
        public void ManualMirroringKeepsHandedness()
        {
            var ipc = new TestIpc();
            var motion = new MotionSettingModel(ipc, ipc);
            var layout = new LayoutSettingModel(ipc, ipc);
            motion.IsLeftHanded.Value = true;
            ipc.Messages.Clear();

            layout.MirrorDeviceLayout();
            Assert.That(motion.Save().IsLeftHanded, Is.True);
            Assert.That(ipc.Messages.ConvertAll(m => m.Command),
                Is.EqualTo(new[] { VmmCommands.MirrorDeviceLayout }));
        }

        [Test]
        public void ArmResetPreservesHandednessAndLayoutUntilFullReset()
        {
            var ipc = new TestIpc();
            var motion = new MotionSettingModel(ipc, ipc);
            motion.IsLeftHanded.Value = true;
            ipc.Messages.Clear();

            motion.ResetArmSetting();
            var saved = motion.Save();
            Assert.That(saved.IsLeftHanded, Is.True);
            Assert.That(ipc.Messages, Is.Empty);
            saved.ResetArmSetting();
            Assert.That(saved.IsLeftHanded, Is.True);

            motion.ResetToDefault();
            saved.ResetToDefault();
            Assert.That(motion.IsLeftHanded.Value, Is.False);
            Assert.That(saved.IsLeftHanded, Is.False);
            Assert.That(ipc.Messages.ConvertAll(m => m.Command),
                Is.EqualTo(new[] { VmmCommands.SetLeftHanded }));
        }

        [Test]
        public void DirectLayoutChangeStillSendsOnlyTheLayout()
        {
            var ipc = new TestIpc();
            var layout = new LayoutSettingModel(ipc, ipc);
            layout.DeviceLayout.Value = "{}";
            Assert.That(ipc.Messages.ConvertAll(m => m.Command), Is.EqualTo(new[] { VmmCommands.SetDeviceLayout }));
            Assert.That(MessageDeserializer.ToString(ipc.Messages[0].Data), Is.EqualTo("{}"));
        }

        [TestCase("")]
        [TestCase("{\"keyboard\":{\"pos\":{\"x\":-0.23}}}")]
        public void LoadingSettingsAppliesSavedLayoutWithoutMirroring(string saved)
        {
            var ipc = new TestIpc();
            var motion = new MotionSettingModel(ipc, ipc);
            var layout = new LayoutSettingModel(ipc, ipc);
            motion.Load(new MotionSetting { IsLeftHanded = true });
            // テクスチャが未定義の旧形式だと、開発環境の固定パスにある画像も移行される。
            var settings = layout.Save();
            settings.DeviceLayout = saved;
            layout.Load(settings);
            Assert.That(ipc.Messages.ConvertAll(m => m.Command),
                Is.EqualTo(new[] { VmmCommands.SetLeftHanded, VmmCommands.SetDeviceLayout }));
            Assert.That(MessageDeserializer.ToString(ipc.Messages[1].Data), Is.EqualTo(saved));
            Assert.That(layout.Save().DeviceLayout, Is.EqualTo(saved));
        }

        [Test]
        public void LegacyHandAdjustmentsAreIgnoredAndNotSavedAgain()
        {
            const string xml = """
                <SaveData>
                  <MotionSetting>
                    <PresentationArmRadiusMin>27</PresentationArmRadiusMin>
                    <LengthFromWristToTip>18</LengthFromWristToTip>
                    <HandYOffsetBasic>7</HandYOffsetBasic>
                    <HandYOffsetAfterKeyDown>15</HandYOffsetAfterKeyDown>
                    <WaitMotionScale>80</WaitMotionScale>
                  </MotionSetting>
                </SaveData>
                """;
            var serializer = new XmlSerializer(typeof(SaveData));
            using var input = new StringReader(xml);
            var data = (SaveData)serializer.Deserialize(input);
            Assert.That(data.MotionSetting.IsLeftHanded, Is.False);
            Assert.That(data.MotionSetting.PresentationArmRadiusMin, Is.EqualTo(27));
            Assert.That(data.MotionSetting.WaitMotionScale, Is.EqualTo(80));

            using var output = new StringWriter();
            serializer.Serialize(output, data);
            var saved = output.ToString();
            Assert.That(saved, Does.Not.Contain("LengthFromWristToTip"));
            Assert.That(saved, Does.Not.Contain("HandYOffsetBasic"));
            Assert.That(saved, Does.Not.Contain("HandYOffsetAfterKeyDown"));
        }
    }
}
