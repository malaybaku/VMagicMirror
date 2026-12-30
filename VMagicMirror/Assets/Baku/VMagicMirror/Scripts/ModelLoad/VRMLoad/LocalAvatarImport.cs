using System;
using System.IO;
using System.Threading;
using Cysharp.Threading.Tasks;
using UniVRM10;
using Object = UnityEngine.Object;

namespace Baku.VMagicMirror
{
    // インポート中・完了後ともに表示や通知は行わない。採用するまでモデルと .mouv の所有権を持つ。
    internal sealed class LocalAvatarImport : IDisposable
    {
        public Vrm10Instance Instance { get; private set; }
        public CurrentModelVersion Version { get; private set; }
        public MouvLoadSource Source { get; private set; }
        public EmbeddedAvatarInfo Embedded { get; private set; }

        public UniTask ImportFileAsync(string path, CancellationToken ct)
        {
            if (IsMouv(path)) Source = new MouvLoadSource(path);
            return ImportBytesAsync(Source != null ? Source.Data.VrmBytes : File.ReadAllBytes(path), ct);
        }

        public UniTask ImportEmbeddedAsync(EmbeddedAvatar entry, CancellationToken ct)
        {
            Embedded = entry.info;
            var bytes = entry.model.bytes;
            if (entry.isMouv) Source = new MouvLoadSource(bytes);
            return ImportBytesAsync(Source != null ? Source.Data.VrmBytes : bytes, ct);
        }

        public async UniTask ImportBytesAsync(byte[] bytes, CancellationToken ct)
        {
            Instance = await UniVrmLoader.LoadBytesAsync(bytes,
                canLoadVrm0X: true, // .mouv 内の VRM 0.x もマテリアル適用前に移行する。
                controlRigGenerationOption: ControlRigGenerationOption.Generate,
                showMeshes: false,
                materialGenerator: new VmmUrpVrm10MaterialDescriptorGenerator(),
                vrmMetaInformationCallback: (_, meta, _) =>
                    Version = meta != null ? CurrentModelVersion.Vrm10 : CurrentModelVersion.Vrm0x,
                ct: ct
            );
            Instance.UpdateType = Vrm10Instance.UpdateTypes.None;
        }

        public static bool IsMouv(string path) =>
            string.Equals(Path.GetExtension(path), ".mouv", StringComparison.OrdinalIgnoreCase);

        public void Dispose()
        {
            if (Instance != null) Object.Destroy(Instance.gameObject);
            Source?.Dispose();
        }
    }
}
