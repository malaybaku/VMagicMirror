using System;
using System.IO;
using System.Linq;
using System.Threading;
using Baku.VMagicMirror.IK;
using Cysharp.Threading.Tasks;
using UniGLTF.Extensions.VRMC_vrm;
using R3;
using UnityEngine;
using UniVRM10;
using UniVRM10.Migration;
using Zenject;
using Object = UnityEngine.Object;

namespace Baku.VMagicMirror
{
    public enum CurrentModelVersion
    {
        Unloaded,
        Vrm0x,
        Vrm10,
    }

    /// <summary>VRMのロード処理をやるやつで、VRM 0.xとVRM 1.0両方に対応するようなもの</summary>
    public class VRM10LoadController : IVRMLoadable, IInitializable, IDisposable
    {
        public event Action<VrmLoadedInfo> PreVrmLoaded;
        public event Action<VrmLoadedInfo> VrmLoaded; 
        public event Action<VrmLoadedInfo> PostVrmLoaded; 
        public event Action VrmDisposing;
        public event Action LocalVrmLoadEnded;
        
        private readonly EmbeddedAvatarList _embeddedAvatars;
        private readonly IMessageSender _sender;
        private readonly IMessageReceiver _receiver;
        
        //private readonly BuiltInMotionClipData _builtInClip;
        private readonly IKTargetTransforms _ikTargets;
        private readonly VrmLoadProcessBroker _previewBroker;
        private readonly ErrorIndicateSender _errorSender;
        private readonly ErrorInfoFactory _errorInfoFactory;
        private readonly LocomotionSupportedAnimatorControllers _animatorControllers;
        private readonly VRMPreloadDataOverrider _preloadData;

        private readonly CompositeDisposable _disposable = new();
        private readonly CancellationTokenSource _cts = new();

        private Vrm10Instance _instance = null;
        private MouvLoadSource _mouvSource;
        private StartupAvatarLoad _startupLoad;
        
        [Inject]
        public VRM10LoadController(
            IMessageSender sender,
            IMessageReceiver receiver,
            VrmLoadProcessBroker previewBroker,
            IKTargetTransforms ikTargets,
            ErrorIndicateSender errorSender,
            ErrorInfoFactory errorInfoFactory,
            LocomotionSupportedAnimatorControllers animatorControllers,
            VRMPreloadDataOverrider preloadData,
            EmbeddedAvatarList embeddedAvatars
            )
        {
            _embeddedAvatars = embeddedAvatars;
            _sender = sender;
            _receiver = receiver;
            _previewBroker = previewBroker;
            _ikTargets = ikTargets;
            _errorSender = errorSender;
            _errorInfoFactory = errorInfoFactory;
            _animatorControllers = animatorControllers;
            _preloadData = preloadData;
        }

        public void Initialize()
        {
            _receiver.AssignCommandHandler(VmmCommands.StartupEnded, _ => DiscardStartupLoad());
            _receiver.AssignCommandHandler(
                VmmCommands.OpenVrmPreview,
                message =>
                {
                    if (_preloadData.ShouldIgnoreNonPreloadData)
                    {
                        return;
                    }

                    DiscardStartupLoad();
                    LoadModelForPreview(message.GetStringValue()).Forget();
                });
            _receiver.AssignCommandHandler(
                VmmCommands.OpenVrm,
                message =>
                {
                    if (_preloadData.ShouldIgnoreNonPreloadData)
                    {
                        _sender.SendCommand(Message.None(VmmServerCommands.LocalModelLoadEnded));
                        return;
                    }

                    _previewBroker.RequestHide();
                    LoadModelFromFile(message.GetStringValue());
                });
            _receiver.AssignCommandHandler(
                VmmCommands.OpenEmbeddedAvatar,
                message => LoadEmbeddedAvatar(message.GetStringValue()));
            _receiver.AssignCommandHandler(
                VmmCommands.CancelLoadVrm,
                _ => _previewBroker.RequestHide()
            );

            _previewBroker.VRoidModelLoaded
                .Subscribe(v =>
                {
                    // OpenVrm/OpenVrmPreviewと異なり、VRoidのデータはロードまで進んでたら通す(通してしまうほうがリークとかも起きにくいので)
                    OnVrmLoadedFromVRoidHub(v.modelId, v.instance, v.isVrm10);
                })
                .AddTo(_disposable);

            _preloadData.LoadRequested
                .Subscribe(value =>
                {
                    DiscardStartupLoad();
                    LoadModelAsync(preload: value.Data).Forget();
                })
                .AddTo(_disposable);
        }

