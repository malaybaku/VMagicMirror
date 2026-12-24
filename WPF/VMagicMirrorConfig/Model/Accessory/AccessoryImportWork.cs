using System;
using System.IO;
using System.Linq;

namespace Baku.VMagicMirrorConfig
{
    // 作業中のファイルはAccessory直下に置かず、WPF・Unityのアクセサリ列挙から除外する。
    internal sealed class AccessoryImportWork : IDisposable
    {
        private const string Prefix = ".import-";
        private readonly string _path;
        private readonly FileStream _active;
        public string Incoming => Path.Combine(_path, "incoming");
        public string Previous => Path.Combine(_path, "previous");

        public AccessoryImportWork(string root)
        {
            _path = Path.Combine(root, Prefix + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_path);
            // 別のインポートから使用中と分かるようにする。プロセスが終了した場合も消える。
            _active = new FileStream(Path.Combine(_path, ".active"), FileMode.CreateNew, FileAccess.Write,
                FileShare.None, 1, FileOptions.DeleteOnClose);
        }

        public void Dispose()
        {
            try
            {
                if (Directory.Exists(Incoming))
                {
                    Directory.Delete(Incoming, recursive: true);
                }
            }
            finally
            {
                _active.Dispose();
            }
            // 復元・削除できなかった退避データは次のインポート時に片付ける。
            if (!Directory.Exists(Previous))
            {
                Directory.Delete(_path);
            }
        }

        public static void Cleanup(string root, string selection)
        {
            if (!Directory.Exists(root))
            {
                return;
            }

            try
            {
                var directory = new DirectoryInfo(root);
                AccessoryFolder.CheckParents(directory);
                var source = Path.GetFullPath(selection);
                foreach (var work in directory.EnumerateDirectories(Prefix + "*"))
                {
                    if (work.Name.Length != Prefix.Length + 32 ||
                        !work.Name.StartsWith(Prefix, StringComparison.Ordinal) ||
                        !Guid.TryParseExact(work.Name.AsSpan(Prefix.Length), "N", out _) ||
                        AccessoryFolder.IsInside(source, work.FullName))
                    {
                        continue;
                    }

                    try
                    {
                        AccessoryFolder.RejectLink(work);
                        // 旧バージョンの作業フォルダも対象。使用中の印や想定外の項目があれば触らない。
                        var contents = work.GetFileSystemInfos();
                        if (contents.Any(item =>
                            item is not DirectoryInfo || item.Name is not ("incoming" or "previous")))
                        {
                            continue;
                        }
                        AccessoryFolder.CheckTree(work);
                        foreach (DirectoryInfo folder in contents)
                        {
                            folder.Delete(recursive: true);
                        }
                        work.Delete();
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                    {
                        // ロック中のデータなどは次回に回す。
                    }
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // 残留データを確認できなくても今回のインポートは続ける。
            }
        }
    }
}
