using Baku.VMagicMirror;
using Baku.VMagicMirror.IpcMessage;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace Baku.VMagicMirrorConfig.Test
{
    public class DeviceTextureTests
    {
        private sealed class TestIpc : IMessageSender, IMessageReceiver
        {
            public List<Message> Messages { get; } = [];
            public bool AcceptReload { get; set; } = true;
            public void SendMessage(Message message) => Messages.Add(message);
            public Task<string> QueryMessageAsync(Message message)
            {
                Messages.Add(message);
                return Task.FromResult(AcceptReload.ToString());
            }
            public void Start() { }
            public void Stop() { }
            public event Action<CommandReceivedData> ReceivedCommand { add { } remove { } }
            public event EventHandler<QueryReceivedEventArgs> ReceivedQuery { add { } remove { } }
        }

        private DirectoryInfo _dir;
        private TestIpc _ipc;
        private LayoutSettingModel _layout;
        private DeviceTextureModel Key => _layout.DeviceTextures.Single(t => t.Type == DeviceTexture.Key);
        private string Source => Path.Combine(_dir.FullName, "source.png");
        private string TextureDir => Path.Combine(_dir.FullName, "Textures");

        [SetUp]
        public void SetUp()
        {
            _dir = Directory.CreateTempSubdirectory();
            _ipc = new TestIpc();
            _layout = new LayoutSettingModel(_ipc, _ipc, TextureDir);
            File.WriteAllBytes(Source, Convert.FromBase64String(
                "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII="));
        }

        [TearDown]
        public void TearDown() => _dir.Delete(true);

        [Test]
        public void LegacySaveUsesWhiteOnlyForExistingCustomImages()
        {
            Directory.CreateDirectory(TextureDir);
            File.Copy(Source, Key.FilePath);
            _layout = new LayoutSettingModel(_ipc, _ipc, TextureDir);
            var serializer = new XmlSerializer(typeof(SaveData));
            using var input = new StringReader("<SaveData><LayoutSetting /></SaveData>");
            var data = (SaveData)serializer.Deserialize(input);
            _layout.Load(data.LayoutSetting);
            Assert.That(Key.Rgb, Is.EqualTo(0xFFFFFF));
            Assert.That(_layout.DeviceTextures.Single(t => t.Type == DeviceTexture.ArcadeStick).Rgb, Is.EqualTo(0x00FFFF));
            Assert.That(_layout.Save().DeviceTextures, Is.Empty);
            Assert.That(_layout.DeviceTextures.Count(t => t.HasColor), Is.EqualTo(8));
            Assert.That(_layout.DeviceTextures.Count(t => !t.HasColor), Is.EqualTo(5));
            Assert.That(_layout.DeviceTextures.Any(t => t.Type == DeviceTexture.CarHandle), Is.False);
        }

        [Test]
        public void ColorsRoundTripPerSaveAndResetWhenLoadingAnUnmodifiedSlot()
        {
            Key.SetColor(0xEF0011);
            var serializer = new XmlSerializer(typeof(SaveData));
            using var xml = new StringWriter();
            serializer.Serialize(xml, new SaveData { LayoutSetting = _layout.Save() });
            _layout.Load(new LayoutSetting());
            Assert.That(Key.Rgb, Is.EqualTo(0x00FFFF));
            using var input = new StringReader(xml.ToString());
            _layout.Load(((SaveData)serializer.Deserialize(input)).LayoutSetting);
            Assert.That(Key.Rgb, Is.EqualTo(0xEF0011));
            Assert.That(_ipc.Messages.Last().Command, Is.EqualTo(VmmCommands.SetDeviceTextureColor));
            Assert.That(MessageDeserializer.ToIntArray(_ipc.Messages.Last().Data),
                Is.EqualTo(new[] { (int)DeviceTexture.Key, 0xEF0011 }));
        }

        [Test]
        public async Task ReplaceResetDeleteAndCancelOnlyAffectTheFixedCopy()
        {
            Key.SetColor(0xFF0000);
            await Key.ChangeImageAsync(Source, UnexpectedConfirmation);
            Assert.That(Key.FilePath, Is.EqualTo(Path.Combine(TextureDir, "key.png")));
            Assert.That(File.ReadAllBytes(Key.FilePath), Is.EqualTo(File.ReadAllBytes(Source)));
            Assert.That(Key.Rgb, Is.EqualTo(0xFFFFFF));
            Assert.That(Key.HasCustomImage.Value, Is.True);
            Key.SetColor(0x112233);
            _ipc.Messages.Clear();
            await Key.ChangeImageAsync(Source, () => Task.FromResult(false));
            await Key.ChangeImageAsync(null, () => Task.FromResult(false));
            Assert.That(_ipc.Messages, Is.Empty);
            Assert.That(Key.Rgb, Is.EqualTo(0x112233));
            await Key.ChangeImageAsync(Key.FilePath, UnexpectedConfirmation);
            Assert.That(Key.Rgb, Is.EqualTo(0xFFFFFF));
            Key.SetColor(0x123456);
            _layout.ResetToDefault();
            Assert.That(Key.Rgb, Is.EqualTo(0xFFFFFF));
            Assert.That(File.Exists(Key.FilePath), Is.True);
            await Key.ChangeImageAsync(null, () => Task.FromResult(true));
            Assert.That(File.Exists(Key.FilePath), Is.False);
            Assert.That(File.Exists(Source), Is.True);
            Assert.That(Key.Rgb, Is.EqualTo(0x00FFFF));
            Assert.That(Key.HasCustomImage.Value, Is.False);
        }

        [Test]
        public void TypedColorComponentsAreClampedIndependently()
        {
            Key.R.Value = -1;
            Key.G.Value = 256;
            Key.B.Value = 20;
            Assert.That(Key.Rgb, Is.EqualTo(0x00FF14));
            Assert.That(_layout.Save().DeviceTextures.Single().Rgb, Is.EqualTo(0x00FF14));
            Key.SetColor(0x00FF14);
            Assert.That(Key.R.Value, Is.Zero);
            Assert.That(Key.G.Value, Is.EqualTo(255));
        }

        [Test]
        public async Task ConfirmedOverwriteReplacesExistingFileAndResetsTint()
        {
            Directory.CreateDirectory(TextureDir);
            File.WriteAllText(Key.FilePath, "old");
            Key.SetColor(0x112233);
            var confirmed = false;
            await Key.ChangeImageAsync(Source, () => Task.FromResult(confirmed = true));
            Assert.That(confirmed, Is.True);
            Assert.That(Key.Rgb, Is.EqualTo(0xFFFFFF));
            Assert.That(File.ReadAllBytes(Key.FilePath), Is.EqualTo(File.ReadAllBytes(Source)));
            Assert.That(Directory.GetFiles(TextureDir), Has.Length.EqualTo(1));
        }

        [Test]
        public async Task FailedReloadAndInvalidPngPreserveOldFileAndColor()
        {
            Directory.CreateDirectory(TextureDir);
            File.WriteAllText(Key.FilePath, "old");
            Key.SetColor(0x112233);
            _ipc.AcceptReload = false;
            foreach (var path in new[] { Source, null })
            {
                await Assert.ThrowsAsync<InvalidDataException>(() => Key.ChangeImageAsync(path, () => Task.FromResult(true)));
                Assert.That(File.ReadAllText(Key.FilePath), Is.EqualTo("old"));
            }
            _ipc.Messages.Clear();
            await File.WriteAllTextAsync(Source, "invalid png");
            await Assert.CatchAsync<Exception>(() => Key.ChangeImageAsync(Source, () => Task.FromResult(true)));
            Assert.That(_ipc.Messages, Is.Empty);
            Assert.That(Key.Rgb, Is.EqualTo(0x112233));
            Assert.That(File.ReadAllText(Key.FilePath), Is.EqualTo("old"));
            Assert.That(Directory.GetFiles(TextureDir), Has.Length.EqualTo(1));
        }

        [Test]
        public async Task MangaOnlyReloadsTheCorrectFile()
        {
            var manga = _layout.DeviceTextures.Single(t => t.Type == DeviceTexture.MangaGamepadStick);
            await manga.ChangeImageAsync(Source, UnexpectedConfirmation);
            manga.SetColor(0x123456);
            Assert.That(Path.GetFileName(manga.FilePath), Is.EqualTo("manga_gamepad_stick.png"));
            var message = _ipc.Messages.Single();
            Assert.That(message.Command, Is.EqualTo(VmmCommands.ReloadDeviceTexture));
            Assert.That(MessageDeserializer.ToInt(message.Data), Is.EqualTo((int)manga.Type));
        }

        private static Task<bool> UnexpectedConfirmation() => throw new AssertionException("Unexpected confirmation");
    }
}