        public void BeginStartupLoad(DirectSettingFileReader settings)
        {
            if (_preloadData.ShouldIgnoreNonPreloadData || _startupLoad != null) return;

            var path = settings.AutoLoadFilePath;
            if (!string.IsNullOrEmpty(path))
            {
                if (File.Exists(path) && IsSupportedModel(path))
                {
                    LoadModelAsync(path: path, speculative: true).Forget();
                }
            }
            else if (!string.IsNullOrEmpty(settings.AutoLoadEmbeddedAvatarId))
            {
                var entry = _embeddedAvatars.Available.FirstOrDefault(e => e.info.id == settings.AutoLoadEmbeddedAvatarId);
                if (entry != null) LoadModelAsync(embedded: entry, speculative: true).Forget();
            }
        }

        // Open と StartupEnded は同じフレームでも届く。要求に合流した時点で先読みの管理から外す。
        private StartupAvatarLoad TakeStartupLoad()
        {
            var load = _startupLoad;
            _startupLoad = null;
            return load;
        }

        private void DiscardStartupLoad() => TakeStartupLoad()?.Cancel();

        public void Dispose()
        {
            _disposable.Dispose();
            DiscardStartupLoad();
            _cts?.Cancel();
            _cts?.Dispose();
            ReleaseCurrentVrm();
        }

        private static bool IsSupportedModel(string path) => LocalAvatarImport.IsMouv(path) ||
            string.Equals(Path.GetExtension(path), ".vrm", StringComparison.OrdinalIgnoreCase);
        
        private async UniTaskVoid LoadModelForPreview(string path)
        {
            if (!File.Exists(path))
            {
                return;
            }

            if (!IsSupportedModel(path))
            {
                LogOutput.Instance.Write($"unknown file type: {path}");
                return;
            }

            Vrm10Instance instance = null;
            MouvLoadSource source = null;
            try
            {
                source = LocalAvatarImport.IsMouv(path) ? new MouvLoadSource(path) : null;
                var bytes = source != null ? source.Data.VrmBytes : File.ReadAllBytes(path);
                //コールバックが呼ばれて終わり、インスタンスはすぐ捨てる
                instance = await UniVrmLoader.LoadBytesAsync(bytes,
                    canLoadVrm0X: true, // .mouv can also contain the original VRM 0.x binary.
                    controlRigGenerationOption: ControlRigGenerationOption.None,
                    showMeshes: false,
                    materialGenerator: new VmmUrpVrm10MaterialDescriptorGenerator(),
                    vrmMetaInformationCallback: OnMetaDetectedForPreview,
                    ct: _cts.Token
                );
            }
            catch (Exception ex)
            {
                HandleLoadError(ex);
            }
            finally
            {
                if (instance != null)
                {
                    Object.Destroy(instance.gameObject);
                }
                source?.Dispose();
            }
        }

        private void NotifyLoadModelFromFileEnded()
        {
            _sender.SendCommand(Message.None(VmmServerCommands.LocalModelLoadEnded));
            LocalVrmLoadEnded?.Invoke();
        }

        private void LoadModelFromFile(string path)
        {
            if (TakeStartupLoad()?.TryAccept(path, null) == true) return;

            if (!File.Exists(path))
            {
                NotifyLoadModelFromFileEnded();
                return;
            }

            if (!IsSupportedModel(path))
            {
                NotifyLoadModelFromFileEnded();
                LogOutput.Instance.Write($"unknown file type: {path}");
                return;
            }

            LoadModelAsync(path: path).Forget();
        }

