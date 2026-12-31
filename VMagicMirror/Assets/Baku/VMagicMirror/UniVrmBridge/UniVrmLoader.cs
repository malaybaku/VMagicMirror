using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UniGLTF;
using UniGLTF.Extensions.VRMC_vrm;
using UniVRM10;
using UniVRM10.FastSpringBones;
using UniVRM10.Migration;
using UnityEngine;

namespace Baku.VMagicMirror
{
    /// <summary>
    /// Keeps UniGLTF.Utils types out of APIs used by the predefined Assembly-CSharp assembly.
    /// Do not add references to VMM's main assembly or its asset dependencies here.
    /// </summary>
    public static class UniVrmLoader
    {
        /// <summary>
        /// Returns the VRM 1.0 representation used by the normal loader, or the original bytes for VRM 1.0.
        /// Material override bindings must be validated against this layout: VRM 0.x migration can append
        /// spring bone tail nodes while preserving the original mesh and material slot indices.
        /// </summary>
        public static byte[] GetVrm10BytesForMaterialOverride(byte[] bytes)
        {
            // Migration writes into accessor buffers. Never let it modify the shared bundle bytes.
            using var parsed = new GlbLowLevelParser("", (byte[])bytes.Clone()).Parse();
            if (Vrm10Data.Parse(parsed) != null) return bytes;

            using var migrated = Vrm10Data.Migrate(parsed, out var vrm, out var migration);
            if (migrated == null || vrm == null)
                throw new InvalidDataException(migration?.Message ?? "Failed to migrate embedded VRM 0.x.");

            // Keep the migrated chunks before their owning GltfData is disposed. Do not modify the bundle asset.
            return new Glb(migrated.Chunks[0], migrated.Chunks[1]).ToBytes();
        }

        public static Task<Vrm10Instance> LoadBytesAsync(
            byte[] bytes,
            bool canLoadVrm0X = true,
            ControlRigGenerationOption controlRigGenerationOption = ControlRigGenerationOption.Generate,
            bool showMeshes = true,
            IMaterialDescriptorGenerator materialGenerator = null,
            Action<Texture2D, Meta, Vrm0Meta> vrmMetaInformationCallback = null,
            CancellationToken ct = default,
            Task<bool> springBoneActivation = null)
        {
            // UniVRM can modify its input during coordinate conversion, including VRM 0.x migration.
            // Keep callers' bytes reusable for previews, repeated loads and override validation.
            return Vrm10.LoadBytesAsync((byte[])bytes.Clone(), canLoadVrm0X, controlRigGenerationOption, showMeshes,
                materialGenerator: materialGenerator,
                vrmMetaInformationCallback: vrmMetaInformationCallback == null
                    ? null
                    : (thumbnail, meta, oldMeta) => vrmMetaInformationCallback(thumbnail, meta, oldMeta),
                ct: ct,
                springboneRuntime: springBoneActivation == null ? null : new DeferredSpringBoneRuntime(springBoneActivation));
        }

        // UpdateType=None でも共有の FastSpringBoneService は動く。未採用のモデルを登録すると
        // 待機中に物理が進み、破棄時に UniGLTF のバッファ再構築でバックアップ領域も残る。
        // インポート終盤の登録だけ要求まで待ち、破棄時は登録をスキップして UniVRM の後片付けに進む。
        private sealed class DeferredSpringBoneRuntime : Vrm10FastSpringboneRuntime, IVrm10SpringBoneRuntime
        {
            private readonly Task<bool> _activation;

            public DeferredSpringBoneRuntime(Task<bool> activation) => _activation = activation;

            async Task IVrm10SpringBoneRuntime.InitializeAsync(Vrm10Instance instance, IAwaitCaller awaitCaller)
            {
                if (await _activation) await base.InitializeAsync(instance, awaitCaller);
            }
        }

        // FastSpringBoneService は登録済みの全モデルを一括更新する。初回の追加計算中だけ手動に切り替える。
        public static void WarmUpSpringBones()
        {
            var service = FastSpringBoneService.Instance;
            var previousUpdateType = service.UpdateType;
            try
            {
                service.UpdateType = FastSpringBoneService.UpdateTypes.Manual;
                for (var i = 0; i < 8; i++)
                {
                    service.ManualUpdate(0.05f);
                }
            }
            finally
            {
                service.UpdateType = previousUpdateType;
            }
        }

        public static Task<RuntimeGltfInstance> LoadAnimationAsync(VrmAnimationImporter importer)
            => importer.LoadAsync(new ImmediateCaller());

        public static Task<RuntimeGltfInstance> LoadRuntimeAsync(ImporterContext importer)
        {
#if UNITY_WEBGL
            return importer.LoadAsync(new RuntimeOnlyNoThreadAwaitCaller());
#else
            return importer.LoadAsync(new RuntimeOnlyAwaitCaller());
#endif
        }
    }
}
