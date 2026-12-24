using System;

namespace Baku.VMagicMirrorConfig
{
    // Windows が用途ごとに前回のフォルダを記憶するため、既存の GUID は変更しない。
    internal static class FileDialogClientGuids
    {
        public static readonly Guid Avatar = new("01a29cf3-5eed-7f31-9442-c44ab64e51e2");
        public static readonly Guid BackgroundImage = new("01a29cf3-5efa-758a-9d78-cbf893d189b8");
        public static readonly Guid DeviceTexture = new("875bec50-e4de-4027-af13-5cd31c20349a");
        public static readonly Guid Accessory = new("c231491e-5cf9-421d-978f-800a0b6f55f0");
        public static readonly Guid AccessoryModel = new("ebcf534f-787c-4dab-8c5a-530c791d3b54");
        public static readonly Guid AccessoryPngSequence = new("0b538763-ccb1-43cb-95b0-3f9a5644ab25");
    }
}