        private void LoadEmbeddedAvatar(string id)
        {
            var entry = _embeddedAvatars.Available.FirstOrDefault(e => e.info.id == id);
            var startup = TakeStartupLoad();
            if (_preloadData.ShouldIgnoreNonPreloadData || entry == null)
            {
                startup?.Cancel();
                NotifyLoadModelFromFileEnded();
                return;
            }

            _previewBroker.RequestHide();
            if (startup?.TryAccept(null, entry) == true) return;
            LoadModelAsync(embedded: entry).Forget();
        }

        private async UniTaskVoid LoadModelAsync(
            string path = null, EmbeddedAvatar embedded = null, byte[] preload = null, bool speculative = false)
        {
            using var startup = speculative ? new StartupAvatarLoad(path, embedded, _cts.Token) : null;
            if (startup != null) _startupLoad = startup;
            var ct = startup?.Token ?? _cts.Token;
            var model = new LocalAvatarImport(ct, startup?.Requested);
            UniTask import;
            try
            {
                import = path != null ? model.ImportFileAsync(path)
                    : embedded != null ? model.ImportEmbeddedAsync(embedded)
                    : model.ImportBytesAsync(preload);
            }
            catch (Exception ex)
            {
                model.Dispose();
                if (startup != null && !await startup.Requested)
                {
                    LogOutput.Instance.Write(ex);
                    return;
                }
                NotifyLoadModelFromFileEnded();
                HandleLoadError(ex);
                return;
            }

            // インポートはすでに進行中。WPF が要求するまで、エラーを含めて結果を外に出さない。
            var requested = startup == null || await startup.Requested;
            try
            {
                // UniVRM には途中でキャンセルできない区間があるため、破棄時も完了を待って解放する。
                await import;
                if (!requested) return;
                // ロード完了が Update 後だと、最初のポーズに更新前の IK 目標が使われる。
                // 新モデルは非表示のまま待ち、次の Update に間に合うタイミングで切り替える。
                await UniTask.NextFrame(PlayerLoopTiming.EarlyUpdate);
                if (_cts.IsCancellationRequested) return;
                ApplyModel(model);
                model = null; // 以降は ReleaseCurrentVrm で解放する。
            }
            catch (Exception ex)
            {
                if (!requested || ct.IsCancellationRequested)
                {
                    if (ex is not OperationCanceledException) LogOutput.Instance.Write(ex);
                    return;
                }
                if (model.Instance != null && _instance == model.Instance)
                {
                    // SetModel で所有権を移した後のセットアップ中に失敗した場合。
                    model = null;
                    ReleaseCurrentVrm();
                }
                HandleLoadError(ex);
            }
            finally
            {
                try { model?.Dispose(); }
                finally
                {
                    if (requested) NotifyLoadModelFromFileEnded();
                }
            }
        }

        private void ApplyModel(LocalAvatarImport model)
        {
            var instance = model.Instance;
            model.Source?.Apply(instance);
            instance.GetComponent<UniGLTF.RuntimeGltfInstance>().ShowMeshes();
            foreach (var sr in instance.gameObject.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                sr.updateWhenOffscreen = true;
            }

            SetModel(instance, model.Version, model.Source);
            _sender.SendCommand(MessageFactory.ModelNameConfirmedOnLoad(
                model.Embedded?.displayName ?? ("VRM File: " + instance.Vrm.Meta.Name)));
            if (model.Embedded != null)
            {
                _sender.SendCommand(Message.String(VmmServerCommands.EmbeddedAvatarLoaded, model.Embedded.id));
            }
        }
        
        private void OnMetaDetectedForPreview(Texture2D thumbnail, Meta vrm10meta, Vrm0Meta vrm0meta)
        {
            if (vrm10meta == null && vrm0meta == null)
            {
                LogOutput.Instance.Write("Error: Both VRM 0.x / VRM 1.0 meta were not found");
                return;
            }
            
            if (vrm10meta != null)
            {
                _previewBroker.RequestShowVrm1Meta(vrm10meta, thumbnail);
            }
            else
            {
                _previewBroker.RequestShowVrm0Meta(vrm0meta, thumbnail);
            }
        }

