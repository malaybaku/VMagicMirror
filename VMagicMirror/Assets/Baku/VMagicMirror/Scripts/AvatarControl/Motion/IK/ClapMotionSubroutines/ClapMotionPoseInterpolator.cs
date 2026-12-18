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

        // 各拍の構え（両手が離れている状態）と打点を再生開始時に決めておく。
        private readonly List<(HandPoses Distant, HandPoses Center)> _beats = new();
        public HandPoses StartPoses { get; private set; }
        public HandPoses FirstDistantPoses => _beats[0].Distant;
        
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
            _beats.Clear();

            // 一連の拍手で振りの大きい側を揃える。最大で左右の比率が45:55になる。
            var rightBias = Random.Range(0.06f, 0.1f) * (Random.value < 0.5f ? -1f : 1f);
            var amplitude = 1f;
            var basePose = _keyPoseCalculator.GetClapBasePose();
            var peakOffset = new Vector3(Random.Range(-0.15f, 0.15f), Random.Range(0.2f, 0.32f), 0f)
                * (_keyPoseCalculator.ShortDistance * _keyPoseCalculator.MotionScale);
            for (var i = 0; i < clapCount; i++)
            {
                // 中盤で少し手を持ち上げ、最終拍で元の位置に戻す。移動は前の拍で手を開く間に行う。
                var progress = Mathf.InverseLerp(0, clapCount - 1, i);
                var offset = peakOffset * Mathf.SmoothStep(0f, 1f, 1f - Mathf.Abs(2f * progress - 1f));
                var pose = new HandPose(basePose.Position + offset, basePose.Rotation);
                var (center, yaw) = _keyPoseCalculator.GetClapCenterPoses(pose);

                // 初拍の大きな構えは再生中に再度リクエストされたときには省く。
                var distance = _keyPoseCalculator.ShortDistance;
                if (i == 0 && !isAlreadyRunning)
                {
                    distance = _keyPoseCalculator.LongDistance;
                }
                else if (i > 0 && i < clapCount - 1)
                {
                    // 前の拍の振り幅を少し引き継ぎ、隣り合う拍の強弱が急に変わらないようにする。
                    amplitude = Mathf.Lerp(amplitude, Random.Range(0.85f, 1.15f), 0.7f);
                    distance *= amplitude;
                }

                // 最終拍の構えと、元のIKに戻るときの姿勢は従来の左右対称のものを使う。
                var bias = i == clapCount - 1 ? 0f : rightBias;
                var distant = _keyPoseCalculator.GetClapDistantPoses(center, yaw, distance, bias);
                _beats.Add((distant, center));
            }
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
            var (distant, center) = _beats[index];
            if (t < ClapApproachRate)
            {
                // 腕を先に動かし、手首は打点の直前で追いつく。
                var approach = t / ClapApproachRate;
                var positionRate = approach * approach;
                var rotationRate = positionRate * approach;
                return InterpolateStroke(distant, center, positionRate, rotationRate);
            }
            if (t < ClapStopEndRate)
            {
                return center;
            }

            // 反発で手首が先に返り、腕が追いついて次の構えで止まる。
            var release = (t - ClapStopEndRate) / (1f - ClapStopEndRate);
            var wristRelease = release + 0.5f * release * (1f - release);
            // 戻りの終点と次の拍の始点には同じ構えを使う。
            var next = Mathf.Min(index + 1, _beats.Count - 1);
            return InterpolateStroke(
                center, _beats[next].Distant,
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
