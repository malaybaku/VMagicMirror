using System.Collections;
using Baku.VMagicMirror.IK.Utils;
using UnityEngine;

namespace Baku.VMagicMirror.IK
{
    public class ClapMotionElbowController
    {
        private const float SupportBaseOffset = 0.215f;
        private const float LeadBaseOffset = 0.2f;

        private readonly ElbowMotionModifier _elbow;
        private readonly MonoBehaviour _coroutineSource;
        private Coroutine _resetCoroutine;
        private Vector2 _startOffset;
        private Vector2 _contactX;
        private Vector2 _baseOffset;

        public ClapMotionElbowController(
            ElbowMotionModifier elbowMotionModifier, MonoBehaviour coroutineSource)
        {
            _elbow = elbowMotionModifier;
            _coroutineSource = coroutineSource;
        }

        // 連続で拍手した場合も、戻し中の肘の位置を引き継ぐ。
        public void Begin(HandPoses firstCenter, bool leftLeads)
        {
            if (_resetCoroutine != null)
            {
                _coroutineSource.StopCoroutine(_resetCoroutine);
                _resetCoroutine = null;
            }
            _startOffset = CurrentOffset;
            _contactX = HandX(firstCenter);
            _baseOffset = leftLeads
                ? new Vector2(-LeadBaseOffset, SupportBaseOffset)
                : new Vector2(-SupportBaseOffset, LeadBaseOffset);
        }

        // 肘の曲げ方向を決めるIKターゲットを、左右それぞれの手の振り幅に応じて動かす。
        private Vector2 TargetOffset(HandPoses poses) =>
            _baseOffset + (HandX(poses) - _contactX) * 0.45f;

        private static Vector2 HandX(HandPoses poses) => new(poses.Left.Position.x, poses.Right.Position.x);

        public void ApplyEntry(HandPoses firstDistant, float rate)
        {
            CurrentOffset = Vector2.Lerp(_startOffset, TargetOffset(firstDistant), Mathf.SmoothStep(0f, 1f, rate));
        }

        public void Follow(HandPoses poses, float deltaTime)
        {
            // 手が打点で急停止しても、肘は少し遅れて追いつく。
            const float followTime = 0.04f;
            CurrentOffset = Vector2.Lerp(CurrentOffset, TargetOffset(poses), 1f - Mathf.Exp(-deltaTime / followTime));
        }

        public void ResetElbowModify(float duration)
        {
            _resetCoroutine = _coroutineSource.StartCoroutine(ResetElbowModifyRoutine(duration));
        }

        private IEnumerator ResetElbowModifyRoutine(float duration)
        {
            var start = CurrentOffset;
            for (var time = 0f; time < duration; time += Time.deltaTime)
            {
                CurrentOffset = start * Mathf.SmoothStep(1f, 0f, time / duration);
                yield return null;
            }
            CurrentOffset = Vector2.zero;
            _resetCoroutine = null;
        }

        private Vector2 CurrentOffset
        {
            get => new(_elbow.LeftElbowPositionOffset.x, _elbow.RightElbowPositionOffset.x);
            set
            {
                _elbow.LeftElbowPositionOffset = Vector3.right * value.x;
                _elbow.RightElbowPositionOffset = Vector3.right * value.y;
            }
        }
    }
}
