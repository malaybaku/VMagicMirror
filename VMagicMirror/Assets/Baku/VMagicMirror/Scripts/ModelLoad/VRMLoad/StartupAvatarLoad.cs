using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Baku.VMagicMirror
{
    // WPF の起動中だけ有効な先読み1件。インポートと要求のどちらが先に完了しても同じ判定を使う。
    public sealed class StartupAvatarLoad : IDisposable
    {
        private readonly string _path;
        private readonly EmbeddedAvatar _embedded;
        private readonly (long size, DateTime modified)? _fileStamp;
        private readonly CancellationTokenSource _cts;
        private readonly TaskCompletionSource<bool> _requested = new();

        public StartupAvatarLoad(string path, EmbeddedAvatar embedded, CancellationToken lifetime)
        {
            _path = path;
            _embedded = embedded;
            if (path != null) _fileStamp = GetFileStamp(path);
            _cts = CancellationTokenSource.CreateLinkedTokenSource(lifetime);
        }

        public CancellationToken Token => _cts.Token;
        public Task<bool> Requested => _requested.Task;

        public bool TryAccept(string path, EmbeddedAvatar embedded)
        {
            if (Requested.IsCompleted) return false;
            // 同じファイル名でモデルを上書きした場合は通常ロードに戻す。
            var matches = _embedded != null
                ? _embedded == embedded
                : _path == path && _fileStamp.HasValue && _fileStamp == GetFileStamp(path);
            if (matches) _requested.TrySetResult(true);
            else Cancel();
            return matches;
        }

        public void Cancel()
        {
            if (Requested.IsCompleted) return;
            _cts.Cancel();
            _requested.TrySetResult(false);
        }

        public void Dispose() => _cts.Dispose();

        private static (long, DateTime)? GetFileStamp(string path)
        {
            try
            {
                var file = new FileInfo(path);
                if (file.Exists) return (file.Length, file.LastWriteTimeUtc);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // 照合できなければ再利用しない。
            }
            return null;
        }
    }
}
