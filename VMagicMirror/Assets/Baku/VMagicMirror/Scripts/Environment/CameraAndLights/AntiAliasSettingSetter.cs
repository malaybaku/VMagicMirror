using R3;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Zenject;

namespace Baku.VMagicMirror
{
    public class AntiAliasSettingSetter : PresenterBase
    {
        private readonly Camera _mainCamera;
        private readonly IMessageReceiver _receiver;
        private UniversalAdditionalCameraData _additionalCameraData;
        
        private readonly ReactiveProperty<int> _msaaSamples = new(1);
        public ReadOnlyReactiveProperty<int> MsaaSamples => _msaaSamples;

        [Inject]
        public AntiAliasSettingSetter(Camera mainCamera, IMessageReceiver receiver)
        {
            _mainCamera = mainCamera;
            _receiver = receiver;
        }

        public override void Initialize()
        {
            _additionalCameraData = _mainCamera.GetUniversalAdditionalCameraData();
            _receiver.AssignCommandHandler(
                VmmCommands.SetAntiAliasStyle, 
                command => SetAntiAliasStyle(command.ToInt())
                );
        }
        
        // Play Mode で検証した値を編集時のアセットに残さない。
        private UniversalRenderPipelineAsset _activeAsset;
        private int _originalSamples;

        public override void Dispose()
        {
            if (_activeAsset != null) _activeAsset.msaaSampleCount = _originalSamples;
            base.Dispose();
        }

        // 画質変更で URP Asset が入れ替わった場合にも呼ぶ。
        public void ApplyMsaa()
        {
            var asset = (UniversalRenderPipelineAsset)QualitySettings.renderPipeline;
            if (_activeAsset != asset)
            {
                if (_activeAsset != null) _activeAsset.msaaSampleCount = _originalSamples;
                _activeAsset = asset;
                _originalSamples = asset.msaaSampleCount;
            }

            var samples = _msaaSamples.Value;
            asset.msaaSampleCount = samples;
            if (Mathf.Max(1, QualitySettings.antiAliasing) != samples)
            {
                QualitySettings.antiAliasing = samples == 1 ? 0 : samples;
            }
        }

        private void SetAntiAliasStyle(int value)
        {
            if (value < 0 || value > (int)AntiAliasStyles.VeryHigh)
            {
                return;
            }

            var style = (AntiAliasStyles)value;

            // Very High のみ SMAA の代わりに MSAA 4x を使う。
            _msaaSamples.Value = style == AntiAliasStyles.VeryHigh ? 4 : 1;
            ApplyMsaa();

            _additionalCameraData.antialiasing = style is AntiAliasStyles.None or AntiAliasStyles.VeryHigh
                ? AntialiasingMode.None
                : AntialiasingMode.SubpixelMorphologicalAntiAliasing;

            _additionalCameraData.antialiasingQuality = style switch
            {
                AntiAliasStyles.High => AntialiasingQuality.High,
                AntiAliasStyles.Mid => AntialiasingQuality.Medium,
                _ => AntialiasingQuality.Low
            };
        }
    }

    public enum AntiAliasStyles
    {
        None = 0,
        Low = 1,
        Mid = 2,
        High = 3,
        VeryHigh = 4,
    }
}
