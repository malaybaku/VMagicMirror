using R3;

namespace Baku.VMagicMirror
{
    //TODO: ParticleStoreの
    public class ParticleControlReceiver
    {
        private const int InvalidTypingEffectIndex = ParticleStore.InvalidTypingEffectIndex;

        public ParticleControlReceiver(IMessageReceiver receiver, ParticleStore particleStore, DeviceVisibilityRepository visibility)
        {
            _particleStore = particleStore;
            _visibility = visibility;
            Observable.Merge(
                    visibility.HidVisible.AsUnitObservable(),
                    visibility.MidiControllerVisible.AsUnitWithoutLatest(),
                    visibility.GamepadVisible.AsUnitWithoutLatest())
                .Subscribe(_ => UpdateParticleIndex())
                .AddTo(particleStore);
            receiver.AssignCommandHandler(
                VmmCommands.SetKeyboardTypingEffectType,
                message => SetParticleType(message.ToInt())
                );
            receiver.AssignCommandHandler(
                VmmCommands.SetGamepadMotionMode, v =>
                {
                    _gamepadMotionMode = (GamepadMotionModes) v.ToInt();
                    UpdateParticleIndex();
                });
        }

        private readonly ParticleStore _particleStore;
        private readonly DeviceVisibilityRepository _visibility;

        private int _selectedIndex = -1;
        private GamepadMotionModes _gamepadMotionMode = GamepadMotionModes.Gamepad;
        
        private void SetParticleType(int typeIndex)
        {
            _selectedIndex = typeIndex;
            UpdateParticleIndex();
        }

        private void UpdateParticleIndex()
        {
            _particleStore.SetParticleIndex(
                _visibility.HidVisible.CurrentValue ? _selectedIndex : InvalidTypingEffectIndex,
                _visibility.MidiControllerVisible.CurrentValue ? _selectedIndex : InvalidTypingEffectIndex,
                _visibility.GamepadVisible.CurrentValue && _gamepadMotionMode == GamepadMotionModes.ArcadeStick
                    ? _selectedIndex
                    : InvalidTypingEffectIndex
                );
        }

    }
}
