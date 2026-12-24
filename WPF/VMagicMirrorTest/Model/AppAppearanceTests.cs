using MaterialDesignThemes.Wpf;
using Newtonsoft.Json;
using NUnit.Framework;

namespace Baku.VMagicMirrorConfig.Test
{
    public class AppAppearanceTests
    {
        [TestCase("{\"MinimizeOnLaunch\":true}")]
        [TestCase("{\"MinimizeOnLaunch\":true,\"Appearance\":99}")]
        public void OldOrUnknownAppearanceUsesSystemAndPreservesOtherPreferences(string json)
        {
            var data = JsonConvert.DeserializeObject<PreferenceData>(json)!.Validate();
            Assert.That(data.Appearance, Is.EqualTo(AppAppearance.System));
            Assert.That(data.MinimizeOnLaunch, Is.True);
        }

        [TestCase(AppAppearance.System, 0)]
        [TestCase(AppAppearance.Light, 1)]
        [TestCase(AppAppearance.Dark, 2)]
        public void AppearanceKeepsItsNumericPreferenceValue(AppAppearance appearance, int value)
        {
            var data = PreferenceData.LoadDefault();
            data.Appearance = appearance;
            var json = JsonConvert.SerializeObject(data);
            Assert.That(json, Does.Contain($"\"Appearance\":{value}"));
            Assert.That(JsonConvert.DeserializeObject<PreferenceData>(json)!.Validate().Appearance, Is.EqualTo(appearance));
        }

        [Test]
        public void SystemAppearanceTracksWindowsAppModeAndFallsBackToLight()
        {
            var appearance = PreferenceData.LoadDefault().Appearance;
            Assert.That(appearance, Is.EqualTo(AppAppearance.System));
            Assert.That(AppThemeManager.ResolveBaseTheme(appearance, () => BaseTheme.Dark), Is.EqualTo(BaseTheme.Dark));
            Assert.That(AppThemeManager.ResolveBaseTheme(appearance, () => BaseTheme.Light), Is.EqualTo(BaseTheme.Light));
            Assert.That(AppThemeManager.ResolveBaseTheme(appearance, () => null), Is.EqualTo(BaseTheme.Light));
        }

        [TestCase(AppAppearance.Light, BaseTheme.Light)]
        [TestCase(AppAppearance.Dark, BaseTheme.Dark)]
        public void ExplicitAppearanceDoesNotQueryWindows(AppAppearance appearance, BaseTheme expected)
        {
            var theme = AppThemeManager.ResolveBaseTheme(appearance, () => throw new AssertionException("Unexpected OS query"));
            Assert.That(theme, Is.EqualTo(expected));
        }
    }
}
