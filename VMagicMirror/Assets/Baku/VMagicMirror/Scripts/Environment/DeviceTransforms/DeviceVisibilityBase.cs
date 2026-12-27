using Deform;
using DG.Tweening;
using UnityEngine;

namespace Baku.VMagicMirror
{
    [RequireComponent(typeof(Renderer))]
    [RequireComponent(typeof(MagnetDeformer))]
    public abstract class DeviceVisibilityBase : MonoBehaviour
    {
        private DeformableCounter _deformableCounter;

        private MagnetDeformer _deformer = null;
        private Renderer _renderer = null;
        public bool IsVisible { get; private set; }

        /// <summary>
        /// <see cref="Setup"/>以降で参照可能な、メインのレンダラーを取得します。
        /// </summary>
        protected Renderer MainRenderer => _renderer;

        public void Setup(DeformableCounter deformableCounter)
        {
            _deformableCounter = deformableCounter;
            _deformer = GetComponent<MagnetDeformer>();
            _renderer = GetComponentInChildren<Renderer>();
            // 最初の描画から左右のキーなどの子メッシュも含めて隠す。
            SetVisibility(false, immediate: true);
        }
        
        /// <summary>
        /// メインのRendererの有効/無効を書き換えたときに呼び出します。サブのメッシュのvisibilityを変えたりするのに使えます。
        /// </summary>
        /// <param name="enable"></param>
        protected virtual void OnRendererEnableUpdated(bool enable)
        {
        }

        /// <summary>
        /// Deformerの値をDOTweenで更新しているとき呼ばれます。0-1の範囲の値で、0は表示、1は非表示です。
        /// </summary>
        /// <param name="v"></param>
        protected virtual void OnSetMagnetDeformerValue(float v)
        {
        }

        private void SetRendererEnabled(bool enabled)
        {
            _renderer.enabled = enabled;
            OnRendererEnableUpdated(enabled);
        }

        private void SetFactor(float value)
        {
            _deformer.Factor = value;
            OnSetMagnetDeformerValue(value);
        }

        public void SetVisibility(bool visible, bool immediate = false)
        {
            if (!immediate && IsVisible == visible) return;
            IsVisible = visible;
            var factor = visible ? 0f : 1f;
            if (immediate)
            {
                SetRendererEnabled(visible);
                SetFactor(factor);
                return;
            }

            DOTween
                .To(() => _deformer.Factor, SetFactor, factor, 0.5f)
                .SetEase(Ease.OutCubic)
                .OnStart(() =>
                {
                    _deformableCounter.Increment();
                    if (visible)
                    {
                        SetRendererEnabled(true);
                    }
                })
                .OnComplete(() =>
                {
                    _deformableCounter.Decrement();
                    SetRendererEnabled(IsVisible);
                });
        }
    }
}
