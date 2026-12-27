using System.Linq;
using Deform;
using DG.Tweening;
using R3;
using UnityEngine;
using Zenject;

namespace Baku.VMagicMirror
{
    [RequireComponent(typeof(MagnetDeformer))]
    [RequireComponent(typeof(Renderer))]
    public class MidiControllerVisibility : MonoBehaviour
    {
        [Inject] private DeformableCounter _deformableCounter = null;
        [Inject] private DeviceVisibilityRepository _visibility = null;
        
        private MagnetDeformer _deformer = null;
        private Renderer _renderer = null;
        private bool _latestVisibility = false;
        private Renderer[] _knobRenderers = new Renderer[0];
        
        public bool IsVisible => _latestVisibility;
        
        private void Start()
        {
            _deformer = GetComponent<MagnetDeformer>();
            _renderer = GetComponent<Renderer>();
            var midiController = GetComponent<MidiControllerProvider>();
            _knobRenderers = midiController
                .Knobs
                .Select(k => k.GetComponentInChildren<Renderer>())
                .ToArray();
            foreach (var deformable in midiController
                .Knobs
                .Select(k => k.GetComponentInChildren<Deformable>()))
            {
                // OnEnableで初回の形状が決まるので、ノブは本体のMagnetを登録してから有効にする。
                deformable.AddDeformer(_deformer);
                deformable.enabled = true;
            }
            
            //NOTE: 1フレーム目のRenderの時点でMIDIコンを非表示にするため、直接Rendererを切る
            _renderer.enabled = false;
            foreach (var knob in _knobRenderers)
            {
                knob.enabled = false;
            }
            
            _visibility.MidiControllerVisible.Subscribe(SetVisibility).AddTo(this);
        }

        private void SetVisibility(bool visible)
        {
            if (visible == _latestVisibility) return;
            _latestVisibility = visible;
            DOTween
                .To(
                    () => _deformer.Factor,
                    v => _deformer.Factor = v,
                    visible ? 0.0f : 0.5f,
                    0.5f)
                .SetEase(Ease.OutCubic)
                .OnStart(() =>
                {
                    _deformableCounter.Increment();
                    if (visible)
                    {
                        _renderer.enabled = true;
                        for (int i = 0; i < _knobRenderers.Length; i++)
                        {
                            _knobRenderers[i].enabled = true;
                        }
                    }
                })
                .OnComplete(() =>
                {
                    _renderer.enabled = _latestVisibility;
                    for (int i = 0; i < _knobRenderers.Length; i++)
                    {
                        _knobRenderers[i].enabled = _latestVisibility;
                    }
                    _deformableCounter.Decrement();
                });
        }
    }
}
