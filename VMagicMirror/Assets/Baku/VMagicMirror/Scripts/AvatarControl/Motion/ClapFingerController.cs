using Baku.VMagicMirror.IK;
using UnityEngine;

namespace Baku.VMagicMirror
{
    public class ClapFingerController
    {
        private readonly FingerController _fingerController;

        public ClapFingerController(FingerController fingerController)
        {
            _fingerController = fingerController;
        }

        public void Enable()
        {
            _fingerController.Hold(FingerConsts.RightThumb, 0);
            _fingerController.Hold(FingerConsts.LeftThumb, 0);
            UpdatePose(0f);
        }

        public void UpdatePose(float rate)
        {
            // FingerController側の補間を見越して、打点より早めに指を曲げ、次の構えまでに伸ばす。
            const float prepareEnd = ClapMotionPoseInterpolator.ClapApproachRate * 0.5f;
            var curl = rate < prepareEnd
                ? Mathf.SmoothStep(0f, 1f, rate / prepareEnd)
                : Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(ClapMotionPoseInterpolator.ClapStopEndRate, 0.85f, rate));

            // 構えでは右手の小指側ほど大きく伸ばし、打点では4本の曲げ角度を揃える。
            _fingerController.Hold(FingerConsts.RightIndex, Mathf.Lerp(9f, 18f, curl));
            _fingerController.Hold(FingerConsts.RightMiddle, Mathf.Lerp(7f, 18f, curl));
            _fingerController.Hold(FingerConsts.RightRing, Mathf.Lerp(5f, 18f, curl));
            _fingerController.Hold(FingerConsts.RightLittle, Mathf.Lerp(3f, 18f, curl));

            _fingerController.Hold(FingerConsts.LeftIndex, Mathf.Lerp(8f, 12f, curl));
            _fingerController.Hold(FingerConsts.LeftMiddle, Mathf.Lerp(9f, 13f, curl));
            _fingerController.Hold(FingerConsts.LeftRing, Mathf.Lerp(9f, 15f, curl));
            _fingerController.Hold(FingerConsts.LeftLittle, Mathf.Lerp(10f, 16f, curl));
        }

        /// <summary> IKが拍手のステートではなくなるときに呼ぶことで、指の状態を元に戻します。 </summary>
        public void Release()
        {
            _fingerController.Release(FingerConsts.RightThumb);
            _fingerController.Release(FingerConsts.RightIndex);
            _fingerController.Release(FingerConsts.RightMiddle);
            _fingerController.Release(FingerConsts.RightRing);
            _fingerController.Release(FingerConsts.RightLittle);

            _fingerController.Release(FingerConsts.LeftThumb);
            _fingerController.Release(FingerConsts.LeftIndex);
            _fingerController.Release(FingerConsts.LeftMiddle);
            _fingerController.Release(FingerConsts.LeftRing);
            _fingerController.Release(FingerConsts.LeftLittle);
        }
    }
}