        public void OnVrmLoadedFromVRoidHub(string modelId, Vrm10Instance instance, bool isVrm10)
        {
            DiscardStartupLoad();
            try 
            {
                //オクルージョン関連は切っておく:
                //context.EnableUpdateWhenOffscreen()に相当する処理
                foreach(var sr in instance.gameObject.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    sr.updateWhenOffscreen = true;
                }
                SetModel(instance, isVrm10 ? CurrentModelVersion.Vrm10 : CurrentModelVersion.Vrm0x);
            }
            catch (Exception ex)
            {    
                //NOTE: ここでVRM1.0が来たかどうか知れると良いが、GameObjectで投げ込まれると対処できないので諦める
                //(そもそもVRoidのUIでメタデータ表示に失敗しそうな気もするが)
                HandleLoadError(ex);
            }
        }

        private void ReleaseCurrentVrm()
        {
            //モデルがロード前のときはイベント発火しないようにする。
            //これは理想挙動のためではなく、従来実装に合わすことでバグを起きにくくするため
            if (_instance != null)
            {
                VrmDisposing?.Invoke();
            }

            //NOTE: 分けたほうが良さそうに見えてるので分けてるが、不要なら_instanceのDestroyだけで済ます
            // _controlRig?.Dispose();
            // _controlRig = null;

            _mouvSource?.Dispose();
            _mouvSource = null;
            if (_instance != null)
            {
                Object.Destroy(_instance.gameObject);
            }
            _instance = null;
        }

        private void SetModel(Vrm10Instance instance, CurrentModelVersion modelVersion, MouvLoadSource source = null)
        {
            ReleaseCurrentVrm();

            if (instance == null)
            {
                return;
            }

            _instance = instance;
            _mouvSource = source;
            //NOTE: Script Execution OrderをVMM側で制御したいので。
            instance.UpdateType = Vrm10Instance.UpdateTypes.None;
            var go = instance.gameObject;

            //セットアップのうちFinalIKに思い切り依存した所が別スクリプトになってます
            var setupResult = VRM10LoadControllerHelper.SetupVrm(instance, _ikTargets);

            var animator = go.GetComponent<Animator>();
            animator.runtimeAnimatorController = _animatorControllers.DefaultController;
            
            var renderers = go.GetComponentsInChildren<Renderer>();
            foreach (var r in renderers)
            {
                // NOTE: セルフシャドウを一応切っているが、URPではこのプロパティにあまり意味はない
                r.receiveShadows = false;
            }
            
            // NOTE: このへんの設定がないと、Tポーズの肩～手の初期姿勢に依存して一部のモデルの腕がハンドトラッキングで暴れやすい
            setupResult.Fbbik.solver.leftArmMapping.updatePlaneRotations = false;
            setupResult.Fbbik.solver.rightArmMapping.updatePlaneRotations = false;

            var info = new VrmLoadedInfo(
                modelVersion,
                go.transform,
                animator,
                instance,
                setupResult.Fbbik,
                setupResult.LeftLegIk,
                setupResult.RightLegIk,
                setupResult.LeftArmTwistRelaxer,
                setupResult.RightArmTwistRelaxer,
                renderers
            );

            PreVrmLoaded?.Invoke(info);
            VrmLoaded?.Invoke(info);
            PostVrmLoaded?.Invoke(info);
        }

        private void HandleLoadError(Exception ex)
        {
            string logContent =
                _errorInfoFactory.LoadVrmErrorContentPrefix() +
                "--\n" + LogOutput.ExToString(ex) + "\n--";

            LogOutput.Instance.Write(logContent);
            _errorSender.SendError(
                _errorInfoFactory.LoadVrmErrorTitle(),
                logContent,
                ErrorIndicateSender.ErrorLevel.Error
                );
        }
    }
}
