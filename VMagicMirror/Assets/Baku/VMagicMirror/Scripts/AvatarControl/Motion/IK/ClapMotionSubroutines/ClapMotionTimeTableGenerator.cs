using System.Collections.Generic;
using Baku.VMagicMirror.IK.Utils;
using UnityEngine;

namespace Baku.VMagicMirror.IK
{
    public class ClapMotionTimeTableGenerator
    {
        public const int EntryIndex = -1;

        private const float HeadHeightToHandRaiseSpeedFactor = 0.7f;
        private const float ClapDuration = 0.4f;
        private const float DurationVariation = 0.035f;

        private const float EndWait = 0.2f;
        private const float LastClapOpenMotionSlowFactor = 1.7f;
        private const float LastClapOpenStateQuitFactor = 0.5f;

        private readonly List<float> _clapStartTimes = new();
        private float _lastClapDuration;

        public float HeadHeight { get; set; } = 1f;

        /// <summary> ステートを抜けた後の戻しも含むモーション全体の時間 </summary>
        public float TotalDuration { get; private set; }

        /// <summary> 拍手以外のステートに遷移し始めてよい時間 </summary>
        public float MotionStateDuration { get; private set; }

        /// <summary> 最初に手を上げて、やや離れた位置に構えるまでの所要時間 </summary>
        public float FirstEntryDuration { get; private set; }

        public void Calculate(HandPoses start, HandPoses first, int clapCount, float motionScale)
        {
            var leftDiff = Vector3.Distance(start.Left.Position, first.Left.Position);
            var rightDiff = Vector3.Distance(start.Right.Position, first.Right.Position);
            FirstEntryDuration = Mathf.Max(leftDiff, rightDiff) / (HeadHeight * HeadHeightToHandRaiseSpeedFactor);

            // 再生開始時に全ての拍の時刻を決め、Word to Motion に返す時間と実際の再生を揃える。
            _clapStartTimes.Clear();
            var time = FirstEntryDuration;
            var baseDuration = ClapDuration * motionScale;
            for (var i = 0; i < clapCount - 1; i++)
            {
                _clapStartTimes.Add(time);
                // 初拍から2拍かけて加速し、最後の打点に向かって再び間を広げる。
                var beatsFromEdge = Mathf.Min(i, clapCount - 2 - i);
                var durationScale = Mathf.Lerp(1.1f, 0.95f, beatsFromEdge / 2f);
                time += baseDuration * (durationScale + Random.Range(-DurationVariation, DurationVariation));
            }

            // 最終拍は従来通り、少し静止してからゆっくり手を開き、途中でステートを抜ける。
            _clapStartTimes.Add(time);
            _lastClapDuration = baseDuration;
            var approachTime = baseDuration * ClapMotionPoseInterpolator.ClapApproachRate;
            var remainingTime = baseDuration - approachTime;
            MotionStateDuration = time + approachTime + EndWait + remainingTime * LastClapOpenStateQuitFactor;
            TotalDuration = time + approachTime + EndWait + remainingTime * LastClapOpenMotionSlowFactor;
        }

        /// <summary> 構え中は EntryIndex、以降は0始まりの拍番号と、その拍の進行率を返す。 </summary>
        public (int index, float rate) GetClapIndexAndRate(float t)
        {
            if (t < FirstEntryDuration)
            {
                return (EntryIndex, t / FirstEntryDuration);
            }

            for (var i = 0; i < _clapStartTimes.Count - 1; i++)
            {
                var end = _clapStartTimes[i + 1];
                if (t < end)
                {
                    return (i, Mathf.InverseLerp(_clapStartTimes[i], end, t));
                }
            }

            var last = _clapStartTimes.Count - 1;
            var localTime = t - _clapStartTimes[last];
            const float contact = ClapMotionPoseInterpolator.ClapApproachRate;
            var approachTime = _lastClapDuration * contact;
            if (localTime < approachTime)
            {
                return (last, localTime / _lastClapDuration);
            }

            var releaseTime = Mathf.Max(0f, localTime - approachTime - EndWait);
            var rate = contact + releaseTime / (LastClapOpenMotionSlowFactor * _lastClapDuration);
            return (last, Mathf.Clamp01(rate));
        }
    }
}
