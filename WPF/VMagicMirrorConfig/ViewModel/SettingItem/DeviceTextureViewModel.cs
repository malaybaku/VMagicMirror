using Baku.VMagicMirror;
using Microsoft.Win32;
using System;
using System.ComponentModel;
using System.Threading.Tasks;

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

            Color = new RgbColorBinding(model.R, model.G, model.B);
            SelectCommand = new ActionCommand(SelectImage);
            RestoreCommand = new ActionCommand(async () => await ChangeImageAsync(null));
            EditColorCommand = new ActionCommand(() =>
                View.ColorEditWindow.ShowColorWindow(View.SettingWindow.CurrentWindow, Color, Name));
            ResetColorCommand = new ActionCommand(() => model.SetColor(model.DefaultRgb));
        }

        public string Name => LocalizedString.GetString(_nameKey);
        public string FilePath => _model.FilePath;
        public RProperty<bool> HasCustomImage => _model.HasCustomImage;
        public RProperty<bool> IsBusy => _model.IsBusy;
        public bool HasColor => _model.HasColor;
        public RgbColorBinding Color { get; }
        public ActionCommand SelectCommand { get; }
        public ActionCommand RestoreCommand { get; }
        public ActionCommand EditColorCommand { get; }
        public ActionCommand ResetColorCommand { get; }

        private async void SelectImage()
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
                await ChangeImageAsync(dialog.FileName);
            }
        }

        private async Task ChangeImageAsync(string? source)
        {
            try
            {
                await _model.ChangeImageAsync(source, () =>
                {
                    var key = source == null ? "Layout_Texture_Delete" : "Layout_Texture_Overwrite";
                    return MessageBoxWrapper.Instance.ShowAsync(Name,
                        string.Format(LocalizedString.GetString(key), FilePath), MessageBoxWrapper.MessageBoxStyle.OKCancel);
                });
            }
            catch (Exception ex)
            {
                LogOutput.Instance.Write(ex);
                await MessageBoxWrapper.Instance.ShowAsync(Name,
                    string.Format(LocalizedString.GetString("Layout_Texture_Error"), FilePath),
                    MessageBoxWrapper.MessageBoxStyle.OK);
            }
        }
    }
}
