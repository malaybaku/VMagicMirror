using System;
using Baku.VMagicMirror.IpcMessage;
using UnityEngine;

namespace Baku.VMagicMirror
{
    public class SettingAutoAdjuster
    {
        //基準長はMegumi Baxterさんの体型。(https://hub.vroid.com/characters/9003440353945198963/models/7418874241157618732)
        //他クラスから使いたくなったら随時publicにしてよい

        //UpperArm to Hand
        public const float ReferenceArmLength = 0.378f;
        private const float ReferenceChestHeight = 0.89008f;
        private const float ReferenceSpineHeight = 0.78448f;

        public SettingAutoAdjuster(
            IVRMLoadable vrmLoadable,
            IMessageReceiver receiver,
            IMessageDispatcher dispatcher, 
            Camera mainCam
            )
        {
            _mainCam = mainCam.transform;
            _dispatcher = dispatcher;
            
            receiver.AssignCommandHandler(
                VmmCommands.RequestAutoAdjust,
                _ => AutoAdjust()
                );

            vrmLoadable.PreVrmLoaded += info =>
            {
                _avatarBones = info.AvatarBones;
                // 握った状態でリセットしてもサイズが変わらないよう、FK適用前に左右を計測する。
                var left = MeasureHand(_avatarBones.LeftHand, _avatarBones.LeftMiddleIntermediate,
                    _avatarBones.LeftMiddleDistal, _avatarBones.LeftIndexProximal, _avatarBones.LeftLittleProximal);
                var right = MeasureHand(_avatarBones.RightHand, _avatarBones.RightMiddleIntermediate,
                    _avatarBones.RightMiddleDistal, _avatarBones.RightIndexProximal, _avatarBones.RightLittleProximal);
                _gamepadSizeFactor = (left + right) * 0.5f ?? left ?? right;
                _hasModel = true;
            };
            vrmLoadable.VrmDisposing += () =>
            {
                _hasModel = false;
                _avatarBones = null;
            };
        }
        
        private readonly IMessageDispatcher _dispatcher;
        private readonly Transform _mainCam;

        private bool _hasModel;
        private VRMAvatarBones _avatarBones;
        private float? _gamepadSizeFactor;

        private static float? MeasureHand(Transform wrist, Transform middle, Transform distal, Transform index, Transform little)
        {
            if (wrist == null || middle == null || distal == null) return null;
            var pad = distal.position + (distal.position - middle.position) * 0.65f;
            var width = index != null && little != null ? Vector3.Distance(index.position, little.position) : 0f;
            return DeviceLayoutAutoAdjustParameters.HandSizeFactor(Vector3.Distance(wrist.position, pad), width);
        }

        /// <summary>
        /// VRMがロード済みの状態で呼び出すと、
        /// キーボード、マウス用のレイアウトパラメータと、ゲームパッド用のレイアウトパラメータを計算します。
        /// VRMがロードされていない場合はnullを返します。
        /// </summary>
        /// <returns></returns>
        public DeviceLayoutAutoAdjustParameters GetDeviceLayoutParameters(bool useLeftArm = false)
        {
            if (!_hasModel)
            {
                return null;
            }
            
            var result = new DeviceLayoutAutoAdjustParameters();

            var chest = _avatarBones.Chest;
            result.HeightFactor = 
                (chest != null) ? 
                    chest.position.y / ReferenceChestHeight :
                    _avatarBones.Spine.position.y / ReferenceSpineHeight;
            
            var upperArm = (useLeftArm ? _avatarBones.LeftUpperArm : _avatarBones.RightUpperArm).position;
            var lowerArm = (useLeftArm ? _avatarBones.LeftLowerArm : _avatarBones.RightLowerArm).position;
            var wrist = (useLeftArm ? _avatarBones.LeftHand : _avatarBones.RightHand).position;
            var armLength = Vector3.Distance(upperArm, lowerArm) + Vector3.Distance(lowerArm, wrist);
            result.ArmLengthFactor = armLength / ReferenceArmLength;
            result.GamepadSizeFactor = _gamepadSizeFactor ?? result.ArmLengthFactor;

            return result;
        }
    
        private void AutoAdjust()
        {
            if (!_hasModel)
            {
                return;
            }

            try
            {
                AdjustCameraPosition(_avatarBones);
                
                //デバイスレイアウト調整: これは別途調整が終わるとメッセージが飛ぶ
                _dispatcher.ReceiveCommand(new ReceivedCommand(
                    MessageSerializer.None((ushort) VmmCommands.ResetDeviceLayout)
                    ));
            }
            catch(Exception ex)
            {
                LogOutput.Instance.Write(ex);
            }
        }
        
        private void AdjustCameraPosition(VRMAvatarBones avatarBones)
        {
            var head = avatarBones.Head;
            _mainCam.GetComponent<CameraTransformController>().CancelPendingMotion();
            _mainCam.position = new Vector3(0, head.position.y, 1.3f);
            _mainCam.rotation = Quaternion.Euler(0, 180, 0);
        }
    }
}

