using Baku.VMagicMirrorConfig.View;
using System;
using System.IO;
using System.Windows;

namespace Baku.VMagicMirrorConfig.ViewModel
{
    public class MainWindowViewModel : ViewModelBase, IWindowViewModel
    {
        private readonly RootSettingModel _settingModel;

        private readonly SaveFileManager _saveFileManager;
        private readonly MessageIo _messageIo;        
        private readonly AvatarLoader _avatarLoader;
        private readonly AppQuitSetting _appQuitSetting;
        private readonly RuntimeHelper _runtimeHelper;
        private bool _isDisposed = false;

        public MainWindowViewModel()
        {
            _settingModel = ModelResolver.Instance.Resolve<RootSettingModel>();
            _saveFileManager = ModelResolver.Instance.Resolve<SaveFileManager>();
            _messageIo = ModelResolver.Instance.Resolve<MessageIo>();
            _appQuitSetting = ModelResolver.Instance.Resolve<AppQuitSetting>();
            _avatarLoader = ModelResolver.Instance.Resolve<AvatarLoader>();
            _runtimeHelper = ModelResolver.Instance.Resolve<RuntimeHelper>();

            if (IsInDesignMode)
            {
                ShowVmcpTab = new RProperty<bool>(true);
            }
            else
            {
                ShowVmcpTab = ModelResolver.Instance.Resolve<PreferenceSettingModel>().ShowVMCPTabOnControlPanel;
                ShowGuideOnStartup = !File.Exists(SpecialFilePath.PreferenceFilePath);
            }
        }

        public RProperty<bool> ShowVmcpTab { get; }
        public RProperty<bool> IsLocalModelLoading => _avatarLoader.IsLocalModelLoading;
        public RProperty<string> LocalModelLoadMessage => _avatarLoader.LocalModelLoadMessage;

        internal bool ShowGuideOnStartup { get; }
        public event Action? StartupCompleted;

        public async void Initialize()
        {
            if (IsInDesignMode)
            {
                return;
            }

            var startupEndNotified = false;
            try
            {
                _messageIo.Start();
                LanguageSelector.Instance.Initialize(_messageIo.Sender);

                _saveFileManager.LoadAutoSave();
                _settingModel.InitializeLanguageIfNeeded();

                //NOTE: 以下は他のモデルクラスでやるほうが良いのでは…？
                _settingModel.Automation.LoadSettingFileRequested += v =>
                    Application.Current.Dispatcher.BeginInvoke(new Action(
                        () => _saveFileManager.LoadSetting(v.Index, v.LoadCharacter, v.LoadNonCharacter, true))
                        );

                await ModelResolver.Instance.Resolve<DeviceListSource>().InitializeDeviceNamesAsync();
                await ModelResolver.Instance.Resolve<ImageQualitySetting>().InitializeQualitySelectionsAsync();
                await ModelResolver.Instance.Resolve<CustomMotionList>().InitializeCustomMotionClipNamesAsync();
                _runtimeHelper.Start();
                ModelResolver.Instance.Resolve<HotKeySetter>().Initialize();
                ModelResolver.Instance.Resolve<BuddySettingModel>().Load();
                ModelResolver.Instance.Resolve<GameInputSettingModel>().InitializeAsync();

                if (_settingModel.AutoLoadLastLoadedVrm.Value && !string.IsNullOrEmpty(_settingModel.LastVrmLoadFilePath))
                {
                    _avatarLoader.LoadLastLoadedLocalVrm();                    
                }
                else if (_settingModel.AutoLoadLastLoadedVrm.Value && !string.IsNullOrEmpty(_settingModel.LastLoadedEmbeddedAvatarId))
                {
                    _avatarLoader.LoadEmbeddedAvatar(_settingModel.LastLoadedEmbeddedAvatarId);
                }
                else if (_settingModel.AutoLoadLastLoadedVrm.Value && !string.IsNullOrEmpty(_settingModel.LastLoadedVRoidModelId))
                {
                    _runtimeHelper.SendStartupEnded();
                    startupEndNotified = true;
                    _avatarLoader.LoadSavedVRoidModelAsync(_settingModel.LastLoadedVRoidModelId, true);
                }

                //NOTE: この処理もメッセージの授受があるが終了まで待たない(そんなにクリティカルではないので)
                _settingModel.Accessory.RefreshIfFirstStart();

                if (!startupEndNotified)
                {
                    _runtimeHelper.SendStartupEnded();
                    startupEndNotified = true;
                }

                //NOTE: このへんはとりわけ起動直後に1回だけ呼びたい処理であることに注意
                ModelResolver.Instance.Resolve<ExternalTrackerSettingModel>().RefreshConnectionIfPossible();
                if (!ShowGuideOnStartup)
                {
                    await new UpdateChecker().RunAsync(true);
                }
            }
            catch (Exception ex)
            {
                LogOutput.Instance.Write(ex);
            }
            finally
            {
                //例外時にUnityの暗転開けしてないと渋いので、なるべく外すのを試みる
                if (!startupEndNotified)
                {
                    _runtimeHelper.SendStartupEnded();
                }
                if (!_isDisposed) StartupCompleted?.Invoke();
            }
        }

        public void Dispose()
        {
            if (_isDisposed)
            {
                return;
            }

            _isDisposed = true;

            if (!_appQuitSetting.SkipAutoSaveAndRestart)
            {
                _saveFileManager.SaveAsAutoSave();
                ModelResolver.Instance.Resolve<PreferenceFileManager>().Save();
                LogOutput.Instance.Write("AutoSave Completed.");
            }
            _settingModel.Automation.Dispose();
            _avatarLoader.StopLoadStatus();
            _messageIo.Dispose();
            _runtimeHelper.Dispose();
            LargePointerController.Instance.Close();
            ModelResolver.Instance.Resolve<DeviceListSource>().Dispose();
            ModelResolver.Instance.Resolve<GameInputSettingModel>().SaveSettingToDefaultFile();
            ModelResolver.Instance.Resolve<BuddySettingModel>().SaveBuddySettings();

            //UX的には再起動を意味する
            if (_appQuitSetting.SkipAutoSaveAndRestart)
            {
                UnityAppStarter.StartUnityApp();
            }
        }
    }

    public interface IWindowViewModel : IDisposable
    {
        void Initialize();
    }
}
