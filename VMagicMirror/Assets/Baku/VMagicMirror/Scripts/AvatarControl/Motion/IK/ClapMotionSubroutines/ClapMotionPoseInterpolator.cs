using System.Collections.Generic;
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
        public HandPoses FirstDistantPoses => _distantPoses[0];
        private HandPoses _centerPoses;
        private readonly List<HandPoses> _distantPoses = new();
        
        public ClapMotionPoseInterpolator(ClapMotionKeyPoseCalculator keyPoseCalculator)
        {
            _keyPoseCalculator = keyPoseCalculator;
        }

        /// <summary>
        /// 開始位置を指定することで、それ以降のキー姿勢を生成して補間可能にする
        /// </summary>
        public void Refresh(HandPoses startPose, bool isAlreadyRunning, int clapCount)
        {
            StartPoses = startPose;
            var basePose = _keyPoseCalculator.GetClapBasePose();
            var (centerPoses, yaw) = _keyPoseCalculator.GetClapCenterPoses(basePose);
            _centerPoses = centerPoses;
            _distantPoses.Clear();

            // 一連の拍手で振りの大きい側を揃える。最大で左右の比率が45:55になる。
            var rightBias = Random.Range(0.06f, 0.1f) * (Random.value < 0.5f ? -1f : 1f);
            var amplitude = 1f;
            for (var i = 0; i < clapCount - 1; i++)
            {
                // 初拍の大きな構えは再生中に再度リクエストされたときには省く。
                var distance = i == 0 && !isAlreadyRunning
                    ? _keyPoseCalculator.LongDistance
                    : _keyPoseCalculator.ShortDistance;
                if (i > 0)
                {
                    amplitude = Mathf.Lerp(amplitude, Random.Range(0.85f, 1.15f), 0.7f);
                }
                _distantPoses.Add(_keyPoseCalculator.GetClapDistantPoses(centerPoses, yaw, distance * amplitude, rightBias));
            }

            // 最終拍の構えと、元のIKに戻るときの姿勢は従来の左右対称のものを使う。
            _distantPoses.Add(_keyPoseCalculator.GetClapDistantPoses(centerPoses, yaw, _keyPoseCalculator.ShortDistance, 0f));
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

        public HandPoses GetClap(int index, float t)
        {
            if (t < ClapApproachRate)
            {
                // 腕を先に動かし、手首は打点の直前で追いつく。
                var approach = t / ClapApproachRate;
                var positionRate = approach * approach;
                var rotationRate = positionRate * approach;
                return InterpolateStroke(_distantPoses[index], _centerPoses, positionRate, rotationRate);
            }
            if (t < ClapStopEndRate)
            {
                return _centerPoses;
            }

            // 反発で手首が先に返り、腕が追いついて次の構えで止まる。
            var release = (t - ClapStopEndRate) / (1f - ClapStopEndRate);
            var wristRelease = release + 0.5f * release * (1f - release);
            // 戻りの終点と次の拍の始点には同じ構えを使う。
            var next = Mathf.Min(index + 1, _distantPoses.Count - 1);
            return InterpolateStroke(
                _centerPoses, _distantPoses[next],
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
