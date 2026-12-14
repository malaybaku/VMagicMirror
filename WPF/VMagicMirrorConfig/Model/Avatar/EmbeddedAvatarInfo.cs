using Newtonsoft.Json;
using System;
using System.IO;
using System.Linq;
using System.Windows.Media.Imaging;

namespace Baku.VMagicMirrorConfig
{
    public class EmbeddedAvatarInfo
    {
        public string Id { get; set; } = "";
        public string DisplayName { get; set; } = "";
        public string Author { get; set; } = "";
        public string License { get; set; } = "";
        public string SourceUrl { get; set; } = "";

        [JsonIgnore]
        public BitmapImage? Thumbnail { get; private set; }

        [JsonIgnore]
        public bool HasSource => Uri.TryCreate(SourceUrl, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);

        internal static EmbeddedAvatarInfo[] LoadCatalog()
        {
            var root = CommandLineArgParser.TryGetUnityStreamingAssetsPath(out var editorPath)
                ? editorPath
                : SpecialFilePath.UnityStreamingAssetsDir;
            return LoadCatalog(root);
        }

        internal static EmbeddedAvatarInfo[] LoadCatalog(string root)
        {
            var directory = Path.Combine(root, "EmbeddedAvatarMetadata");
            var path = Path.Combine(directory, "EmbeddedAvatars.json");
            if (!File.Exists(path)) return Array.Empty<EmbeddedAvatarInfo>();

            try
            {
                var entries = JsonConvert.DeserializeObject<EmbeddedAvatarInfo[]>(File.ReadAllText(path));
                var avatars = entries?.Where(e => e != null && !string.IsNullOrEmpty(e.Id)).ToArray()
                    ?? Array.Empty<EmbeddedAvatarInfo>();
                foreach (var avatar in avatars)
                {
                    avatar.LoadThumbnail(directory);
                }
                return avatars;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
            {
                LogOutput.Instance.Write($"Failed to read embedded avatar catalog: {ex.Message}");
                return Array.Empty<EmbeddedAvatarInfo>();
            }
        }

        private void LoadThumbnail(string directory)
        {
            if (Id.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return;
            var path = Path.Combine(directory, Id + ".png");
            if (!File.Exists(path)) return;
            try
            {
                // Release the file immediately so the Editor can export again during Play Mode.
                using var stream = File.OpenRead(path);
                var image = new BitmapImage();
                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.StreamSource = stream;
                image.DecodePixelWidth = 320;
                image.EndInit();
                image.Freeze();
                Thumbnail = image;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or
                NotSupportedException or FileFormatException or ArgumentException)
            {
                LogOutput.Instance.Write($"Failed to read avatar thumbnail {Id}: {ex.Message}");
            }
        }
    }
}
