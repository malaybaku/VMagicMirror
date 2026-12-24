using Baku.VMagicMirror;
using Microsoft.Win32;
using System;
using System.ComponentModel;

namespace Baku.VMagicMirrorConfig.ViewModel
{
    public sealed class DeviceTextureViewModel : ViewModelBase
    {
        private readonly DeviceTextureModel _model;
        private readonly string _nameKey;

        internal DeviceTextureViewModel(DeviceTextureModel model)
        {
            _model = model;
            _nameKey = model.Type switch
            {
                DeviceTexture.Key => "WordToMotion_AssignDevice_Keyboard_Short",
                DeviceTexture.GamepadBody => "Layout_Gamepad",
                DeviceTexture.ArcadeStick => "Motion_Arm_GamepadMode_ArcadeStick",
                DeviceTexture.PenTablet => "Motion_Arm_MouseAndKeyMode_PenTablet",
                _ => "Layout_Texture_" + model.Type,
            };
            PropertyChangedEventManager.AddHandler(LanguageSelector.Instance,
                (_, _) => RaisePropertyChanged(nameof(Name)), nameof(LanguageSelector.LanguageName));

            model.FilePath.AddWeakEventHandler((_, _) => RaisePropertyChanged(nameof(FilePath)));
            model.KeyboardMapping.AddWeakEventHandler((_, _) => RaisePropertyChanged(nameof(KeyboardMapping)));
            Color = new RgbColorBinding(model.R, model.G, model.B);
            SelectCommand = new ActionCommand(SelectImage);
            ClearCommand = new ActionCommand(model.ClearImage);
            EditColorCommand = new ActionCommand(() =>
                View.ColorEditWindow.ShowColorWindow(View.SettingWindow.CurrentWindow, Color, Name));
            ResetColorCommand = new ActionCommand(() => model.SetColor(model.DefaultRgb));
        }

        public string Name => LocalizedString.GetString(_nameKey);
        public string FilePath
        {
            get => _model.FilePath.Value;
            set => _model.SelectImage(value);
        }
        public bool HasColor => _model.HasColor;
        public bool IsKeyboard => _model.Type == DeviceTexture.Key;
        public KeyboardTextureMapping KeyboardMapping
        {
            get => _model.KeyboardMapping.Value;
            set => _model.SetKeyboardMapping(value);
        }
        public RgbColorBinding Color { get; }
        public ActionCommand SelectCommand { get; }
        public ActionCommand ClearCommand { get; }
        public ActionCommand EditColorCommand { get; }
        public ActionCommand ResetColorCommand { get; }

        private void SelectImage()
        {
            var dialog = new OpenFileDialog
            {
                ClientGuid = FileDialogClientGuids.DeviceTexture,
                DefaultDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
                Filter = "PNG (*.png)|*.png",
                Title = Name,
            };
            if (dialog.ShowDialog(View.SettingWindow.CurrentWindow) == true)
            {
                _model.SelectImage(dialog.FileName);
            }
        }
    }
}
