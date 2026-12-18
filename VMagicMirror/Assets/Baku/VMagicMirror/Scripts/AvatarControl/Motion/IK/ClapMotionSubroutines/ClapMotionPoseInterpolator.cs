using Baku.VMagicMirror.IK.Utils;
using UnityEngine;

namespace Baku.VMagicMirror.IK
{
    /// <summary>
    /// 拍手モーションで、計算されたキーになるポーズどうしの姿勢の補間を行う。
    /// </summary>
    public class ClapMotionPoseInterpolator
    {
        public const float ClapApproachRate = 0.3f;
        public const float ClapStopEndRate = 0.4f;

        private readonly ClapMotionKeyPoseCalculator _keyPoseCalculator;

        //遷移順: 
        //  start -> firstDistant -> center -> distant -> center -> distant -> ...
        public HandPoses StartPoses { get; private set; }
        public HandPoses FirstDistantPoses { get; private set; }
        private HandPoses _centerPoses;
        private HandPoses _distantPoses;
        
        public ClapMotionPoseInterpolator(ClapMotionKeyPoseCalculator keyPoseCalculator)
        {
            _keyPoseCalculator = keyPoseCalculator;
        }

        /// <summary>
        /// 開始位置を指定することで、それ以降のキー姿勢を生成して補間可能にする
        /// </summary>
        /// <param name="startPose"></param>
        /// <param name="isAlwaysClapping"></param>
        public void Refresh(HandPoses startPose, bool isAlwaysClapping)
        {
            StartPoses = startPose;
            var basePose = _keyPoseCalculator.GetClapBasePose();
            
            var (centerPoses, yaw) = _keyPoseCalculator.GetClapCenterPoses(basePose);
            _centerPoses = centerPoses;
            _distantPoses = 
                _keyPoseCalculator.GetClapDistantPoses(centerPoses, yaw, _keyPoseCalculator.ShortDistance);

            //すでに拍手中の場合に距離を離しすぎると不自然になるので、
            FirstDistantPoses = isAlwaysClapping
                ? _distantPoses
                : _keyPoseCalculator.GetClapDistantPoses(centerPoses, yaw, _keyPoseCalculator.LongDistance);
        }

        //拍手の動作スタートから、1回目の拍手の予備動作の位置に手を持っていくまでの補間
        public HandPoses GetEntryPose(float t)
        {
            //NOTE: 直線的な補間処理でいいか、というのはあるが一旦気にしない。必要な場合、何か2次ベジエとかで頑張りましょう
            var rate = DefaultEase(t);
            var from = StartPoses;
            var to = FirstDistantPoses;
            return HandPoses.Lerp(from, to, rate);
        }

        // 初拍だけ大きく構える。手が合った時点から通常の拍と同じ軌道で戻す。
        public HandPoses GetFirstClap(float t) => GetClap(t, FirstDistantPoses);
        public HandPoses GetClap(float t) => GetClap(t, _distantPoses);

        private HandPoses GetClap(float t, HandPoses start)
        {
            if (t < ClapApproachRate)
            {
                // 腕を先に動かし、手首は打点の直前で追いつく。
                var approach = t / ClapApproachRate;
                var positionRate = approach * approach;
                var rotationRate = positionRate * approach;
                return InterpolateStroke(start, _centerPoses, positionRate, rotationRate);
            }
            if (t < ClapStopEndRate)
            {
                return _centerPoses;
            }

            // 反発で手首が先に返り、腕が追いついて次の構えで止まる。
            var release = (t - ClapStopEndRate) / (1f - ClapStopEndRate);
            var wristRelease = release + 0.5f * release * (1f - release);
            return InterpolateStroke(
                _centerPoses, _distantPoses,
                Mathf.SmoothStep(0f, 1f, release),
                Mathf.SmoothStep(0f, 1f, wristRelease)
            );
        }

        private static HandPoses InterpolateStroke(
            HandPoses from, HandPoses to, float positionRate, float rotationRate)
        {
            // 高さの変化を少し先行させる。閉じるときは低め、開くときは高めの弧を通る。
            var heightRate = positionRate + positionRate * (1f - positionRate);

            HandPose Interpolate(HandPose start, HandPose end)
            {
                var position = Vector3.Lerp(start.Position, end.Position, positionRate);
                position.y = Mathf.Lerp(start.Position.y, end.Position.y, heightRate);
                return new HandPose(position, Quaternion.Slerp(start.Rotation, end.Rotation, rotationRate));
            }

            return new HandPoses(Interpolate(from.Left, to.Left), Interpolate(from.Right, to.Right));
        }

        //0 -> 1と遷移する補間
        private static float DefaultEase(float t) => Mathf.SmoothStep(0f, 1f, t);
    }
}
