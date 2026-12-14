using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Callbacks;
using UnityEngine;

namespace Baku.VMagicMirror
{
    public static class BuildHelper
    {
        private const string VmmFeatureLockedSymbol = "VMM_FEATURE_LOCKED";
        private const string DevEnvSymbol = "DEV_ENV";
        
        private const string SavePathArgPrefix = "-SavePath=";
        private const string EnvArgPrefix = "-Env=";
        private const string EditionArgPrefix = "-Edition=";

        [MenuItem("VMagicMirror/Reset Script Symbols", false, 1)]
        public static void ResetScriptSymbols()
        {
            //NOTE: 通常の開発時の組み合わせはScript Symbolが少ないほうに倒しておく
            PrepareScriptDefineSymbol(true, true);
        }
        
        [MenuItem("VMagicMirror/Symbols: Dev Standard", false, 11)]
        public static void PrepareDevStandardSymbols() 
            => PrepareScriptDefineSymbol(false, false);
        [MenuItem("VMagicMirror/Symbols: Dev Full", false, 12)]
        public static void PrepareDevFullSymbols() 
            => PrepareScriptDefineSymbol(true, false);
        
        [MenuItem("VMagicMirror/Symbols: Prod Standard", false, 21)]
        public static void PrepareProdStandardSymbols() 
            => PrepareScriptDefineSymbol(false, true);
        [MenuItem("VMagicMirror/Symbols: Prod Full", false, 22)]
        public static void PrepareProdFullSymbols() 
            => PrepareScriptDefineSymbol(true, true);
        
        [MenuItem("VMagicMirror/Build", false, 31)]
        public static void TryBuild()
        {
            var folder = EditorUtility.SaveFolderPanel("Build Standard Edition", "", "Bin_Standard");
            if (string.IsNullOrEmpty(folder))
            {
                return;
            }
            
            BuildVMagicMirror(folder);
        }
        
        //NOTE: コマンドラインから使う用で、ビルドの前に1回これだけ呼んでEditorを終了しておくことにより、Symbol更新のタイミングバグを防ぐ
        //"-Env=Prod"
        //"-Edition=Full" 
        public static void DoPrepareScriptDefineSymbol()
        {
            var isFullEdition = CheckIsFullEditionFromArgs();
            var isProd = CheckIsProdFromArgs();
            PrepareScriptDefineSymbol(isFullEdition, isProd);
        }
        
        //NOTE: コマンドラインから使う用。以下のようなオプションをつけて用いる。
        //"-SavePath=C:\Hoge\Fuga"
        //"-Env=Prod"
        //"-Edition=Full" 
        public static void DoBuild()
        {
            var savePath = GetSavePathFromArgs();
            var isFullEdition = CheckIsFullEditionFromArgs();
            var isProd = CheckIsProdFromArgs();

            if (!string.IsNullOrEmpty(savePath))
            {
                BuildVMagicMirror(savePath);
            }

            if (isProd)
            {
                RemoveBurstRelatedFolder(savePath);
            }
        }

        private static void PrepareScriptDefineSymbol(bool isFullEdition, bool isProd)
        {
            //NOTE: スクリプトシンボルに過不足があれば直す。追加だけでなく削除も含むことに注意
            var symbols = PlayerSettings
                .GetScriptingDefineSymbols(NamedBuildTarget.Standalone)
                .Split(';')
                .ToList();
            var isDirty = false;
            
            if (!isFullEdition && !symbols.Contains(VmmFeatureLockedSymbol))
            {
                symbols.Add(VmmFeatureLockedSymbol);
                isDirty = true;
            }

            if (isFullEdition && symbols.Contains(VmmFeatureLockedSymbol))
            {
                symbols.Remove(VmmFeatureLockedSymbol);
                isDirty = true;
            }

            if (!isProd && !symbols.Contains(DevEnvSymbol))
            {
                symbols.Add(DevEnvSymbol);
                isDirty = true;
            }

            if (isProd && symbols.Contains(DevEnvSymbol))
            {
                symbols.Remove(DevEnvSymbol);
                isDirty = true;
            }

            if (isDirty)
            {
                PlayerSettings.SetScriptingDefineSymbols(
                    NamedBuildTarget.Standalone, 
                    symbols.ToArray()
                );
            }
        }
        
        private static void BuildVMagicMirror(string folder)
        {
            var savePath = Path.Combine(folder, "VMagicMirror.exe");
            BuildPipeline.BuildPlayer(
                EditorBuildSettings.scenes.Where(s => s.enabled).ToArray(),
                savePath,
                BuildTarget.StandaloneWindows64,
                BuildOptions.None
            );
        }

