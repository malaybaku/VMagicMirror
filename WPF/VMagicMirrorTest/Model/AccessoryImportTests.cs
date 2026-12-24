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

        [TestCase("hat.glb")]
        [TestCase("星.png")]
        public async Task DeleteConfirmsInstalledPathAndKeepsOtherItemsExpanded(string name)
        {
            var source = Source(name);
            await _panel.ImportFileAsync(source, UnexpectedConfirmation);
            await _panel.ImportFileAsync(Source("other.png"), UnexpectedConfirmation);
            var target = _panel.Items.Single(i => i.FileName == name);
            target.Name.Value = "other.png";
            _panel.Items.Single(i => i != target).IsExpanded = true;
            _ipc.Messages.Clear();
            var path = Path.Combine(Destination, name);
            await _panel.DeleteFileAsync(target.File, p =>
            {
                Assert.That(p, Is.EqualTo(path));
                return Task.FromResult(false);
            });
            Assert.That(File.Exists(path), Is.True);
            Assert.That(_ipc.Messages, Is.Empty);
            Assert.That(_panel.CanManageFiles.Value, Is.True);

            await _panel.DeleteFileAsync(target.File, _ => Task.FromResult(true));
            Assert.That(File.Exists(path), Is.False);
            Assert.That(File.Exists(source), Is.True);
            Assert.That(_panel.Items.Single().FileName, Is.EqualTo("other.png"));
            Assert.That(_panel.Items.Single().IsExpanded, Is.True);
            Assert.That(_ipc.Messages.Select(m => m.Command), Is.EqualTo(new[]
            {
                VmmCommands.ReloadAccessoryFiles, VmmCommands.SetAccessoryLayout,
            }));
        }

        [TestCase(AccessoryType.Gltf)]
        [TestCase(AccessoryType.NumberedPng)]
        public async Task DeleteFolderRemovesEntireAccessoryOnlyAfterConfirmation(AccessoryType type)
        {
            var folder = Directory.CreateDirectory(Path.Combine(Destination, "set")).FullName;
            if (type == AccessoryType.Gltf)
            {
                File.WriteAllText(Path.Combine(folder, "scene.gltf"), "{}");
                File.WriteAllText(Path.Combine(folder, "scene.bin"), "data");
                var textures = Directory.CreateDirectory(Path.Combine(folder, "textures"));
                File.WriteAllText(Path.Combine(textures.FullName, "hat.png"), "texture");
            }
            else
            {
                File.WriteAllText(Path.Combine(folder, "000.png"), "first");
                File.WriteAllText(Path.Combine(folder, "001.png"), "second");
            }
            _model.RefreshFiles();
            var file = _panel.Items.Single().File;
            Assert.That(file.Type, Is.EqualTo(type));
            Assert.That(file.IsFolder, Is.True);
            await _panel.DeleteFileAsync(file, _ => Task.FromResult(false));
            Assert.That(Directory.Exists(folder), Is.True);
            await _panel.DeleteFileAsync(file, path =>
            {
                Assert.That(path, Is.EqualTo(folder));
                return Task.FromResult(true);
            });
            Assert.That(Directory.GetFileSystemEntries(Destination), Is.Empty);
            Assert.That(_model.Items.Items, Is.Empty);
            Assert.That(_panel.Items, Is.Empty);
        }

        [Test]
        public void RejectsStaleOrUnlistedTargets()
        {
            var outside = Source("outside.png");
            var folder = Directory.CreateDirectory(Path.Combine(Destination, "set")).FullName;
            File.WriteAllText(Path.Combine(folder, "000.png"), "frame");
            _model.RefreshFiles();
            var stale = _model.Files.Single();
            _model.RefreshFiles();
            Assert.That(async () => await _model.DeleteAccessoryAsync(stale), Throws.TypeOf<IOException>());
            Assert.That(async () => await _model.DeleteAccessoryAsync(new AccessoryFile(outside, AccessoryType.Png)),
                Throws.TypeOf<IOException>());
            File.WriteAllText(Path.Combine(folder, "other.txt"), "unrelated");
            Assert.That(async () => await _model.DeleteAccessoryAsync(_model.Files.Single()), Throws.TypeOf<IOException>());
            Assert.That(Directory.GetFiles(folder), Has.Length.EqualTo(2));
            Assert.That(File.Exists(outside), Is.True);
        }
    }
}
