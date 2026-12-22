using System;

namespace Baku.VMagicMirrorConfig
{
    // Windows が用途ごとに前回のフォルダを記憶するため、既存の GUID は変更しない。
    internal static class FileDialogClientGuids
    {
        public static readonly Guid Avatar = new("01a29cf3-5eed-7f31-9442-c44ab64e51e2");
        public static readonly Guid BackgroundImage = new("01a29cf3-5efa-758a-9d78-cbf893d189b8");
        public static readonly Guid DeviceTexture = new("875bec50-e4de-4027-af13-5cd31c20349a");
    }
}
