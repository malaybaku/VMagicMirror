using Baku.VMagicMirror;
using Baku.VMagicMirror.IpcMessage;
using Newtonsoft.Json;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Baku.VMagicMirrorConfig.Test
{
    public class AccessoryImportTests
    {
        private sealed class TestIpc : IMessageSender, IMessageReceiver
        {
            public List<Message> Messages { get; } = [];
            public void SendMessage(Message message) => Messages.Add(message);
            public Task<string> QueryMessageAsync(Message message) => throw new NotSupportedException();
            public void Start() { }
            public void Stop() { }
            public event Action<CommandReceivedData> ReceivedCommand { add { } remove { } }
            public event EventHandler<QueryReceivedEventArgs> ReceivedQuery { add { } remove { } }
        }

        private DirectoryInfo _dir;
        private TestIpc _ipc;
        private AccessorySettingModel _model;
        private string Destination => Path.Combine(_dir.FullName, "Accessory");

        [SetUp]
        public void SetUp()
        {
            _dir = Directory.CreateTempSubdirectory();
            _ipc = new TestIpc();
            _model = new AccessorySettingModel(_ipc, _ipc, Destination);
        }

        [TearDown]
        public void TearDown() => _dir.Delete(true);

        private string Source(string name)
        {
            var path = Path.Combine(_dir.FullName, name);
            File.WriteAllText(path, name);
            return path;
        }

        [Test]
        public async Task CopiesEachFileAndReloadsOnceWithoutResettingExistingItems()
        {
            Directory.CreateDirectory(Destination);
            File.WriteAllText(Path.Combine(Destination, "hat.glb"), "original");
            _model.RefreshFiles();
            var hat = _model.Items.Items.Single();
            hat.IsVisible = false;
            hat.Name = "帽子";
            _ipc.Messages.Clear();
            var refreshed = 0;
            _model.ItemRefreshed += () => refreshed++;

            var png = Source("星 01.PNG");
            var (duplicates, failed) = await _model.ImportFilesAsync(
                [Source("hat.glb"), png, Source("星 02.png"), Source("Model.GlB"),
                 Source("scene.gltf"), Path.Combine(_dir.FullName, "missing.png")]);

            Assert.That(duplicates, Is.EqualTo(new[] { "hat.glb" }));
            Assert.That(failed, Is.EquivalentTo(new[] { "scene.gltf", "missing.png" }));
            Assert.That(File.ReadAllText(Path.Combine(Destination, "hat.glb")), Is.EqualTo("original"));
            Assert.That(File.ReadAllText(Path.Combine(Destination, "星 01.png")), Is.EqualTo(File.ReadAllText(png)));
            Assert.That(File.Exists(Path.Combine(Destination, "scene.gltf")), Is.False);
            Assert.That(_model.Files.Select(f => f.FileId),
                Is.EquivalentTo(new[] { "hat.glb", "星 01.png", "星 02.png", "Model.glb" }));
            Assert.That(_model.Items.Items.Single(i => i.FileId == "hat.glb").Name, Is.EqualTo("帽子"));
            Assert.That(_model.Items.Items.Single(i => i.FileId == "hat.glb").IsVisible, Is.False);
            Assert.That(refreshed, Is.EqualTo(1));
            Assert.That(_ipc.Messages.Select(m => m.Command), Is.EqualTo(new[]
            {
                VmmCommands.ReloadAccessoryFiles, VmmCommands.SetAccessoryLayout, VmmCommands.RequestResetAccessoryLayout,
            }));
            var reset = JsonConvert.DeserializeObject<AccessoryResetTargetItems>(
                MessageDeserializer.ToString(_ipc.Messages.Last().Data));
            Assert.That(reset.FileIds, Is.EquivalentTo(new[] { "星 01.png", "星 02.png", "Model.glb" }));
        }

        [Test]
        public async Task OnlyDuplicatesAndFailuresLeaveTheListAlone()
        {
            await _model.ImportFilesAsync([Source("hat.glb")]);
            _ipc.Messages.Clear();
            var (duplicates, failed) = await _model.ImportFilesAsync(
                [Path.Combine(Destination, "hat.glb"), Source("hat.GLB"), Source("invalid.txt")]);

            Assert.That(duplicates, Is.EqualTo(new[] { "hat.glb", "hat.GLB" }));
            Assert.That(failed, Is.EqualTo(new[] { "invalid.txt" }));
            Assert.That(_ipc.Messages, Is.Empty);
        }
    }
}
