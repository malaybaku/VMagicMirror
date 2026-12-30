using System;
using System.IO;
using System.Xml.Linq;

namespace Baku.VMagicMirror
{
    /// <summary>
    /// 直接UnityでWPF用の設定ファイルを読み込むクラス。どうしても初期化で取得したい変数があるときだけ使う
    /// </summary>
    public class DirectSettingFileReader
    {
        public static DirectSettingFileReader Load()
        {
            try
            {
                if (SpecialFiles.AutoSaveSettingFileExists())
                {
                    using var reader = new StreamReader(SpecialFiles.AutoSaveSettingFilePath);
                    return new DirectSettingFileReader(XDocument.Load(reader));
                }
            }
            catch (Exception ex)
            {
                LogOutput.Instance.Write(ex);
            }
            return new DirectSettingFileReader(null);
        }

        public bool TransparentBackground { get; }
        public string AutoLoadFilePath { get; }
        public string AutoLoadEmbeddedAvatarId { get; }

        public DirectSettingFileReader(XDocument document)
        {
            var data = document?.Element("SaveData");
            if (data == null) return;

            TransparentBackground = IsTrue(data.Element("WindowSetting")?.Element("IsTransparent"));

            // WPF の SettingFileIo と MainWindowViewModel と同じ条件・優先順。VRoid Hub は確認が必要。
            if (!IsTrue(data.Element("IsInternalSaveFile")) || !IsTrue(data.Element("AutoLoadLastLoadedVrm")))
            {
                return;
            }

            AutoLoadFilePath = data.Element("LastLoadedVrmFilePath")?.Value;
            if (string.IsNullOrEmpty(AutoLoadFilePath))
            {
                AutoLoadEmbeddedAvatarId = data.Element("LastLoadedEmbeddedAvatarId")?.Value;
            }
        }

        private static bool IsTrue(XElement element) => bool.TryParse(element?.Value, out var value) && value;
    }
}
