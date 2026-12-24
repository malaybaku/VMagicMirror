using Baku.VMagicMirror;
using Baku.VMagicMirror.IpcMessage;
using Newtonsoft.Json;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;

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

        private static Task<bool> UnexpectedConfirmation(string source, string destinationToReplace) =>
            throw new AssertionException($"Unexpected confirmation for {source} -> {destinationToReplace}");

        private string CreateFolder(string name, params string[] files)
        {
            var folder = Directory.CreateDirectory(Path.Combine(_dir.FullName, name)).FullName;
            foreach (var file in files)
            {
                var path = Path.Combine(folder, file);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, file);
            }
            return folder;
        }

        [Test]
        public async Task CancelingNewGltfImportLeavesSourceAndDestinationUntouched()
        {
            var folder = CreateFolder("Downloads", "scene.gltf", "unrelated/private.txt");
            var confirmations = 0;
            await _panel.ImportFolderAsync(Path.Combine(folder, "scene.gltf"), AccessoryType.Gltf, (source, existing) =>
            {
                confirmations++;
                Assert.That(source, Is.EqualTo(folder));
                Assert.That(existing, Is.Null);
                Assert.That(Directory.Exists(Destination), Is.False);
                return Task.FromResult(false);
            });
            Assert.That(confirmations, Is.EqualTo(1));
            Assert.That(Directory.Exists(Destination), Is.False);
            Assert.That(File.ReadAllText(Path.Combine(folder, "unrelated/private.txt")), Is.EqualTo("unrelated/private.txt"));
            Assert.That(_ipc.Messages, Is.Empty);
            Assert.That(_panel.CanManageFiles.Value, Is.True);
        }

        [Test]
        public async Task ImportsGltfTreeAndReplacesItWithoutMerging()
        {
            var source = CreateFolder("Hat", "scene.GLTF", "scene.bin", "textures/hat.PNG");
            var installed = Path.Combine(Destination, "Hat");
            var selection = Path.Combine(source, "scene.GLTF");
            var confirmations = 0;
            Assert.That(await _model.CopyAccessoryFolderAsync(selection, AccessoryType.Gltf, (folder, existing) =>
            {
                confirmations++;
                Assert.That(folder, Is.EqualTo(source));
                Assert.That(existing, Is.Null);
                return Task.FromResult(true);
            }), Is.EqualTo(FolderImportResult.Imported));
            Assert.That(confirmations, Is.EqualTo(1));
            Assert.That(AccessoryFile.LoadFolder(installed).Type, Is.EqualTo(AccessoryType.Gltf));
            Assert.That(AccessoryFile.LoadFolder(installed).FilePath, Does.EndWith("scene.GLTF"));
            Assert.That(Directory.GetFiles(Path.Combine(installed, "textures")).Single(), Does.EndWith("hat.PNG"));
            Assert.That(File.ReadAllText(Path.Combine(installed, "textures/hat.PNG")), Is.EqualTo("textures/hat.PNG"));
            Assert.That(File.Exists(Path.Combine(source, "scene.bin")), Is.True);

            var replacement = Path.Combine(CreateFolder("edited/hat", "new.gltf", "new.bin"), "new.gltf");
            Assert.That(await _model.CopyAccessoryFolderAsync(replacement, AccessoryType.Gltf, (folder, path) =>
            {
                Assert.That(folder, Is.EqualTo(Path.GetDirectoryName(replacement)));
                Assert.That(path, Is.EqualTo(installed));
                return Task.FromResult(false);
            }), Is.EqualTo(FolderImportResult.Canceled));
            Assert.That(File.Exists(Path.Combine(installed, "scene.bin")), Is.True);
            confirmations = 0;
            Assert.That(await _model.CopyAccessoryFolderAsync(replacement, AccessoryType.Gltf, (_, existing) =>
            {
                confirmations++;
                Assert.That(existing, Is.EqualTo(installed));
                return Task.FromResult(true);
            }), Is.EqualTo(FolderImportResult.Imported));
            Assert.That(confirmations, Is.EqualTo(1));
            Assert.That(Directory.GetFileSystemEntries(installed).Select(Path.GetFileName),
                Is.EquivalentTo(new[] { "new.gltf", "new.bin" }));
            Assert.That(Directory.GetDirectories(Destination), Is.EqualTo(new[] { installed }));
            Assert.That(AccessoryFile.LoadFolder(installed).Type, Is.EqualTo(AccessoryType.Gltf));
        }

        [Test]
        public async Task ReplacingSequenceRemovesOldFramesAndKeepsLayoutAndExpansion()
        {
            var source = CreateFolder("瞬き", "000.png", "001.png", "002.png");
            var replacement = CreateFolder("edited/瞬き", "000.png", "001.png");
            await _panel.ImportFolderAsync(source, AccessoryType.NumberedPng, UnexpectedConfirmation);
            var item = _panel.Items.Single();
            item.IsExpanded = true;
            item.IsVisible.Value = false;
            item.FramePerSecond.Value = 24;
            item.Name.Value = "Blink";
            _ipc.Messages.Clear();

            await _panel.ImportFolderAsync(replacement, AccessoryType.NumberedPng, (_, _) => Task.FromResult(false));
            Assert.That(_ipc.Messages, Is.Empty);
            Assert.That(_panel.CanManageFiles.Value, Is.True);
            await _panel.ImportFolderAsync(replacement, AccessoryType.NumberedPng, (_, _) => Task.FromResult(true));

            Assert.That(File.Exists(Path.Combine(Destination, "瞬き", "002.png")), Is.False);
            var updated = _panel.Items.Single();
            Assert.That(updated.FileName, Is.EqualTo("瞬き>"));
            Assert.That(updated.Name.Value, Is.EqualTo("Blink"));
            Assert.That(updated.IsExpanded, Is.True);
            Assert.That(updated.IsVisible.Value, Is.False);
            Assert.That(updated.FramePerSecond.Value, Is.EqualTo(24));
            Assert.That(_ipc.Messages.Select(m => m.Command), Is.EqualTo(new[]
            {
                VmmCommands.ReloadAccessoryFiles, VmmCommands.SetAccessoryLayout,
            }));
        }

        [TestCase(AccessoryType.Gltf, "a.gltf,b.gltf")]
        [TestCase(AccessoryType.Gltf, "a.gltf,b.GLTF")]
        [TestCase(AccessoryType.NumberedPng, "")]
        [TestCase(AccessoryType.NumberedPng, "000.png,other.txt")]
        [TestCase(AccessoryType.NumberedPng, "a.gltf,000.png")]
        public async Task RejectsWrongFormatBeforeCopying(AccessoryType type, string files)
        {
            var source = CreateFolder("source", files.Split(',', StringSplitOptions.RemoveEmptyEntries));
            var selection = type == AccessoryType.Gltf ? Path.Combine(source, "a.gltf") : source;
            Assert.That(await _model.CopyAccessoryFolderAsync(selection, type, UnexpectedConfirmation),
                Is.EqualTo(FolderImportResult.InvalidSource));
            Assert.That(Directory.Exists(Destination), Is.False);
        }

        [TestCase("")]
        [TestCase("other.gltf")]
        [TestCase("000.png")]
        public async Task MissingGltfPromptsRetryInsteadOfReportingMultipleModels(string files)
        {
            var source = CreateFolder("source", files.Split(',', StringSplitOptions.RemoveEmptyEntries));
            var result = await _model.CopyAccessoryFolderAsync(Path.Combine(source, "a.gltf"),
                AccessoryType.Gltf, UnexpectedConfirmation);
            Assert.That(result, Is.EqualTo(FolderImportResult.Failed));
            Assert.That(Directory.Exists(Destination), Is.False);
        }

        [TestCase("other.gltf", true)]
        [TestCase("private.txt", false)]
        public async Task DoesNotOfferToReplaceAnotherKindOfFolder(string original, bool isAccessory)
        {
            var source = CreateFolder("blink", "000.png");
            var installed = CreateFolder("Accessory/blink", original);
            var result = await _model.CopyAccessoryFolderAsync(source, AccessoryType.NumberedPng, UnexpectedConfirmation);
            Assert.That(result, Is.EqualTo(isAccessory ? FolderImportResult.Conflict : FolderImportResult.InvalidLocation));
            Assert.That(File.ReadAllText(Path.Combine(installed, original)), Is.EqualTo(original));
        }

        [Test]
        public async Task RejectsOverlappingTreesAndAcceptsInstalledFolderWithoutCopying()
        {
            var installed = CreateFolder("Accessory/blink", "000.png", "child/001.png");
            foreach (var source in new[] { _dir.FullName, Destination, Path.Combine(installed, "child") })
            {
                var result = await _model.CopyAccessoryFolderAsync(source, AccessoryType.NumberedPng, UnexpectedConfirmation);
                Assert.That(result, Is.EqualTo(FolderImportResult.InvalidLocation));
            }
            Assert.That(await _model.CopyAccessoryFolderAsync(installed, AccessoryType.NumberedPng, UnexpectedConfirmation),
                Is.EqualTo(FolderImportResult.Imported));
            Assert.That(Directory.GetDirectories(Destination), Is.EqualTo(new[] { installed }));
        }

        [Test]
        public async Task RechecksDestinationAfterConfirmation()
        {
            var source = CreateFolder("blink", "000.png");
            var installed = CreateFolder("Accessory/blink", "001.png");
            var result = await _model.CopyAccessoryFolderAsync(source, AccessoryType.NumberedPng, (_, path) =>
            {
                File.WriteAllText(Path.Combine(path, "unrelated.txt"), "keep");
                return Task.FromResult(true);
            });
            Assert.That(result, Is.EqualTo(FolderImportResult.InvalidLocation));
            Assert.That(File.Exists(Path.Combine(installed, "unrelated.txt")), Is.True);
            Assert.That(Directory.GetDirectories(Destination), Is.EqualTo(new[] { installed }));
        }

        [Test]
        public async Task FileImportCleansAbandonedWorkButKeepsUnrelatedAndActiveData()
        {
            var stale = CreateFolder("Accessory/.import-" + Guid.NewGuid().ToString("N"),
                "incoming/textures/hat.png", "previous/old.gltf");
            var unknown = CreateFolder("Accessory/.import-" + Guid.NewGuid().ToString("N"),
                "previous/old.gltf", "note.txt");
            var unrelated = CreateFolder("Accessory/.import-mine", "incoming/keep.txt");
            var otherTemp = Path.Combine(CreateFolder("Accessory", "my.tmp"), "my.tmp");
            using var active = new AccessoryImportWork(Destination);
            Directory.CreateDirectory(active.Incoming);
            var inProgress = Path.Combine(active.Incoming, "frame.png");
            File.WriteAllText(inProgress, "active");

            Assert.That(await _model.CopyAccessoryAsync(Source("item.glb"), UnexpectedConfirmation), Is.True);
            Assert.That(Directory.Exists(stale), Is.False);
            Assert.That(File.Exists(Path.Combine(unknown, "previous/old.gltf")), Is.True);
            Assert.That(File.Exists(Path.Combine(unrelated, "incoming/keep.txt")), Is.True);
            Assert.That(File.Exists(otherTemp), Is.True);
            Assert.That(File.ReadAllText(inProgress), Is.EqualTo("active"));
        }

        [Test]
        public async Task FolderImportRetriesLockedCleanupOnNextImport()
        {
            var stale = CreateFolder("Accessory/.import-" + Guid.NewGuid().ToString("N"), "previous/old.png");
            var source = CreateFolder("blink", "000.png");
            using (File.OpenRead(Path.Combine(stale, "previous/old.png")))
            {
                Assert.That(await _model.CopyAccessoryFolderAsync(source, AccessoryType.NumberedPng, UnexpectedConfirmation),
                    Is.EqualTo(FolderImportResult.Imported));
                Assert.That(Directory.Exists(stale), Is.True);
            }
            var installed = Path.Combine(Destination, "blink");
            Assert.That(await _model.CopyAccessoryFolderAsync(installed, AccessoryType.NumberedPng, UnexpectedConfirmation),
                Is.EqualTo(FolderImportResult.Imported));
            Assert.That(Directory.GetDirectories(Destination), Is.EqualTo(new[] { installed }));
        }

        [Test]
        public async Task FailureToRemovePreviousFolderReportsFailureAndCanBeRetried()
        {
            var source = CreateFolder("blink", "new.png");
            var installed = CreateFolder("Accessory/blink", "old.png");
            var old = Path.Combine(installed, "old.png");
            File.SetAttributes(old, FileAttributes.ReadOnly);
            try
            {
                var result = await _model.CopyAccessoryFolderAsync(source, AccessoryType.NumberedPng,
                    (_, _) => Task.FromResult(true));
                Assert.That(result, Is.EqualTo(FolderImportResult.Failed));
                Assert.That(File.Exists(Path.Combine(installed, "new.png")), Is.True);
                Assert.That(Directory.GetDirectories(Destination, ".import-*"), Has.Length.EqualTo(1));
            }
            finally
            {
                foreach (var file in Directory.GetFiles(Destination, "old.png", SearchOption.AllDirectories))
                {
                    File.SetAttributes(file, FileAttributes.Normal);
                }
            }
            var retry = await _model.CopyAccessoryFolderAsync(source, AccessoryType.NumberedPng,
                (_, _) => Task.FromResult(true));
            Assert.That(retry, Is.EqualTo(FolderImportResult.Imported));
            Assert.That(Directory.GetDirectories(Destination), Is.EqualTo(new[] { installed }));
        }

        [Test]
        public async Task CleanupDoesNotRemoveSelectedFileInsideOldWork()
        {
            var stale = CreateFolder("Accessory/.import-" + Guid.NewGuid().ToString("N"), "previous/old.png");
            var source = Path.Combine(stale, "previous/old.png");
            Assert.That(await _model.CopyAccessoryAsync(source, UnexpectedConfirmation), Is.True);
            Assert.That(File.Exists(source), Is.True);
            Assert.That(File.Exists(Path.Combine(Destination, "old.png")), Is.True);
        }

        [Test]
        public void FailedSwapRestoresOriginalFolder()
        {
            var installed = CreateFolder("Accessory/blink", "000.png", "001.png");
            var previous = Path.Combine(_dir.FullName, "previous");
            var missing = Path.Combine(_dir.FullName, "missing");
            Assert.That(() => AccessoryFolder.SwapFolders(missing, installed, previous),
                Throws.InstanceOf<IOException>());
            Assert.That(File.ReadAllText(Path.Combine(installed, "001.png")), Is.EqualTo("001.png"));
            Assert.That(Directory.Exists(previous), Is.False);
        }

        [Test]
        public async Task FolderCannotReplaceAnExistingFile()
        {
            var source = CreateFolder("blink.png", "000.png");
            var installed = CreateFolder("Accessory", "blink.png");
            var result = await _model.CopyAccessoryFolderAsync(source, AccessoryType.NumberedPng, UnexpectedConfirmation);
            Assert.That(result, Is.EqualTo(FolderImportResult.Conflict));
            Assert.That(File.ReadAllText(Path.Combine(installed, "blink.png")), Is.EqualTo("blink.png"));
        }

        [Test]
        public void FailedFolderCopyLeavesOldFilesIntact()
        {
            var source = CreateFolder("blink", "000.png", "001.png");
            var installed = CreateFolder("Accessory/blink", "100.png");
            using var locked = File.Open(Path.Combine(source, "001.png"), FileMode.Open, FileAccess.Read, FileShare.None);
            Assert.That(async () => await _model.CopyAccessoryFolderAsync(source,
                AccessoryType.NumberedPng, (_, _) => Task.FromResult(true)), Throws.InstanceOf<IOException>());
            Assert.That(Directory.GetFiles(installed), Is.EqualTo(new[] { Path.Combine(installed, "100.png") }));
            Assert.That(Directory.GetDirectories(Destination), Is.EqualTo(new[] { installed }));
        }

        [TestCase("星 01.PNG")]
        [TestCase("Model.GlB")]
        public async Task ImportsOneFileAndResetsOnlyTheNewItem(string name)
        {
            var source = Source(name);
            await _panel.ImportFileAsync(source, UnexpectedConfirmation);

            Assert.That(File.ReadAllText(Path.Combine(Destination, name)), Is.EqualTo(File.ReadAllText(source)));
            Assert.That(_panel.Items.Single().FileName, Is.EqualTo(name));
            Assert.That(_ipc.Messages.Select(m => m.Command), Is.EqualTo(new[]
            {
                VmmCommands.ReloadAccessoryFiles, VmmCommands.SetAccessoryLayout, VmmCommands.RequestResetAccessoryLayout,
            }));
            var reset = JsonConvert.DeserializeObject<AccessoryResetTargetItems>(
                MessageDeserializer.ToString(_ipc.Messages.Last().Data));
            Assert.That(reset.FileIds, Is.EqualTo(new[] { name }));
        }

        [Test]
        public async Task OldLayoutMatchesReimportedAccessoryRegardlessOfCase()
        {
            await _panel.ImportFileAsync(Source("Hat.glb"), UnexpectedConfirmation);
            _panel.Items.Single().Name.Value = "帽子";
            _panel.Items.Single().IsVisible.Value = false;
            var save = _model.Save();
            await _panel.DeleteFileAsync(_panel.Items.Single().File, _ => Task.FromResult(true));
            await _panel.ImportFileAsync(Source("hat.GLB"), UnexpectedConfirmation);
            _ipc.Messages.Clear();
            _model.Load(save);

            var item = _panel.Items.Single();
            Assert.That(item.File.FileId, Is.EqualTo("hat.GLB"));
            Assert.That(item.FileName, Is.EqualTo("Hat.glb"));
            Assert.That(item.Name.Value, Is.EqualTo("帽子"));
            Assert.That(item.IsVisible.Value, Is.False);
            Assert.That(_ipc.Messages.Select(m => m.Command), Is.EqualTo(new[] { VmmCommands.SetAccessoryLayout }));
        }

        [Test]
        public async Task ImportsMixedCaseFramesWithoutRenaming()
        {
            var source = CreateFolder("Blink", "000.PNG", "001.pNg");
            await _panel.ImportFolderAsync(source, AccessoryType.NumberedPng, UnexpectedConfirmation);
            var item = _panel.Items.Single();
            Assert.That(item.File.Type, Is.EqualTo(AccessoryType.NumberedPng));
            Assert.That(Directory.GetFiles(item.File.ItemPath).Select(Path.GetFileName),
                Is.EquivalentTo(new[] { "000.PNG", "001.pNg" }));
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

        [TestCase("hat.PNG")]
        [TestCase("hat.GLB")]
        public async Task SelectingTheInstalledFileOnlyReloads(string fileName)
        {
            await _panel.ImportFileAsync(Source(fileName), UnexpectedConfirmation);
            _ipc.Messages.Clear();
            await _panel.ImportFileAsync(Path.Combine(Destination, fileName), UnexpectedConfirmation);
            Assert.That(_ipc.Messages.Select(m => m.Command), Is.EqualTo(new[]
            {
                VmmCommands.ReloadAccessoryFiles, VmmCommands.SetAccessoryLayout,
            }));
        }

        [Test]
        public async Task SelectingGltfAtAccessoryRootCannotImportTheWholeRoot()
        {
            var selection = Path.Combine(CreateFolder("Accessory", "scene.gltf"), "scene.gltf");
            Assert.That(await _model.CopyAccessoryFolderAsync(selection, AccessoryType.Gltf, UnexpectedConfirmation),
                Is.EqualTo(FolderImportResult.InvalidLocation));
            Assert.That(Directory.GetDirectories(Destination), Is.Empty);
        }

        [Test]
        public async Task SelectingAnInstalledFrameAsAnImageCopiesItToRoot()
        {
            var selection = Path.Combine(CreateFolder("Accessory/blink", "000.png"), "000.png");
            await _panel.ImportFileAsync(selection, UnexpectedConfirmation);
            Assert.That(File.Exists(selection), Is.True);
            Assert.That(File.ReadAllText(Path.Combine(Destination, "000.png")), Is.EqualTo("000.png"));
        }

        [TestCase(AccessoryType.Gltf, "scene.GLTF")]
        [TestCase(AccessoryType.NumberedPng, "000.PNG")]
        public async Task SelectingInstalledFolderAccessoryOnlyReloads(AccessoryType type, string fileName)
        {
            var folder = CreateFolder("Accessory/Hat", fileName);
            var selection = type == AccessoryType.Gltf ? Path.Combine(folder, fileName) : folder;
            await _panel.ImportFolderAsync(selection, type, UnexpectedConfirmation);
            _panel.Items.Single().IsExpanded = true;
            _ipc.Messages.Clear();
            await _panel.ImportFolderAsync(selection, type, UnexpectedConfirmation);
            Assert.That(_panel.Items.Single().IsExpanded, Is.True);
            Assert.That(Directory.GetDirectories(Destination), Is.EqualTo(new[] { folder }));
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

        [TestCase("A.png", "B.png")]
        [TestCase("B.png", "A.png")]
        public async Task DeletingAccessoryClearsOnlyItsHotKeysWithoutOpeningSettings(string deleted, string kept)
        {
            await _panel.ImportFileAsync(Source(deleted), UnexpectedConfirmation);
            await _panel.ImportFileAsync(Source(kept), UnexpectedConfirmation);
            var hotKeys = new HotKeySettingModel(_ipc, _model);
            var toggle = (int)HotKeyActions.ToggleAccessory;
            hotKeys.Load(new HotKeySetting
            {
                Items = [
                    new() { Action = toggle, ActionArgString = deleted.ToUpperInvariant(), Key = (int)Key.A, ModifierKeys = (int)ModifierKeys.Control },
                    new() { Action = toggle, ActionArgString = kept },
                    new() { Action = (int)HotKeyActions.CallWtm, ActionArgNumber = 2 },
                    new() { Action = toggle, ActionArgString = deleted },
                ],
            });
            var updates = 0;
            hotKeys.Updated += (_, _) => updates++;
            var target = _model.Files.Single(f => f.FileId == deleted);
            await _panel.DeleteFileAsync(target, _ => Task.FromResult(false));
            Assert.That(updates, Is.Zero);
            Assert.That(hotKeys.Save().Items[0].Action, Is.EqualTo(toggle));
            await _panel.DeleteFileAsync(target, _ => Task.FromResult(true));
            Assert.That(updates, Is.EqualTo(1));

            var saved = hotKeys.Save().Items;
            Assert.That(saved.Select(item => item.Action), Is.EqualTo(new[]
            {
                (int)HotKeyActions.None, toggle, (int)HotKeyActions.CallWtm, (int)HotKeyActions.None,
            }));
            Assert.That(saved[0].Key, Is.EqualTo((int)Key.A));
            Assert.That(saved[0].ModifierKeys, Is.EqualTo((int)ModifierKeys.Control));
            Assert.That(saved[0].ActionArgString, Is.Empty);
            Assert.That(saved[1].ActionArgString, Is.EqualTo(kept));
            Assert.That(saved[2].ActionArgNumber, Is.EqualTo(2));
            await _panel.ImportFileAsync(Source(deleted), UnexpectedConfirmation);
            Assert.That(hotKeys.Items[0].ActionContent, Is.EqualTo(HotKeyActionContent.Empty()));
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
