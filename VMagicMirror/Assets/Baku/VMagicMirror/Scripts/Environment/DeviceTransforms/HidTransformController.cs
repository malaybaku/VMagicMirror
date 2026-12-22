using UnityEngine;
using Zenject;

namespace Baku.VMagicMirror
{
    public class HidTransformController : MonoBehaviour
    {
        //NOTE: この辺の基準値はMegumi Baxterさんの表示時にちょうどよくなる値
        [SerializeField] private Vector3 refKeyboardPosition = new Vector3(0, 0.9f, 0.28f);
        [SerializeField] private float refKeyboardScale = 0.5f;

        [SerializeField] private Vector3 refTouchpadPosition = new Vector3(0.225f, 0.98f, 0.25f);
        // パッドはローカルXY平面なので、X回転40度で水平面から50度起きる。
        [SerializeField] private Vector3 refTouchpadRotation = new Vector3(40, 30, 0);
        [SerializeField] private Vector3 refTouchpadScale = new Vector3(0.15f, 0.15f, 1.0f);

        [SerializeField] private Vector3 refMidiPosition = new Vector3(0, 0.85f, 0.3f);
        [SerializeField] private Vector3 refMidiRotation = Vector3.zero;
        [SerializeField] private Vector3 refMidiScale = new Vector3(0.5f, 0.5f, 0.5f);
        
        private KeyboardProvider _keyboard = null;
        private TouchPadProvider _touchPad = null;
        private MidiControllerProvider _midiController = null;
        private ParticleStore _particleStore = null;
        
        private MidiControllerVisibility _midiControllerVisibility = null;

        [Inject]
        public void Initialize(
            IMessageReceiver receiver,
            KeyboardProvider keyboard, 
            TouchPadProvider touchPad,
            PenTabletProvider penTablet,
            MidiControllerProvider midiController, 
            ParticleStore particleStore
            )
        {
            _keyboard = keyboard;
            _touchPad = touchPad;
            _midiController = midiController;
            _particleStore = particleStore;
            //NOTE: 利用頻度が少なそうだから…という理由であえて触ってないが、MidiControllerもKeyboard等と同じくVisibilitViewに書き換えてよい
            _midiControllerVisibility = midiController.GetComponent<MidiControllerVisibility>();

            receiver.AssignCommandHandler(
                VmmCommands.MidiControllerVisibility,
                message => SetMidiVisibility(message.ToBoolean())
                );
        }

        private void Update()
        {
            _particleStore.KeyboardParticleScale = _keyboard.transform.localScale;
            _particleStore.KeyboardParticleRotation = _keyboard.transform.rotation;
            _particleStore.MidiParticleScale = _midiController.transform.localScale;
            _particleStore.MidiParticleRotation = _midiController.transform.rotation;
        }

        /// <summary>
        /// 指定されたパラメータベースを用いてタッチパッドとキーボードの位置を初期化します。
        /// </summary>
        /// <param name="parameters"></param>
        public void SetHidLayoutByParameter(DeviceLayoutAutoAdjustParameters parameters, DeviceLayoutAutoAdjustParameters midiParameters)
        {
            SetKeyboardLayout(parameters);
            SetTouchPadLayout(parameters);
            SetMidiControllerLayout(midiParameters);
            
            void SetKeyboardLayout(DeviceLayoutAutoAdjustParameters p)
            {
                var keyboardTransform = _keyboard.transform;

                keyboardTransform.localRotation = _keyboard.InitialRotation;
                keyboardTransform.localPosition = new Vector3(
                    refKeyboardPosition.x * p.ArmLengthFactor,
                    refKeyboardPosition.y * p.HeightFactor,
                    refKeyboardPosition.z * p.ArmLengthFactor
                );
                keyboardTransform.localScale = Vector3.one * (refKeyboardScale * p.ArmLengthFactor);
            }

            void SetTouchPadLayout(DeviceLayoutAutoAdjustParameters p)
            {
                var touchpadTransform = _touchPad.transform;
            
                touchpadTransform.localRotation = Quaternion.Euler(refTouchpadRotation);
                touchpadTransform.localPosition = new Vector3(
                    refTouchpadPosition.x * p.ArmLengthFactor,
                    refTouchpadPosition.y * p.HeightFactor,
                    refTouchpadPosition.z * p.ArmLengthFactor
                );
                touchpadTransform.localScale = new Vector3(
                    refTouchpadScale.x * p.ArmLengthFactor,
                    refTouchpadScale.y * p.ArmLengthFactor,
                    1.0f
                );
            }

            void SetMidiControllerLayout(DeviceLayoutAutoAdjustParameters p)
            {
                var midiTransform = _midiController.transform;

                midiTransform.localRotation = Quaternion.Euler(refMidiRotation);
                midiTransform.localPosition = new Vector3(
                    refMidiPosition.x * p.ArmLengthFactor,
                    refMidiPosition.y * p.HeightFactor,
                    refMidiPosition.z * p.ArmLengthFactor
                );
                midiTransform.localScale = p.ArmLengthFactor * refMidiScale;
            }
        }

        private void SetMidiVisibility(bool v)
            => _midiControllerVisibility.SetVisibility(v);
    }
}

