using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Win32;

namespace Baku.VMagicMirrorConfig.ViewModel
{
    public class AccessorySettingViewModel : ViewModelBase
    {
        public AccessorySettingViewModel() : this(
            ModelResolver.Instance.Resolve<AccessorySettingModel>(),
            ModelResolver.Instance.Resolve<LayoutSettingModel>()
            )
        {
        }

        internal AccessorySettingViewModel(AccessorySettingModel model, LayoutSettingModel layoutModel)
        {
            Items = new ReadOnlyObservableCollection<AccessoryItemViewModel>(_items);
            _model = model;
            _layoutModel = layoutModel;

            ResetCommand = new ActionCommand(ResetToDefault);
            ImportPngCommand = new ActionCommand(() => ImportFile(model: false));
            ImportPngSequenceCommand = new ActionCommand(ImportPngSequence);
            ImportModelCommand = new ActionCommand(() => ImportFile(model: true));
            DeleteFileCommand = new ActionCommand<AccessoryFile>(async file =>
            {
                if (file != null)
                {
                    var key = file.IsFolder ? "Accessory_ConfirmDeleteFolder" : "Accessory_ConfirmDeleteFile";
                    await DeleteFileAsync(file, path => ConfirmAsync(key, path));
                }
            });
            OpenAccessoryFolderCommand = new ActionCommand(OpenAccessoryFolder);
            ReloadFilesCommand = new ActionCommand(async () => await ReloadFilesAsync());
            OpenAccessoryTipsUrlCommand = new ActionCommand(OpenAccessoryTipsUrl);

            if (!IsInDesignMode)
            {
                //NOTE: ここはアプリとViewModelの生存期間が同じ前提で書いてる(あまり良くはない)
                _model.Loaded += (_, __) => OnLoaded();
                _model.ItemRefreshed += () => OnLoaded(keepExpanded: true);
            }
        }

        private readonly AccessorySettingModel _model;
        private readonly LayoutSettingModel _layoutModel;

        private readonly ObservableCollection<AccessoryItemViewModel> _items 
            = new ObservableCollection<AccessoryItemViewModel>();
        public ReadOnlyObservableCollection<AccessoryItemViewModel> Items { get; }

        public RProperty<bool> EnableDeviceFreeLayout => _layoutModel.EnableDeviceFreeLayout;

        public RProperty<bool> CanManageFiles { get; } = new(true);
        public ActionCommand ImportPngCommand { get; }
        public ActionCommand ImportPngSequenceCommand { get; }
        public ActionCommand ImportModelCommand { get; }
        public ActionCommand<AccessoryFile> DeleteFileCommand { get; }
        public ActionCommand OpenAccessoryFolderCommand { get; }
        public ActionCommand ReloadFilesCommand { get; }
        public ActionCommand OpenAccessoryTipsUrlCommand { get; }
        public ActionCommand ResetCommand { get; }

        private void OnLoaded(bool keepExpanded = false)
        {
            var expanded = _items.Where(i => keepExpanded && i.IsExpanded).Select(i => i.FileName).ToHashSet(AccessoryFile.FileIdComparer);
            foreach(var item in _items)
            {
                item.Dispose();
            }
            _items.Clear();

            for(int i = 0; i < _model.Items.Items.Length; i++)
            {
                var item = new AccessoryItemViewModel(_model, i);
                item.IsExpanded = expanded.Contains(item.FileName);
                _items.Add(item);
            }
        }

        private async void ImportFile(bool model)
        {
            var dialog = new OpenFileDialog
            {
                ClientGuid = model ? FileDialogClientGuids.AccessoryModel : FileDialogClientGuids.Accessory,
                DefaultDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
                Filter = model ? "GLB / glTF (*.glb;*.gltf)|*.glb;*.gltf" : "PNG (*.png)|*.png",
                Multiselect = false,
            };
            if (dialog.ShowDialog(Application.Current.MainWindow) != true)
            {
                return;
            }

            var extension = Path.GetExtension(dialog.FileName).ToLowerInvariant();
            if (model && extension == ".gltf")
            {
                await ImportFolderAsync(dialog.FileName, AccessoryType.Gltf, ConfirmGltfImportAsync);
            }
            else if (extension == (model ? ".glb" : ".png"))
            {
                await ImportFileAsync(dialog.FileName, path => ConfirmAsync("Accessory_ConfirmOverwrite", path));
            }
            else
            {
                await ShowFileMessageAsync(LocalizedString.GetString("Accessory_ImportFailed") + "\n" + dialog.FileName);
            }
        }

