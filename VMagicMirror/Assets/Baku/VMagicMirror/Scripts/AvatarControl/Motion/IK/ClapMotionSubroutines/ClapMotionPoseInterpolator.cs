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
        public HandPoses FirstCenterPoses => _beats[0].Center;
        
        public ClapMotionPoseInterpolator(ClapMotionKeyPoseCalculator keyPoseCalculator)
        {
            _keyPoseCalculator = keyPoseCalculator;
        }

        /// <summary>
        /// 開始位置を指定することで、それ以降のキー姿勢を生成して補間可能にする
        /// </summary>
        public void Refresh(HandPoses startPose, bool isAlreadyRunning, int clapCount, bool leftLeads)
        {
            StartPoses = startPose;
            _beats.Clear();

            // 右手を大きく振る。振り幅の比率（左:右）は40:60〜20:80で、最終拍まで揃える。
            var rightBias = Random.Range(0.2f, 0.6f);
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

                var distant = _keyPoseCalculator.GetClapDistantPoses(center, yaw, distance, rightBias);
                // 体の移動を適用する前の構えと打点だけ反転。開始時の実際の手の位置は保つ。
                _beats.Add(leftLeads ? (Mirror(distant), Mirror(center)) : (distant, center));
            }
        }

        private static HandPoses Mirror(HandPoses poses)
        {
            static HandPose Reflect(HandPose pose) =>
                new(MathUtil.MirrorX(pose.Position), MathUtil.MirrorX(pose.Rotation));

            return new HandPoses(Reflect(poses.Right), Reflect(poses.Left));
        }

        //拍手の動作スタートから、1回目の拍手の予備動作の位置に手を持っていくまでの補間
        public HandPoses GetEntryPose(float t)
        {
            var rate = Mathf.SmoothStep(0f, 1f, t);
            HandPose Raise(HandPose from, HandPose to)
            {
                // 手を持ち上げる分だけ前方に弧を描く。連続実行で既に構えている場合はほぼ直線になる。
                var rise = Mathf.Max(0f, to.Position.y - from.Position.y);
                var forward = 0.08f * rise * (4f * rate * (1f - rate));
                var pose = HandPose.Lerp(from, to, rate);
                return new HandPose(pose.Position + Vector3.forward * forward, pose.Rotation);
            }

            return new HandPoses(
                Raise(StartPoses.Left, FirstDistantPoses.Left),
                Raise(StartPoses.Right, FirstDistantPoses.Right)
            );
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
    }
}
