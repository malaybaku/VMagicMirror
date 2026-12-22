using UnityEngine;

namespace Baku.VMagicMirror.IK
{
    // 両手で待機時間を共有する。打鍵を再開した手だけホームへの補間を解除し、
    // 反対の手は最後に打ったキーまで引き戻さず、その場で静止させる。
    public sealed class TypingIdleMotion
    {
        private const float IdleDelay = 2.5f;
        private const float HomeDuration = 1f;
        private const float FadeOutDuration = 0.5f;
        private const float SlowdownStart = 3f;
        private const float SlowdownEnd = 4f;
        private const float SlowSpeed = 0.4f;

        private float _wait = IdleDelay;
        private float _leftHome;
        private float _rightHome;
        private float _motionTime;
        private float _noiseTime;
        private float _amplitude = 1f;

        public void Update(float deltaTime, bool leftTyping, bool rightTyping, bool lowering)
        {
            if (leftTyping) _leftHome = 0f;
            if (rightTyping) _rightHome = 0f;
            if (leftTyping || rightTyping || lowering)
            {
                _wait = IdleDelay;
                _motionTime = 0f;
                if (lowering) _amplitude = Mathf.Max(0f, _amplitude - deltaTime / FadeOutDuration);
                return;
            }

            var step = Mathf.Max(0f, deltaTime - _wait);
            _wait = Mathf.Max(0f, _wait - deltaTime);
            // 再開時も軌道は途切れさせず、揺らぎの再生速度だけを等速から徐々に落とす。
            var t = Mathf.InverseLerp(SlowdownStart, SlowdownEnd, _motionTime + step * 0.5f);
            _noiseTime += step * Mathf.SmoothStep(1f, SlowSpeed, t);
            _motionTime += step;
            _leftHome = Mathf.Min(1f, _leftHome + step / HomeDuration);
            _rightHome = Mathf.Min(1f, _rightHome + step / HomeDuration);
            _amplitude = Mathf.Min(1f, _amplitude + step / HomeDuration);
        }

        public float HomeWeight(bool left) => Mathf.SmoothStep(0f, 1f, left ? _leftHome : _rightHome);

        // キーボード座標系、標準体格でのメートル値。外寄りほど凹面が高くなる分も浮かせる。
        public Vector3 LocalOffset(bool left)
        {
            var weight = HomeWeight(left) * Mathf.SmoothStep(0f, 1f, _amplitude);
            if (weight <= 0f) return Vector3.zero;
            var seed = left ? 1.3f : 7.6f;
            // ノイズが中央付近に偏っても、待機中にキー1～2個分ほど動くようにする。
            var outward = Mathf.SmoothStep(0.002f, 0.034f, Mathf.PerlinNoise(_noiseTime * 0.43f, seed));
            var lift = Mathf.SmoothStep(0.002f, 0.017f, Mathf.PerlinNoise(_noiseTime * 0.32f, seed + 3f));
            return new Vector3(left ? -outward : outward, Mathf.Max(lift, outward * 0.5f), 0f) * weight;
        }
    }
}
