using R3;
using UnityEngine;
using UniVRM10;
using Zenject;

namespace Baku.VMagicMirror
{
    /// <summary>
    /// VRM10Instance.Runtime.Processの呼び出しタイミングを調整してくれるやつ.
    /// UPMのコードの実行タイミングは勝手に変更できないので…
    /// </summary>
    public class VRM10InstanceUpdater : MonoBehaviour
    {
        private bool _hasModel;
        private bool _warmUpSpringBones;
        private Vrm10Instance _instance;

        private readonly Subject<Unit> _preRuntimeProcessed = new();
        private readonly Subject<Unit> _postRuntimeProcessed = new();
        public Observable<Unit> PostRuntimeProcess => _postRuntimeProcessed;
        public Observable<Unit> PreRuntimeProcess => _preRuntimeProcessed;
        
        [Inject]
        public void Initialize(IVRMLoadable vrmLoadable)
        {
            vrmLoadable.VrmLoaded += info =>
            {
                _instance = info.Instance;
                _warmUpSpringBones = _instance.SpringBone.Springs.Count > 0;
                _hasModel = true;
            };

            vrmLoadable.VrmDisposing += () =>
            {
                _instance = null;
                _warmUpSpringBones = false;
                _hasModel = false;
            };
        }

        private void LateUpdate()
        {
            if (_hasModel)
            {
                _preRuntimeProcessed.OnNext(Unit.Default);
                _instance.Runtime.Process();
                // 通常の揺れもの更新はポーズ転写より先に走るので、初回だけ転写後の姿勢で追加計算する。
                if (_warmUpSpringBones)
                {
                    _warmUpSpringBones = false;
                    UniVrmLoader.WarmUpSpringBones();
                }
                _postRuntimeProcessed.OnNext(Unit.Default);
            }
        }
    }
}
