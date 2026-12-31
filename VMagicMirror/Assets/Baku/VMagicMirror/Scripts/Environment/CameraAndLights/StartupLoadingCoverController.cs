using System;
using R3;
using Zenject;

namespace Baku.VMagicMirror
{
    public class StartupLoadingCoverController : PresenterBase
    {
        private readonly IMessageReceiver _receiver;
        private readonly IVRMLoadable _vrmLoadable;
        private readonly StartupLoadingCover _cover;
        private readonly IVRMPreloadData _preloadData;
        private readonly DirectSettingFileReader _startupSettings;
        
        private bool _fadeOutCalled;
        private bool _delayFadeout;

        //アプリ起動後に1回でもファイルからのVRMロードを試みた処理が終わってれば、その成否によらずtrue
        private readonly ReactiveProperty<bool> _localVrmLoadEndedAtLeastOnce = new();

        [Inject]
        public StartupLoadingCoverController(
            IMessageReceiver receiver,
            IVRMLoadable vrmLoadable,
            StartupLoadingCover cover,
            DirectSettingFileReader startupSettings,
            [InjectOptional] IVRMPreloadData preloadData)
        {
            _receiver = receiver;
            _vrmLoadable = vrmLoadable;
            _cover = cover;
            _startupSettings = startupSettings;
            _preloadData = preloadData ?? new EmptyVRMPreloadData();
        }
        
        public override void Initialize()
        {
            //NOTE: このクラスの仕事かというと微妙だが、ビルド設定を吐かせておく(不具合調査上都合がよいので)
            LogOutput.Instance.Write(
                $"Environment: Feature Lock = {FeatureLocker.IsFeatureLocked}, Dev = {SpecialFiles.UseDevFolder}"
            );

            _vrmLoadable.LocalVrmLoadEnded += () => _localVrmLoadEndedAtLeastOnce.Value = true;

            _receiver.AssignCommandHandler(
                VmmCommands.StartupEnded,
                _ => FadeOutLoadingCover()
            );
            
            // AssignCommandのほうもpreloadDataのほうもモチベは同様で、ローカルファイル(的なもの)を読み込んでいる間はカバーUIを残す
            if (_preloadData.HasData && !_fadeOutCalled)
            {
                _delayFadeout = true;
            }
            _receiver.AssignCommandHandler(VmmCommands.OpenVrm, _ => DelayFadeoutForModel());
            _receiver.AssignCommandHandler(VmmCommands.OpenEmbeddedAvatar, _ => DelayFadeoutForModel());

            // 透過背景の場合は蓋絵が残るとかえって邪魔なため、早めに外す
            if (_startupSettings.TransparentBackground)
            {
                FadeOutLoadingCoverImmediate();
            }
        }

        private void DelayFadeoutForModel()
        {
            if (!_fadeOutCalled) _delayFadeout = true;
        }

        private void FadeOutLoadingCover()
        {
            if (_fadeOutCalled)
            {
                return;
            }
            _fadeOutCalled = true;

            if (_delayFadeout)
            {
                //モデルがロード中かもしれないので、ロードが終わるまでは遅延させる
                //NOTE: Delayをつけるのは「どうせ遅延させるし物理演算が落ち着くまで待ちたい…」という意図に基づく
                _cover.SetModelLoadIndication();
                _localVrmLoadEndedAtLeastOnce
                    .Where(v => v)
                    .Take(1)
                    .Delay(TimeSpan.FromSeconds(1f))
                    .Subscribe(_ => _cover.FadeOutAndDestroySelf())
                    .AddTo(this);
            }
            else
            {
                _cover.FadeOutAndDestroySelf();
            }
        }

        private void FadeOutLoadingCoverImmediate()
        {
            if (_fadeOutCalled)
            {
                return;
            }
            _fadeOutCalled = true;
            _cover.FadeOutImmediate();
        }
    }
}
