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
        Conflict,
    }

    internal sealed class AccessoryBackupException(string path, Exception cause)
        : IOException("Could not restore or remove the previous accessory folder.", cause)
    {
        public string BackupPath { get; } = path;
    }

    internal static class AccessoryFolder
    {
        public static async Task<FolderImportResult> ImportAsync(string root, string sourcePath,
            AccessoryType type, Func<string, Task<bool>> confirmReplace)
        {
            var source = new DirectoryInfo(Path.TrimEndingDirectorySeparator(Path.GetFullPath(sourcePath)));
            root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
            if (type is not (AccessoryType.Gltf or AccessoryType.NumberedPng) || source.Parent == null)
            {
                return FolderImportResult.InvalidSource;
            }

            var destination = Path.Combine(root, source.Name);
            var sameFolder = SamePath(source.FullName, destination);
            if (!sameFolder && (IsInside(source.FullName, root) || IsInside(root, source.FullName)))
            {
                return FolderImportResult.InvalidSource;
            }

            var (valid, existing) = await Task.Run(() =>
            {
                CheckParents(source);
                CheckParents(new DirectoryInfo(root));
                // 大文字小文字の違いで既存のFileIdが変わらないようにする。
                var match = Directory.Exists(root)
                    ? Directory.EnumerateFileSystemEntries(root).FirstOrDefault(path => SamePath(path, destination))
                    : null;
                return (AccessoryFile.LoadFolder(source.FullName)?.Type == type, match);
            });
            if (!valid)
            {
                return FolderImportResult.InvalidSource;
            }
            if (sameFolder)
            {
                return FolderImportResult.Imported;
            }

            if (existing != null)
            {
                destination = existing;
                if (!await Task.Run(() => CanReplace(destination, type)))
                {
                    return FolderImportResult.Conflict;
                }
                if (!await confirmReplace(destination))
                {
                    return FolderImportResult.Canceled;
                }
            }

            return await Task.Run(() => Install(source, root, destination, type, existing != null));
        }

        private static bool SamePath(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

        private static bool IsInside(string path, string parent) => SamePath(path, parent) ||
            path.StartsWith(parent + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);

        private static bool CanReplace(string destination, AccessoryType type)
        {
            if (!Directory.Exists(destination))
            {
                return false;
            }
            RejectLink(new DirectoryInfo(destination));
            return AccessoryFile.LoadFolder(destination)?.Type == type;
        }

        private static FolderImportResult Install(DirectoryInfo source, string root, string destination,
            AccessoryType type, bool replace)
        {
            CheckParents(source);
            CheckParents(new DirectoryInfo(root));
            // 作業用フォルダの作成前に列挙を完了し、コピー対象に含めない。
            var entries = new List<FileSystemInfo>();
            CheckTree(source, entries);
            // 作業用フォルダの直下にはファイルを置かず、WPF・Unityの列挙対象から外す。
            var work = Path.Combine(root, ".import-" + Guid.NewGuid().ToString("N"));
            var incoming = Path.Combine(work, "incoming");
            var previous = Path.Combine(work, "previous");
            Directory.CreateDirectory(incoming);
            try
            {
                foreach (var entry in entries)
                {
                    var target = Path.Combine(incoming, Path.GetRelativePath(source.FullName, entry.FullName));
                    if (entry is DirectoryInfo)
                    {
                        Directory.CreateDirectory(target);
                    }
                    else
                    {
                        using var input = File.OpenRead(entry.FullName);
                        using var output = new FileStream(target, FileMode.CreateNew, FileAccess.Write);
                        input.CopyTo(output);
                    }
                }
                if (AccessoryFile.LoadFolder(incoming)?.Type != type)
                {
                    return FolderImportResult.InvalidSource;
                }

                if (replace)
                {
                    // 確認中やコピー中に対象が変わっていないか再確認する。
                    if (!CanReplace(destination, type))
                    {
                        return FolderImportResult.Conflict;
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
                throw new AccessoryBackupException(previous, ex);
            }
            finally
            {
                // 復元に失敗した場合はpreviousを消さない。
                if (Directory.Exists(incoming))
                {
                    Directory.Delete(incoming, recursive: true);
                }
                if (!Directory.Exists(previous))
                {
                    Directory.Delete(work);
                }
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

        private static void CheckParents(DirectoryInfo directory)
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