        internal async Task ImportFileAsync(string source, Func<string, Task<bool>> confirmOverwrite)
        {
            CanManageFiles.Value = false;
            try
            {
                if (await _model.CopyAccessoryAsync(source, confirmOverwrite))
                {
                    await ReloadFilesAsync();
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
            {
                await ShowFileMessageAsync(LocalizedString.GetString("Accessory_ImportFailed") + "\n" + source);
            }
            finally
            {
                CanManageFiles.Value = true;
            }
        }

        private async void ImportPngSequence()
        {
            var dialog = new OpenFolderDialog
            {
                ClientGuid = FileDialogClientGuids.AccessoryPngSequence,
                DefaultDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
                Title = LocalizedString.GetString("Accessory_ImportPngSequence"),
                Multiselect = false,
            };
            if (dialog.ShowDialog(Application.Current.MainWindow) == true)
            {
                // 連番PNGで確認が必要なのは既存フォルダを置き換える場合のみ。
                await ImportFolderAsync(dialog.FolderName, AccessoryType.NumberedPng,
                    (_, destination) => ConfirmAsync("Accessory_ConfirmReplaceFolder", destination!));
            }
        }

        private static Task<bool> ConfirmGltfImportAsync(string source, string? destinationToReplace)
            => destinationToReplace == null
                ? ConfirmAsync("Accessory_ConfirmImportGltf", source)
                : ConfirmAsync("Accessory_ConfirmReplaceGltf", source, destinationToReplace);

        internal async Task ImportFolderAsync(string source, AccessoryType type, ConfirmFolderImport confirmImport)
        {
            var folder = type == AccessoryType.Gltf ? Path.GetDirectoryName(source) : source;
            CanManageFiles.Value = false;
            try
            {
                var result = await _model.CopyAccessoryFolderAsync(source, type, confirmImport);
                switch (result)
                {
                    case FolderImportResult.Imported:
                        await ReloadFilesAsync();
                        break;
                    case FolderImportResult.InvalidSource:
                        var key = type == AccessoryType.Gltf ? "Accessory_InvalidGltf" : "Accessory_InvalidPngSequence";
                        await ShowFileMessageAsync(LocalizedString.GetString(key));
                        break;
                    case FolderImportResult.InvalidLocation:
                        await ShowFileMessageAsync(LocalizedString.GetString("Accessory_FolderImportFailed") + "\n" + folder);
                        break;
                    case FolderImportResult.Conflict:
                        await ShowFileMessageAsync(LocalizedString.GetString("Accessory_FolderConflict"));
                        break;
                    case FolderImportResult.Failed:
                        // 置き換え後に旧データの削除で失敗した場合も一覧を更新する。
                        await ReloadFilesAsync();
                        await ShowFileMessageAsync(LocalizedString.GetString("Accessory_ImportRetry"));
                        break;
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                await ShowFileMessageAsync(LocalizedString.GetString("Accessory_ImportRetry"));
            }
            finally
            {
                CanManageFiles.Value = true;
            }
        }

        internal async Task DeleteFileAsync(AccessoryFile file, Func<string, Task<bool>> confirmDelete)
        {
            if (!CanManageFiles.Value)
            {
                return;
            }

            CanManageFiles.Value = false;
            try
            {
                if (!await confirmDelete(file.ItemPath))
                {
                    return;
                }

                try
                {
                    await _model.DeleteAccessoryAsync(file);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    await ShowFileMessageAsync(LocalizedString.GetString("Accessory_DeleteFailed") + "\n" + file.ItemPath);
                }

                // フォルダ削除に失敗した場合も一部のファイルは削除されている可能性がある。
                await ReloadFilesAsync();
            }
            finally
            {
                CanManageFiles.Value = true;
            }
        }

        private static Task<bool> ConfirmAsync(string key, params string[] paths)
        {
            // MessageBoxWrapperはウィンドウがない場合もtrueを返すため、確認できないときは中止する。
            if (Application.Current?.MainWindow is not MahApps.Metro.Controls.MetroWindow)
            {
                return Task.FromResult(false);
            }

            return MessageBoxWrapper.Instance.ShowAsync(
                LocalizedString.GetString("Accessory_Header"),
                string.Format(LocalizedString.GetString(key), paths),
                MessageBoxWrapper.MessageBoxStyle.OKCancel);
        }

        private static Task ShowFileMessageAsync(string message) => MessageBoxWrapper.Instance.ShowAsync(
            LocalizedString.GetString("Accessory_Header"), message, MessageBoxWrapper.MessageBoxStyle.OK);

        private void OpenAccessoryFolder()
        {
            if (Directory.Exists(SpecialFilePath.AccessoryFileDir))
            {
                Process.Start(new ProcessStartInfo(SpecialFilePath.AccessoryFileDir)
                {
                    UseShellExecute = true,
                });
            }
        }

        private async Task ReloadFilesAsync()
        {
            try
            {
                _model.RefreshFiles();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                await ShowFileMessageAsync(LocalizedString.GetString("Accessory_ReloadFailed"));
            }
        }

        private void OpenAccessoryTipsUrl() => UrlNavigate.Open(LocalizedString.GetString("URL_docs_accessory"));
        private void ResetToDefault() => SettingResetUtils.ResetSingleCategoryAsync(_model.ResetToDefault);
    }

    //NOTE: ViewModelは設定ファイルを1回読み込むとか、明示的にリロードが要求されるとかの時点で捨てて再生成する。
    //再生成のタイミング = model側もアイテムリロードしてそうなタイミング、という感じ
    public class AccessoryItemViewModel : ViewModelBase
    {
        public static string[] AvailableAttachTargets { get; }

        public static AccessoryImageResolutionLimit[] AvailableResolutionLimits { get; }

        static AccessoryItemViewModel()
        {
            //NOTE: 多言語化したいかどうか微妙なライン…ぶっちゃけ多言語化したくない…
            AvailableAttachTargets = Enum.GetValues<AccessoryAttachTarget>()
                .Select(e => e.ToString())
                .ToArray();

            //こっちはConverterで多言語化
            AvailableResolutionLimits = Enum.GetValues<AccessoryImageResolutionLimit>();
        }


        internal AccessoryItemViewModel(AccessorySettingModel model, int index)
        {
            _model = model;
            _item = model.Items.Items[index];
            File = model.Files.FirstOrDefault(f => AccessoryFile.FileIdComparer.Equals(f.FileId, _item.FileId));
            _model.ItemUpdated += OnItemUpdated;
            ResetCommand = new ActionCommand(Reset);

            FileName = _item.FileId;
            Name = new RProperty<string>(_item.Name, v =>
            {
                _item.Name = v;
                UpdateItemFromUi();
                //NOTE: ここだけは高頻度に発火するのを許す
                _model.NotifyItemNameMaybeChanged(_item);
            });
            IsVisible = new RProperty<bool>(_item.IsVisible, v =>
            {
                _item.IsVisible = v;
                UpdateItemFromUi();
            });
            UseBillboardMode = new RProperty<bool>(_item.UseBillboardMode, v =>
            {
                _item.UseBillboardMode = v;
                UpdateItemFromUi();
                UpdateShowInvalidBillboardWarning();
            });
            AttachTarget = new RProperty<int>((int)_item.AttachTarget, v =>
            {
                _item.AttachTarget = (AccessoryAttachTarget)v;
                UpdateItemFromUi();
                UpdateShowInvalidBillboardWarning();
            });

            PosX = new RProperty<float>(_item.Position.X, v =>
            {
                _item.Position = _item.Position.WithX(v);
                UpdateItemFromUi();
            });
            PosY = new RProperty<float>(_item.Position.Y, v =>
            {
                _item.Position = _item.Position.WithY(v);
                UpdateItemFromUi();
            });
            PosZ = new RProperty<float>(_item.Position.Z, v =>
            {
                _item.Position = _item.Position.WithZ(v);
                UpdateItemFromUi();
            });

            RotX = new RProperty<float>(_item.Rotation.X, v =>
            {
                _item.Rotation = _item.Rotation.WithX(v);
                UpdateItemFromUi();
            });
            RotY = new RProperty<float>(_item.Rotation.Y, v =>
            {
                _item.Rotation = _item.Rotation.WithY(v);
                UpdateItemFromUi();
            });
            RotZ = new RProperty<float>(_item.Rotation.Z, v =>
            {
                _item.Rotation = _item.Rotation.WithZ(v);
                UpdateItemFromUi();
            });

            Scale = new RProperty<float>(_item.Scale.X, v =>
            {
                _item.Scale = new Vector3(v, v, v);
                UpdateItemFromUi();
            });

            FramePerSecond = new RProperty<int>(_item.FramePerSecond, v =>
            {
                _item.FramePerSecond = v;
                UpdateItemFromUi();
            });

            UseAsBlinkEffect = new RProperty<bool>(_item.UseAsBlinkEffect, v =>
            {
                _item.UseAsBlinkEffect = v;
                UpdateItemFromUi();
            });

            //連番画像以外ではまばたき連動できない。この制限は緩和する可能性もあるが、一旦コレで。
            UseAsBlinkEffectSupported = _item.FileId.EndsWith(AccessoryItemSetting.FolderIdSuffixChar);

            _resolutionLimit = _item.ResolutionLimit;

            UpdateShowInvalidBillboardWarning();
        }

        private readonly AccessorySettingModel _model;
        private readonly AccessoryItemSetting _item;

        private bool _isUpdatingByReceivedData;

        public string FileName { get; }
        public AccessoryFile? File { get; }
        public bool IsExpanded { get; set; }
        //3Dモデルはビルボードモード使う必要ない(万が一フラグが立っててもUnity側で無視させる)
        public bool CanSelectBillboardMode =>
            File?.Type == AccessoryType.Png || File?.Type == AccessoryType.NumberedPng;

        public bool CanEditFramePerSecond => File?.Type == AccessoryType.NumberedPng;

        public RProperty<string> Name { get; }
        public RProperty<bool> IsVisible { get; }
        public RProperty<bool> UseBillboardMode { get; }
        public RProperty<int> AttachTarget { get; }

        public RProperty<float> PosX { get; }
        public RProperty<float> PosY { get; }
        public RProperty<float> PosZ { get; }

        public RProperty<float> RotX { get; }
        public RProperty<float> RotY { get; }
        public RProperty<float> RotZ { get; }

        public RProperty<float> Scale { get; }

        public RProperty<int> FramePerSecond { get; }

        public ActionCommand ResetCommand { get; }

        public RProperty<bool> ShowInvalidBillboardWarning { get; } = new RProperty<bool>(false);


        private AccessoryImageResolutionLimit _resolutionLimit = AccessoryImageResolutionLimit.None;
        public AccessoryImageResolutionLimit ResolutionLimit
        {
            get => _resolutionLimit;
            set
            {
                if (_resolutionLimit == value)
                {
                    return;
                }

                _resolutionLimit = value;
                RaisePropertyChanged();
                _item.ResolutionLimit = value;
                UpdateItemFromUi();
            }
        }

        public bool UseAsBlinkEffectSupported { get; }
        public RProperty<bool> UseAsBlinkEffect { get; }

        private void UpdateShowInvalidBillboardWarning()
        {
            ShowInvalidBillboardWarning.Value =
                (AccessoryAttachTarget)AttachTarget.Value == AccessoryAttachTarget.World &&
                UseBillboardMode.Value;
        }

        //NOTE: Unityのコンポーネントリセットと同じノリで良いはずのため、確認ダイアログは無し。
        //手触りがまずかったらダイアログを挟むか、またはUI側をContextMenu化で「確認してるよ」感を出す
        private void Reset() => _model.RequestReset(_item.FileId);

        private void OnItemUpdated(AccessoryItemSetting item)
        {
            if (item != _item)
            {
                return;
            }

            _isUpdatingByReceivedData = true;

            Name.Value = _item.Name;
            IsVisible.Value = _item.IsVisible;
            UseBillboardMode.Value = _item.UseBillboardMode;
            AttachTarget.Value = (int)_item.AttachTarget;
            PosX.Value = _item.Position.X;
            PosY.Value = _item.Position.Y;
            PosZ.Value = _item.Position.Z;
            RotX.Value = _item.Rotation.X;
            RotY.Value = _item.Rotation.Y;
            RotZ.Value = _item.Rotation.Z;
            Scale.Value = _item.Scale.X;
            FramePerSecond.Value = _item.FramePerSecond;
            ResolutionLimit = _item.ResolutionLimit;
            UseAsBlinkEffect.Value = _item.UseAsBlinkEffect;

            _isUpdatingByReceivedData = false;
        }

        private void UpdateItemFromUi()
        {
            if (!_isUpdatingByReceivedData)
            {
                _model.UpdateItemFromUi(_item);
            }
        }

        public void Dispose()
        {
            _model.ItemUpdated -= OnItemUpdated;
        }
    }
}