        [PostProcessBuild(1)]
        public static void RemoveUnnecessaryFilesFromStreamingAssets(BuildTarget target, string savePath)
        {
            if (target != BuildTarget.StandaloneWindows64 && target != BuildTarget.StandaloneWindows)
            {
                return;
            }

            var rootFolder = Path.GetDirectoryName(savePath);

            var streamingAssetDir = Path.Combine(rootFolder, "VMagicMirror_Data", "StreamingAssets");
            if (!Directory.Exists(streamingAssetDir))
            {
                Debug.LogWarning("Folder was not found: " + streamingAssetDir);
                return;
            }

            foreach (var dir in Directory.GetDirectories(streamingAssetDir))
            {
                if (Path.GetFileName(dir) != StreamingAssetFileNames.MediaPipeTrackerFolder &&
                    Path.GetFileName(dir) != StreamingAssetFileNames.DefaultBuddyFolder)
                {
                    Directory.Delete(dir, true);
                }
            }
            
            // AllowListベースで、関係ないファイルを削除
            foreach (var file in Directory.GetFiles(streamingAssetDir))
            {
                var fileName = Path.GetFileName(file);
                if (fileName != StreamingAssetFileNames.BuddyApiXmlDocFileName)
                {
                    File.Delete(file);
                }
            }

            WriteEmbeddedAvatarCatalog(streamingAssetDir);

            //ついでにログファイルも削除
            var logFile = Path.Combine(rootFolder, "log.txt");
            if (File.Exists(logFile))
            {
                File.Delete(logFile);
            }

            var logConfigFile = Path.Combine(rootFolder, "log_config.txt");
            if (File.Exists(logConfigFile))
            {
                File.Delete(logConfigFile);
            }
        }

        [InitializeOnEnterPlayMode]
        private static void WriteEditorEmbeddedAvatarCatalog(EnterPlayModeOptions options)
            => WriteEmbeddedAvatarCatalog(Application.streamingAssetsPath);

        private static void WriteEmbeddedAvatarCatalog(string streamingAssetsDir)
        {
            var installer = AssetDatabase.LoadAssetAtPath<VMagicMirrorSettingsInstaller>(
                "Assets/Baku/VMagicMirror/Settings/VMMSettingsInstaller.asset");
            var entries = installer.EmbeddedAvatars.Available.ToArray();
            var directory = Path.Combine(streamingAssetsDir, "EmbeddedAvatarMetadata");
            Directory.CreateDirectory(directory);

            // Editor exports can outlive catalog changes between Play Mode sessions.
            var thumbnails = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var entry in entries)
            {
                if (!entry.thumbnail) continue;
                var source = AssetDatabase.GetAssetPath(entry.thumbnail);
                if (!string.Equals(Path.GetExtension(source), ".png", StringComparison.OrdinalIgnoreCase) ||
                    entry.info.id.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                {
                    Debug.LogWarning($"Skipping invalid embedded avatar thumbnail: {entry.info.id}, {source}");
                    continue;
                }

                var name = entry.info.id + ".png";
                File.Copy(source, Path.Combine(directory, name), true);
                thumbnails.Add(name);
            }
            foreach (var file in Directory.GetFiles(directory, "*.png"))
            {
                if (!thumbnails.Contains(Path.GetFileName(file))) File.Delete(file);
            }

            File.WriteAllText(Path.Combine(directory, "EmbeddedAvatars.json"),
                Newtonsoft.Json.JsonConvert.SerializeObject(entries.Select(entry => entry.info)));
        }

        private static void RemoveBurstRelatedFolder(string savePath)
        {
            var burstDir = Path.Combine(savePath, "VMagicMirror_BurstDebugInformation_DoNotShip");
            if (Directory.Exists(burstDir))
            {
                Directory.Delete(burstDir, true);
            }
        }
        
        private static string GetSavePathFromArgs()
        {
            var args = Environment.GetCommandLineArgs();
            var pathArg = args.FirstOrDefault(a => a.StartsWith(SavePathArgPrefix));
            if (string.IsNullOrEmpty(pathArg))
            {
                Debug.LogError(
                    "Save Path is not specified. Set it by arg like '" +
                    SavePathArgPrefix + "C:\\path_to\\save\\folder'"
                );
                return "";
            }
            
            return pathArg.Substring(SavePathArgPrefix.Length);
        }

        //prodビルドかどうかをコマンドライン引数から取得します。デフォルトではprod扱いします。
        private static bool CheckIsProdFromArgs()
        {
            var args = Environment.GetCommandLineArgs();
            var pathArg = args.FirstOrDefault(a => a.StartsWith(EnvArgPrefix));
            if (string.IsNullOrEmpty(pathArg))
            {
                Debug.LogWarning("Env is not specified, treat as prod build");
                return true;
            }

            var arg = pathArg.Substring(EnvArgPrefix.Length);
            return string.Compare(arg, "Prod", StringComparison.OrdinalIgnoreCase) == 0;
        }
        
        //Full Editionビルドかどうかをコマンドライン引数から取得します。デフォルトではFull扱いします。
        private static bool CheckIsFullEditionFromArgs()
        {
            var args = Environment.GetCommandLineArgs();
            var pathArg = args.FirstOrDefault(a => a.StartsWith(EditionArgPrefix));
            if (string.IsNullOrEmpty(pathArg))
            {
                Debug.LogWarning("Env is not specified, treat as prod build");
                return true;
            }

            var arg = pathArg.Substring(EditionArgPrefix.Length);
            return string.Compare(arg, "Full", StringComparison.OrdinalIgnoreCase) == 0;
        }
    }
}
