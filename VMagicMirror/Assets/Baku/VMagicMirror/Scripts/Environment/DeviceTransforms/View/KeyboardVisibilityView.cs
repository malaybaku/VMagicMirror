using Deform;
using UnityEngine;

namespace Baku.VMagicMirror
{
    /// <summary>
    /// キーボードの見える/見えないの制御。
    /// 普通のMagnetDeformerベースの処理に加えて、プレゼン/ペンタブモードでは利き手側のキーを非表示にする処理もサポートしている
    /// </summary>
    public class KeyboardVisibilityView : DeviceVisibilityBase
    {
        [SerializeField] private MeshRenderer rightHandMeshRenderer = null;
        [SerializeField] private MagnetDeformer rightHandMeshMagnetDeformer = null;

        private KeyboardUsage _usage;
        private bool _renderersEnabled = true;

        protected override void OnRendererEnableUpdated(bool enable)
        {
            _renderersEnabled = enable;
            UpdateRenderers();
        }

        protected override void OnSetMagnetDeformerValue(float v)
        {
            rightHandMeshMagnetDeformer.Factor = v;
        }

        public void SetUsage(KeyboardUsage usage)
        {
            _usage = usage;
            UpdateRenderers();
        }

        private void UpdateRenderers()
        {
            // 左半分はルートにあるので、左右いずれも GameObject 自体は有効にしておく。
            MainRenderer.enabled = _renderersEnabled && _usage.Includes(true);
            rightHandMeshRenderer.enabled = _renderersEnabled && _usage.Includes(false);
        }
    }
}

