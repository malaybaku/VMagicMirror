namespace Baku.VMagicMirrorConfig
{
    // _preferences に数値で保存する。旧バージョンの設定では System になる。
    public enum AppAppearance
    {
        System = 0,
        Light = 1,
        Dark = 2,
    }

    public class PreferenceData
    {
        //public string PreferredLanguageName { get; set; } = "";
        //Automationもこっちに保存してもよいと思う

        public AppAppearance Appearance { get; set; } = AppAppearance.System;
        public bool MinimizeOnLaunch { get; set; }
        public bool ShowVMCPTabOnControlPanel { get; set; }
        public bool SkipLocalVrmLicenseCheck { get; set; }

        public HotKeySetting? HotKeySetting { get; set; }

        public PreferenceData Validate()
        {
            if (!System.Enum.IsDefined(Appearance))
            {
                Appearance = AppAppearance.System;
            }

            if (HotKeySetting == null)
            {
                HotKeySetting = new HotKeySetting();
            }

            return this;
        }

        public static PreferenceData LoadDefault()
        {
            return new ()
            {
                MinimizeOnLaunch = false,
                ShowVMCPTabOnControlPanel = false,
                SkipLocalVrmLicenseCheck = false,
                HotKeySetting = new HotKeySetting(),
            };
        }
    }
}
