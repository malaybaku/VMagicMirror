#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using NUnit.Framework;

namespace Baku.VMagicMirrorConfig.Test
{
    public class LocalizationDictionaryTests
    {
        private const string DictionaryPrefix = "LocalizationDictionaries.";
        private const string EnglishDictionary = DictionaryPrefix + "English.xaml";
        private static readonly XName KeyAttribute = XName.Get("Key", "http://schemas.microsoft.com/winfx/2006/xaml");

        private static IEnumerable<TestCaseData> Dictionaries()
        {
            return typeof(LocalizationDictionaryTests).Assembly.GetManifestResourceNames()
                .Where(name => name.StartsWith(DictionaryPrefix, StringComparison.Ordinal))
                .OrderBy(name => name, StringComparer.Ordinal)
                .Select(name => new TestCaseData(name).SetName(
                    $"LocalizationKeys({name.Substring(DictionaryPrefix.Length)})"));
        }

        [Test]
        public void EveryGuideStepHasATitle()
        {
            var keys = ReadKeys(EnglishDictionary);
            foreach (var step in Enum.GetValues<GuideStep>())
            {
                var titleKey = step == GuideStep.Welcome ? "Guide_Welcome" : "Guide_Title_" + step;
                Assert.That(keys, Does.Contain(titleKey));
            }
        }

        [TestCaseSource(nameof(Dictionaries))]
        public void KeysMatchEnglish(string dictionaryName)
        {
            var englishKeys = ReadKeys(EnglishDictionary);
            var keys = dictionaryName == EnglishDictionary ? englishKeys : ReadKeys(dictionaryName);
            var missing = englishKeys.Except(keys, StringComparer.Ordinal);
            var extra = keys.Except(englishKeys, StringComparer.Ordinal);
            var duplicates = keys.GroupBy(key => key, StringComparer.Ordinal)
                .Where(group => group.Count() > 1)
                .Select(group => group.Key);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(missing, Is.Empty, "Missing keys");
                Assert.That(extra, Is.Empty, "Extra keys");
                Assert.That(duplicates, Is.Empty, "Duplicate keys");
            }
        }

        private static string[] ReadKeys(string dictionaryName)
        {
            using var stream = typeof(LocalizationDictionaryTests).Assembly.GetManifestResourceStream(dictionaryName);
            Assert.That(stream, Is.Not.Null, $"Missing embedded dictionary: {dictionaryName}");

            var keys = XDocument.Load(stream!).Root!.Elements()
                .Select(element => (string?)element.Attribute(KeyAttribute))
                .ToArray();
            Assert.That(keys, Is.Not.Empty, $"No resource entries in {dictionaryName}");
            Assert.That(keys, Has.None.Matches<string?>(string.IsNullOrEmpty),
                $"Resource entry without x:Key in {dictionaryName}");
            return keys.Select(key => key!).ToArray();
        }
    }
}
