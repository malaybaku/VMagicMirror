using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Baku.VMagicMirrorConfig
{
    internal enum FolderImportResult
    {
        Imported,
        Canceled,
        InvalidSource,
        InvalidLocation,
        Conflict,
        Failed,
    }

    internal delegate Task<bool> ConfirmFolderImport(string source, string? destinationToReplace);

    internal static class AccessoryFolder
    {
        // 連番PNGではフォルダ、glTFでは選択されたモデルファイルを受け取る。
        public static async Task<FolderImportResult> ImportAsync(string root, string selection,
            AccessoryType type, ConfirmFolderImport confirmImport)
        {
            selection = Path.GetFullPath(selection);
            var gltfFileName = type == AccessoryType.Gltf ? Path.GetFileName(selection) : null;
            var sourcePath = gltfFileName == null ? Path.TrimEndingDirectorySeparator(selection) : Path.GetDirectoryName(selection);
            if (sourcePath == null)
            {
                return FolderImportResult.InvalidSource;
            }
            var source = new DirectoryInfo(sourcePath);
            root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
            if (type is not (AccessoryType.Gltf or AccessoryType.NumberedPng))
            {
                return FolderImportResult.InvalidSource;
            }

            var destination = Path.Combine(root, source.Name);
            var sameFolder = SamePath(source.FullName, destination);
            if (source.Parent == null || (!sameFolder && (IsInside(source.FullName, root) || IsInside(root, source.FullName))))
            {
                return FolderImportResult.InvalidLocation;
            }

            var (sourceError, existing) = await Task.Run(() =>
            {
                CheckParents(source);
                CheckParents(new DirectoryInfo(root));
                AccessoryImportWork.Cleanup(root, selection);
                // 大文字小文字の違いで既存のFileIdが変わらないようにする。
                var match = Directory.Exists(root)
                    ? Directory.EnumerateFileSystemEntries(root).FirstOrDefault(path => SamePath(path, destination))
                    : null;
                return (ValidateSource(source.FullName, gltfFileName), match);
            });
            if (sourceError.HasValue)
            {
                return sourceError.Value;
            }
            if (sameFolder)
            {
                return FolderImportResult.Imported;
            }

            if (existing != null)
            {
                destination = existing;
                if (await Task.Run(() => ValidateReplacement(destination, type)) is { } error)
                {
                    return error;
                }
            }

            // glTFはファイル選択からフォルダ全体をコピーするため、新規でも確認する。
            if ((existing != null || type == AccessoryType.Gltf) && !await confirmImport(source.FullName, existing))
            {
                return FolderImportResult.Canceled;
            }

            return await Task.Run(() => Install(source, root, destination, type, existing != null, gltfFileName));
        }

        private static FolderImportResult? ValidateSource(string folder, string? gltfFileName)
        {
            if (gltfFileName == null)
            {
                return AccessoryFile.LoadFolder(folder)?.Type == AccessoryType.NumberedPng
                    ? null : FolderImportResult.InvalidSource;
            }
            // 選択後にファイルが差し替わっても別のモデルを取り込まない。
            var models = Directory.EnumerateFiles(folder)
                .Where(f => Path.GetExtension(f).Equals(".gltf", StringComparison.OrdinalIgnoreCase))
                .Take(2).ToArray();
            if (models.Length > 1)
            {
                return FolderImportResult.InvalidSource;
            }
            return models.Length == 1 && SamePath(Path.GetFileName(models[0]), gltfFileName)
                ? null : FolderImportResult.Failed;
        }

        private static bool SamePath(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

        internal static bool IsInside(string path, string parent) => SamePath(path, parent) ||
            path.StartsWith(parent + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);

        private static FolderImportResult? ValidateReplacement(string destination, AccessoryType type)
        {
            if (Directory.Exists(destination))
            {
                RejectLink(new DirectoryInfo(destination));
                if (AccessoryFile.LoadFolder(destination) is { } existing)
                {
                    return existing.Type == type ? null : FolderImportResult.Conflict;
                }
            }
            else if (File.Exists(destination) && Path.GetExtension(destination) is ".png" or ".glb")
            {
                RejectLink(new FileInfo(destination));
                return FolderImportResult.Conflict;
            }
            // アクセサリと判別できないデータの削除を促さない。
            return FolderImportResult.InvalidLocation;
        }

        private static FolderImportResult Install(DirectoryInfo source, string root, string destination,
            AccessoryType type, bool replace, string? gltfFileName)
        {
            CheckParents(source);
            CheckParents(new DirectoryInfo(root));
            // 作業用フォルダの作成前に列挙を完了し、コピー対象に含めない。
            var entries = new List<FileSystemInfo>();
            CheckTree(source, entries);
            using var work = new AccessoryImportWork(root);
            var incoming = work.Incoming;
            var previous = work.Previous;
            Directory.CreateDirectory(incoming);
            try
            {
                foreach (var entry in entries)
                {
                    var relativePath = Path.GetRelativePath(source.FullName, entry.FullName);
                    var target = Path.Combine(incoming, relativePath);
                    if (entry is DirectoryInfo)
                    {
                        Directory.CreateDirectory(target);
                    }
                    else
                    {
                        // Unityが認識する拡張子に揃える。テクスチャなどの参照先は改名しない。
                        if (gltfFileName != null && SamePath(relativePath, gltfFileName))
                        {
                            target = Path.ChangeExtension(target, ".gltf");
                        }
                        using var input = File.OpenRead(entry.FullName);
                        using var output = new FileStream(target, FileMode.CreateNew, FileAccess.Write);
                        input.CopyTo(output);
                    }
                }
                if (ValidateSource(incoming, gltfFileName) is { } sourceError)
                {
                    return sourceError;
                }

                if (replace)
                {
                    // 確認中やコピー中に対象が変わっていないか再確認する。
                    if (ValidateReplacement(destination, type) is { } error)
                    {
                        return error;
                    }
                    CheckTree(new DirectoryInfo(destination));
                    SwapFolders(incoming, destination, previous);
                    Directory.Delete(previous, recursive: true);
                }
                else
                {
                    Directory.Move(incoming, destination);
                }
                return FolderImportResult.Imported;
            }
            catch (Exception ex) when ((ex is IOException or UnauthorizedAccessException) && Directory.Exists(previous))
            {
                return FolderImportResult.Failed;
            }
        }

        // 旧フォルダは入れ替えが完了してから呼び出し側で削除する。
        internal static void SwapFolders(string incoming, string destination, string previous)
        {
            Directory.Move(destination, previous);
            try
            {
                Directory.Move(incoming, destination);
            }
            catch
            {
                Directory.Move(previous, destination);
                throw;
            }
        }

        internal static void CheckParents(DirectoryInfo directory)
        {
            for (var dir = directory; dir != null; dir = dir.Parent)
            {
                if (dir.Exists)
                {
                    RejectLink(dir);
                }
            }
        }

        internal static void RejectLink(FileSystemInfo entry)
        {
            if ((entry.Attributes & FileAttributes.ReparsePoint) != 0 && entry.LinkTarget != null)
            {
                throw new IOException("Linked accessories are not supported.");
            }
        }

        internal static void CheckTree(DirectoryInfo directory, List<FileSystemInfo>? entries = null)
        {
            var pending = new Stack<DirectoryInfo>();
            pending.Push(directory);
            while (pending.TryPop(out var folder))
            {
                foreach (var entry in folder.EnumerateFileSystemInfos())
                {
                    RejectLink(entry);
                    entries?.Add(entry);
                    if (entry is DirectoryInfo child)
                    {
                        pending.Push(child);
                    }
                }
            }
        }
    }
}
