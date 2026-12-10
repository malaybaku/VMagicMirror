using System.Globalization;
using NUnit.Framework;

namespace Baku.VMagicMirrorConfig.Test
{
    public class LanguageSelectorTests
    {
        [TestCase("ja-JP", "Japanese")]
        [TestCase("en-GB", "English")]
        [TestCase("ko-KR", "Korean")]
        [TestCase("es-MX", "Spanish")]
        [TestCase("zh-CN", "Chinese_Simplified")]
        [TestCase("zh-SG", "Chinese_Simplified")]
        [TestCase("zh-TW", "Chinese_Traditional")]
        [TestCase("zh-HK", "Chinese_Traditional")]
        [TestCase("zh-MO", "Chinese_Traditional")]
        [TestCase("zh-Hant-CN", "Chinese_Traditional")]
        [TestCase("zh-Hans-TW", "Chinese_Simplified")]
        [TestCase("zh", "Chinese_Simplified")]
        [TestCase("fr-FR", "English")]
        [TestCase("", "English")]
        public void SelectsBuiltInDictionaryForUiCulture(string culture, string expected)
        {
            Assert.That(LanguageSelector.GetDefaultLanguage(CultureInfo.GetCultureInfo(culture)), Is.EqualTo(expected));
        }

        [SetCulture("ja-JP")]
        [SetUICulture("ko-KR")]
        [TestCase(null, "Korean")]
        [TestCase("", "Korean")]
        [TestCase("MissingDictionary", "Korean")]
        [TestCase("English", "English")]
        public void ResolvesSavedLanguageBeforeWindowsDisplayLanguage(string savedLanguage, string expected)
        {
            Assert.That(LanguageSelector.Instance.ResolveStartupLanguage(savedLanguage), Is.EqualTo(expected));
        }
    }
}
