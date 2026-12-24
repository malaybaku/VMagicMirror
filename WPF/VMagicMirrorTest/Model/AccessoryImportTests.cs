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
        private ViewModel.AccessorySettingViewModel _panel;
        private string Destination => Path.Combine(_dir.FullName, "Accessory");

        [SetUp]
        public void SetUp()
        {
            _dir = Directory.CreateTempSubdirectory();
            _ipc = new TestIpc();
            _model = new AccessorySettingModel(_ipc, _ipc, Destination);
            _panel = new ViewModel.AccessorySettingViewModel(_model, new LayoutSettingModel(_ipc, _ipc, _dir.FullName));
        }

        [TearDown]
        public void TearDown() => _dir.Delete(true);

        private string Source(string name)
        {
            var path = Path.Combine(_dir.FullName, name);
            File.WriteAllText(path, name);
            return path;
        }

        private static Task<bool> UnexpectedConfirmation(string path) =>
            throw new AssertionException("Unexpected confirmation for " + path);

        [TestCase("星 01.PNG", "星 01.png")]
        [TestCase("Model.GlB", "Model.glb")]
        public async Task ImportsOneFileAndResetsOnlyTheNewItem(string name, string id)
        {
            var source = Source(name);
            await _panel.ImportFileAsync(source, UnexpectedConfirmation);

            Assert.That(File.ReadAllText(Path.Combine(Destination, id)), Is.EqualTo(File.ReadAllText(source)));
            Assert.That(_panel.Items.Single().FileName, Is.EqualTo(id));
            Assert.That(_ipc.Messages.Select(m => m.Command), Is.EqualTo(new[]
            {
                VmmCommands.ReloadAccessoryFiles, VmmCommands.SetAccessoryLayout, VmmCommands.RequestResetAccessoryLayout,
            }));
            var reset = JsonConvert.DeserializeObject<AccessoryResetTargetItems>(
                MessageDeserializer.ToString(_ipc.Messages.Last().Data));
            Assert.That(reset.FileIds, Is.EqualTo(new[] { id }));
        }

        [Test]
        public async Task OverwriteRequiresConfirmationAndPreservesLayoutAndExpansion()
        {
            await _panel.ImportFileAsync(Source("Hat.glb"), UnexpectedConfirmation);
            var destination = Path.Combine(Destination, "Hat.glb");
            var item = _panel.Items.Single();
            item.IsExpanded = true;
            item.Name.Value = "帽子";
            item.IsVisible.Value = false;
            item.PosX.Value = 0.25f;
            _ipc.Messages.Clear();

            var source = Source("hat.GLB");
            File.WriteAllText(source, "updated");
            await _panel.ImportFileAsync(source, path =>
            {
                Assert.That(path, Is.EqualTo(destination));
                return Task.FromResult(false);
            });
            Assert.That(File.ReadAllText(destination), Is.EqualTo("Hat.glb"));
            Assert.That(_ipc.Messages, Is.Empty);

            await _panel.ImportFileAsync(source, _ => Task.FromResult(true));
            Assert.That(File.ReadAllText(destination), Is.EqualTo("updated"));
            Assert.That(Directory.GetFiles(Destination), Is.EqualTo(new[] { destination }));
            var updated = _panel.Items.Single();
            Assert.That(updated.Name.Value, Is.EqualTo("帽子"));
            Assert.That(updated.IsVisible.Value, Is.False);
            Assert.That(updated.PosX.Value, Is.EqualTo(0.25f));
            Assert.That(updated.IsExpanded, Is.True);
            Assert.That(_ipc.Messages.Select(m => m.Command), Is.EqualTo(new[]
            {
                VmmCommands.ReloadAccessoryFiles, VmmCommands.SetAccessoryLayout,
            }));
        }

        [Test]
        public async Task SelectingTheInstalledFileOnlyReloads()
        {
            await _panel.ImportFileAsync(Source("hat.png"), UnexpectedConfirmation);
            _ipc.Messages.Clear();
            await _panel.ImportFileAsync(Path.Combine(Destination, "hat.png"), UnexpectedConfirmation);
            Assert.That(_ipc.Messages.Select(m => m.Command), Is.EqualTo(new[]
            {
                VmmCommands.ReloadAccessoryFiles, VmmCommands.SetAccessoryLayout,
            }));
        }

        [Test]
        public async Task FailedReplacementKeepsOriginalAndRemovesTemporaryFile()
        {
            var source = Source("hat.png");
            await _model.CopyAccessoryAsync(source, UnexpectedConfirmation);
            File.WriteAllText(source, "edited");
            var path = Path.Combine(Destination, "hat.png");
            using (File.OpenRead(path))
            {
                Assert.That(async () => await _model.CopyAccessoryAsync(source, _ => Task.FromResult(true)),
                    Throws.InstanceOf<IOException>().Or.InstanceOf<UnauthorizedAccessException>());
            }
            Assert.That(File.ReadAllText(path), Is.EqualTo("hat.png"));
            Assert.That(Directory.GetFiles(Destination), Is.EqualTo(new[] { path }));
        }

        [Test]
        public void RejectsUnsupportedExtension()
        {
            Assert.That(async () => await _model.CopyAccessoryAsync(Source("model.gltf"), UnexpectedConfirmation),
                Throws.TypeOf<InvalidDataException>());
            Assert.That(Directory.Exists(Destination), Is.False);
        }
    }
}
