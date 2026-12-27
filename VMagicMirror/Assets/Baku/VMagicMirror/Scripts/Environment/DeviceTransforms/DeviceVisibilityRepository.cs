using R3;
using Zenject;

namespace Baku.VMagicMirror
{
    public class DeviceVisibilityRepository : PresenterBase
    {
        private readonly IMessageReceiver _receiver;

        [Inject]
        public DeviceVisibilityRepository(IMessageReceiver receiver)
        {
            _receiver = receiver;
        }

        public override void Initialize()
        {
            _receiver.BindAction(VmmCommands.StartupEnded, () => _startupEnded.Value = true);
            BindVisibility(VmmCommands.HidVisibility, _hidVisible, true);
            BindVisibility(VmmCommands.SetPenVisibility, _penVisible, true);
            BindVisibility(VmmCommands.GamepadVisibility, _gamepadVisible, false);
            BindVisibility(VmmCommands.MidiControllerVisibility, _midiControllerVisible, false);
            _receiver.BindBoolProperty(VmmCommands.EnableDeviceFreeLayout, _enableDeviceFreeLayout);
            _receiver.BindBoolProperty(VmmCommands.HideUnusedDevices, _rawHideUnusedDevices);

            //NOTE: レイアウト編集中は自動でデバイスを隠すと編集に支障が出るので、隠さない方向に寄せる
            _rawHideUnusedDevices.CombineLatest(
                _enableDeviceFreeLayout,
                (hide, freeLayoutEnabled) => (hide && !freeLayoutEnabled)
                )
                .Subscribe(value => _hideUnusedDevices.Value = value)
                .AddTo(this);
        }

        // 表示設定より後に操作モードやレイアウトが届くことがあるため、起動時は設定値だけを保持する。
        private void BindVisibility(VmmCommands command, ReactiveProperty<bool> visible, bool defaultValue)
        {
            var requested = new ReactiveProperty<bool>(defaultValue);
            _receiver.BindBoolProperty(command, requested);
            requested.CombineLatest(_startupEnded, (show, ready) => show && ready)
                .Subscribe(value => visible.Value = value)
                .AddTo(this);
        }

        private readonly ReactiveProperty<bool> _startupEnded = new();
        private readonly ReactiveProperty<bool> _hidVisible = new();
        private readonly ReactiveProperty<bool> _penVisible = new();
        private readonly ReactiveProperty<bool> _gamepadVisible = new();
        private readonly ReactiveProperty<bool> _midiControllerVisible = new();

        private readonly ReactiveProperty<bool> _enableDeviceFreeLayout = new();
        private readonly ReactiveProperty<bool> _rawHideUnusedDevices = new();
        private readonly ReactiveProperty<bool> _hideUnusedDevices = new();
        
        public ReadOnlyReactiveProperty<bool> HidVisible => _hidVisible;
        public ReadOnlyReactiveProperty<bool> PenVisible => _penVisible;
        public ReadOnlyReactiveProperty<bool> GamepadVisible => _gamepadVisible;
        public ReadOnlyReactiveProperty<bool> MidiControllerVisible => _midiControllerVisible;
        public ReadOnlyReactiveProperty<bool> HideUnusedDevices => _hideUnusedDevices;
    }
}
