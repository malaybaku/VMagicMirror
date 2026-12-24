using Baku.VMagicMirror;
using Baku.VMagicMirror.IpcMessage;
using Newtonsoft.Json;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Windows.Data;
using System.Xml.Serialization;

namespace Baku.VMagicMirrorConfig.Test
{
    public class DeviceTextureTests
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

            public DeviceTextureRequest LastRequest => JsonConvert.DeserializeObject<DeviceTextureRequest>(
                MessageDeserializer.ToString(Messages.Last(m => m.Command == VmmCommands.SetDeviceTexture).Data));
        }

        private DirectoryInfo _dir;
        private TestIpc _ipc;
        private LayoutSettingModel _layout;
        private DeviceTextureModel Key => _layout.DeviceTextures.Single(t => t.Type == DeviceTexture.Key);
        private string Source => Path.Combine(_dir.FullName, "キー 1.png");
        private string TextureDir => Path.Combine(_dir.FullName, "Textures");
        private string LegacyKey => Path.Combine(TextureDir, "key.png");
        private static readonly XmlSerializer Serializer = new(typeof(SaveData));

        [SetUp]
        public void SetUp()
        {
            _dir = Directory.CreateTempSubdirectory();
            _ipc = new TestIpc();
            _layout = new LayoutSettingModel(_ipc, _ipc, TextureDir);
            File.WriteAllText(Source, "source");
        }

        [TearDown]
        public void TearDown() => _dir.Delete(true);

        private static LayoutSetting Deserialize(string xml)
        {
            using var input = new StringReader(xml);
            return ((SaveData)Serializer.Deserialize(input)).LayoutSetting;
        }

        private LayoutSetting RoundTrip()
        {
            using var output = new StringWriter();
            Serializer.Serialize(output, new SaveData { LayoutSetting = _layout.Save() });
            return Deserialize(output.ToString());
        }

        [Test]
        public void KeyboardMappingSurvivesImageChangesAndRestoresWithTheSlot()
        {
            var vm = new ViewModel.DeviceTextureViewModel(Key);
            Assert.That(vm.IsKeyboard, Is.True);
            Assert.That(vm.KeyboardMapping, Is.EqualTo(KeyboardTextureMapping.PerKey));
            vm.KeyboardMapping = KeyboardTextureMapping.EntireKeyboard;
            Assert.That(_ipc.Messages, Is.Empty);
            var withoutImage = RoundTrip();

            vm.FilePath = Source;
            Assert.That(_ipc.LastRequest.KeyboardMapping, Is.EqualTo(KeyboardTextureMapping.EntireKeyboard));
            Key.SetColor(0x123456);
            vm.FilePath = Path.Combine(_dir.FullName, "missing.png");
            Assert.That(_ipc.LastRequest.KeyboardMapping, Is.EqualTo(KeyboardTextureMapping.EntireKeyboard));
            var withImage = RoundTrip();
            vm.ClearCommand.Execute(null);
            Assert.That(vm.KeyboardMapping, Is.EqualTo(KeyboardTextureMapping.EntireKeyboard));
            _layout.ResetDeviceTextures();
            Assert.That(vm.KeyboardMapping, Is.EqualTo(KeyboardTextureMapping.PerKey));

            _layout.Load(withoutImage);
            Assert.That(vm.FilePath, Is.Empty);
            Assert.That(vm.KeyboardMapping, Is.EqualTo(KeyboardTextureMapping.EntireKeyboard));
            _layout.Load(Deserialize("<SaveData><LayoutSetting /></SaveData>"));
            Assert.That(vm.KeyboardMapping, Is.EqualTo(KeyboardTextureMapping.PerKey));
            _ipc.Messages.Clear();
            _layout.Load(withImage);
            Assert.That(_ipc.Messages.Select(m => m.Command),
                Is.EqualTo(new[] { VmmCommands.SetDeviceLayout, VmmCommands.SetDeviceTexture }));
            Assert.That(_ipc.LastRequest.KeyboardMapping, Is.EqualTo(KeyboardTextureMapping.EntireKeyboard));
            Assert.That(_ipc.LastRequest.Rgb, Is.EqualTo(0x123456));
        }

        [Test]
        public void MappingChangesNeverReloadTheImageAndOnlyAffectTheKeyboard()
        {
            Key.SelectImage(Source);
            _ipc.Messages.Clear();
            foreach (var texture in _layout.DeviceTextures)
            {
                var vm = new ViewModel.DeviceTextureViewModel(texture);
                Assert.That(vm.IsKeyboard, Is.EqualTo(texture == Key));
                vm.KeyboardMapping = KeyboardTextureMapping.EntireKeyboard;
                Assert.That(vm.KeyboardMapping, Is.EqualTo(texture == Key
                    ? KeyboardTextureMapping.EntireKeyboard : KeyboardTextureMapping.PerKey));
            }
            var message = _ipc.Messages.Single();
            Assert.That(message.Command, Is.EqualTo(VmmCommands.SetKeyboardTextureMapping));
            Assert.That(MessageDeserializer.ToInt(message.Data), Is.EqualTo((int)KeyboardTextureMapping.EntireKeyboard));
            Key.SetKeyboardMapping(KeyboardTextureMapping.PerKey);
            Assert.That(MessageDeserializer.ToInt(_ipc.Messages.Last().Data), Is.Zero);
        }

        [Test]
        public void OnlyLegacyLoadsImportFixedPathsAndClearSurvivesRestart()
        {
            Directory.CreateDirectory(TextureDir);
            File.WriteAllText(LegacyKey, "legacy");
            _layout = new LayoutSettingModel(_ipc, _ipc, TextureDir);
            Assert.That(Key.FilePath.Value, Is.Empty);
            _layout.Load(Deserialize("<SaveData><LayoutSetting /></SaveData>"));
            Assert.That(Key.FilePath.Value, Is.EqualTo(LegacyKey));
            Assert.That(Key.Rgb, Is.EqualTo(0xFFFFFF));
            Assert.That(_ipc.LastRequest.FilePath, Is.EqualTo(LegacyKey));
            Assert.That(_ipc.LastRequest.KeyboardMapping, Is.EqualTo(KeyboardTextureMapping.PerKey));
            var migrated = RoundTrip();
            Assert.That(migrated.DeviceTextures, Has.Length.EqualTo(13));
            Assert.That(migrated.DeviceTextures.Count(t => t.Rgb.HasValue), Is.EqualTo(8));
            Assert.That(migrated.DeviceTextures.Single(t => t.Type == DeviceTexture.Key).FilePath, Is.EqualTo(LegacyKey));
            Assert.That(migrated.DeviceTextures.Any(t => t.Type == DeviceTexture.CarHandle), Is.False);

            Key.ClearImage();
            var cleared = RoundTrip();
            Assert.That(cleared.DeviceTextures.All(t => t.FilePath == ""), Is.True);
            _layout = new LayoutSettingModel(_ipc, _ipc, TextureDir);
            _layout.Load(cleared);
            Assert.That(Key.FilePath.Value, Is.Empty);
            Assert.That(Key.Rgb, Is.EqualTo(0xFFFFFF));
            Assert.That(File.ReadAllText(LegacyKey), Is.EqualTo("legacy"));
        }

        [Test]
        public void ColorOnlyXmlKeepsTintWhenImportingLegacyPath()
        {
            Directory.CreateDirectory(TextureDir);
            File.WriteAllText(LegacyKey, "legacy");
            _layout.Load(Deserialize("""
                <SaveData><LayoutSetting><DeviceTextures>
                  <DeviceTextureColor><Type>Key</Type><Rgb>0</Rgb></DeviceTextureColor>
                  <DeviceTextureColor><Type>Pad</Type><Rgb>123</Rgb></DeviceTextureColor>
                </DeviceTextures></LayoutSetting></SaveData>
                """));
            Assert.That(Key.FilePath.Value, Is.EqualTo(LegacyKey));
            Assert.That(Key.Rgb, Is.Zero);
            Assert.That(_layout.DeviceTextures.Single(t => t.Type == DeviceTexture.Pad).Rgb, Is.EqualTo(123));
        }

        [Test]
        public void ChangingSlotsSendsImageAndColorTogetherAndRestoresDefault()
        {
            Key.SetColor(0xEF0011);
            var standard = RoundTrip();
            Key.SelectImage(Source);
            Key.SetColor(0x123456);
            var custom = RoundTrip();
            Key.SelectImage(Path.Combine(_dir.FullName, "second.png"));
            _ipc.Messages.Clear();
            _layout.Load(custom);
            Assert.That(_ipc.Messages.Select(m => m.Command),
                Is.EqualTo(new[] { VmmCommands.SetDeviceLayout, VmmCommands.SetDeviceTexture }));
            Assert.That(_ipc.LastRequest.Type, Is.EqualTo(DeviceTexture.Key));
            Assert.That(_ipc.LastRequest.FilePath, Is.EqualTo(Source));
            Assert.That(_ipc.LastRequest.Rgb, Is.EqualTo(0x123456));
            _layout.Load(standard);
            Assert.That(_ipc.LastRequest.FilePath, Is.Empty);
            Assert.That(_ipc.LastRequest.Rgb, Is.EqualTo(0xEF0011));
        }

        [Test]
        public void SelectionAndResetsNeverModifyFiles()
        {
            Key.SetColor(0xFF0000);
            Key.SelectImage(Source);
            Assert.That(Key.Rgb, Is.EqualTo(0xFFFFFF));
            _ipc.Messages.Clear();
            Key.SelectImage(Source);
            Assert.That(_ipc.Messages.Single().Command, Is.EqualTo(VmmCommands.SetDeviceTexture));
            Key.SetColor(0x112233);
            Key.SetColor(Key.DefaultRgb);
            Assert.That(Key.Rgb, Is.EqualTo(0xFFFFFF));
            Assert.That(Key.FilePath.Value, Is.EqualTo(Source));
            _layout.ResetToDefault();
            Assert.That(Key.FilePath.Value, Is.Empty);
            Assert.That(Key.Rgb, Is.EqualTo(0x00FFFF));
            Assert.That(File.ReadAllText(Source), Is.EqualTo("source"));
            Assert.That(Directory.Exists(TextureDir), Is.False);
        }

        [Test]
        public void EditingAndClearingPathsKeepTintUntilTheNextFirstSelection()
        {
            var vm = new ViewModel.DeviceTextureViewModel(Key);
            vm.FilePath = Source;
            Key.SetColor(0xABCDEF);
            vm.FilePath = Path.Combine(_dir.FullName, "missing.png");
            Assert.That(_ipc.LastRequest.Rgb, Is.EqualTo(0xABCDEF));
            vm.FilePath = "?:invalid";
            Assert.That(_ipc.LastRequest.FilePath, Is.EqualTo("?:invalid"));
            var saved = RoundTrip();
            vm.ClearCommand.Execute(null);
            Assert.That(vm.FilePath, Is.Empty);
            Assert.That(_ipc.LastRequest.FilePath, Is.Empty);
            Assert.That(_ipc.LastRequest.Rgb, Is.EqualTo(0xABCDEF));
            vm.ClearCommand.Execute(null);
            Assert.That(Key.Rgb, Is.EqualTo(0xABCDEF));
            vm.FilePath = Source;
            Assert.That(Key.Rgb, Is.EqualTo(0xFFFFFF));
            _layout.Load(saved);
            Assert.That(vm.FilePath, Is.EqualTo("?:invalid"));
            Assert.That(Key.Rgb, Is.EqualTo(0xABCDEF));
            vm.FilePath = "";
            Assert.That(Key.Rgb, Is.EqualTo(0xABCDEF));
            vm.ResetColorCommand.Execute(null);
            Assert.That(Key.Rgb, Is.EqualTo(0x00FFFF));
        }

        [TestCase(false)]
        [TestCase(true)]
        [Apartment(ApartmentState.STA)]
        public void RejectsXmlInvalidPathWithoutChangingImageOrTint(bool hasImage)
        {
            var vm = new ViewModel.DeviceTextureViewModel(Key);
            var original = hasImage ? Source : "";
            vm.FilePath = original;
            Key.SetColor(0x123456);
            _ipc.Messages.Clear();

            var field = new TextBox { DataContext = vm };
            field.SetBinding(TextBox.TextProperty, new Binding(nameof(vm.FilePath))
            {
                Mode = BindingMode.TwoWay,
                UpdateSourceTrigger = UpdateSourceTrigger.LostFocus,
            });
            field.SelectAll();
            field.SelectedText = "C:\\images\\a\u001Bb.png";
            field.GetBindingExpression(TextBox.TextProperty).UpdateSource();

            var saved = RoundTrip().DeviceTextures.Single(t => t.Type == DeviceTexture.Key);
            Assert.That(saved.FilePath, Is.EqualTo(original));
            Assert.That(saved.Rgb, Is.EqualTo(0x123456));
            Assert.That(field.Text, Is.EqualTo(original));
            Assert.That(_ipc.Messages, Is.Empty);
        }

        [Test]
        public void ResetDeviceTexturesOnlyRestoresAppearance()
        {
            Directory.CreateDirectory(TextureDir);
            File.WriteAllText(LegacyKey, "legacy");
            _layout.HidVisibility.Value = false;
            _layout.CameraFov.Value = 43;
            _layout.DeviceLayout.Value = "layout";
            foreach (var texture in _layout.DeviceTextures)
            {
                if (texture != Key) texture.SelectImage(Source);
                texture.SetColor(0x123456);
            }
            _ipc.Messages.Clear();
            _layout.ResetDeviceTextures();
            Assert.That(_ipc.Messages, Has.Count.EqualTo(13));
            Assert.That(_ipc.Messages.All(m => m.Command == VmmCommands.SetDeviceTexture), Is.True);
            Assert.That(_layout.HidVisibility.Value, Is.False);
            Assert.That(_layout.CameraFov.Value, Is.EqualTo(43));
            Assert.That(_layout.DeviceLayout.Value, Is.EqualTo("layout"));
            foreach (var texture in _layout.DeviceTextures)
            {
                Assert.That(texture.FilePath.Value, Is.Empty);
                Assert.That(texture.Rgb, Is.EqualTo(texture.Type.DefaultRgb(false)));
            }
            Assert.That(File.ReadAllText(LegacyKey), Is.EqualTo("legacy"));
        }

        [Test]
        public void TypedColorComponentsAreClampedAndDoNotReload()
        {
            Key.R.Value = -1;
            Key.G.Value = 256;
            Key.B.Value = 20;
            Assert.That(Key.Rgb, Is.EqualTo(0x00FF14));
            Assert.That(RoundTrip().DeviceTextures.Single(t => t.Type == DeviceTexture.Key).Rgb, Is.EqualTo(0x00FF14));
            Assert.That(_ipc.Messages.All(m => m.Command == VmmCommands.SetDeviceTextureColor), Is.True);
            Assert.That(MessageDeserializer.ToIntArray(_ipc.Messages.Last().Data),
                Is.EqualTo(new[] { (int)DeviceTexture.Key, 0x00FF14 }));
            Key.SetColor(0x00FF14);
            Assert.That(Key.R.Value, Is.Zero);
            Assert.That(Key.G.Value, Is.EqualTo(255));
        }

        [Test]
        public void MangaImportsTheCorrectFileAndDoesNotStoreColor()
        {
            Directory.CreateDirectory(TextureDir);
            var path = Path.Combine(TextureDir, "manga_gamepad_stick.png");
            File.Copy(Source, path);
            _layout.Load(new LayoutSetting());
            var manga = _layout.DeviceTextures.Single(t => t.Type == DeviceTexture.MangaGamepadStick);
            manga.SetColor(0x123456);
            Assert.That(_ipc.Messages.Last().Command, Is.EqualTo(VmmCommands.SetDeviceTexture));
            Assert.That(_ipc.LastRequest.FilePath, Is.EqualTo(path));
            Assert.That(RoundTrip().DeviceTextures.Single(t => t.Type == manga.Type).Rgb, Is.Null);
        }
    }
}
