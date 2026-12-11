using Newtonsoft.Json;
using System;
using System.IO;
using System.Linq;

namespace Baku.VMagicMirrorConfig
{
    public class EmbeddedAvatarInfo
    {
        public string Id { get; set; } = "";
        public string DisplayName { get; set; } = "";
        public string Author { get; set; } = "";
        public string License { get; set; } = "";
        public string SourceUrl { get; set; } = "";

        internal static EmbeddedAvatarInfo[] LoadCatalog()
        {
            var root = CommandLineArgParser.TryGetUnityStreamingAssetsPath(out var editorPath)
                ? editorPath
                : SpecialFilePath.UnityStreamingAssetsDir;
            var path = Path.Combine(root, "EmbeddedAvatars.json");
            if (!File.Exists(path)) return Array.Empty<EmbeddedAvatarInfo>();

            try
            {
                var entries = JsonConvert.DeserializeObject<EmbeddedAvatarInfo[]>(File.ReadAllText(path));
                return entries?.Where(e => e != null && !string.IsNullOrEmpty(e.Id)).ToArray()
                    ?? Array.Empty<EmbeddedAvatarInfo>();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
            {
                LogOutput.Instance.Write($"Failed to read embedded avatar catalog: {ex.Message}");
                return Array.Empty<EmbeddedAvatarInfo>();
            }
        }
    }
}
