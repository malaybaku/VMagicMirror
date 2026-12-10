using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using Baku.VMagicMirror;
using NUnit.Framework;

namespace Baku.VMagicMirrorConfig.Test
{
    public class UnityUiTextDictionaryTests
    {
        private const string Prefix = "UnityUiText.";

        [Test]
        public void KeyConstantsMatchEnglish()
        {
            // Reflect over the key groups so Rider's usages point to the UI that displays each label.
            var constants = typeof(UiTextKeys).GetNestedTypes()
                .SelectMany(group => group.GetFields(BindingFlags.Public | BindingFlags.Static))
                .Where(field => field.IsLiteral && field.FieldType == typeof(string))
                .Select(field => (string)field.GetRawConstantValue())
                .ToArray();
            Assert.That(constants, Is.EquivalentTo(ReadKeys(Prefix + "English.json")));
        }

        private static IEnumerable<string> Dictionaries()
        {
            var resources = typeof(UnityUiTextDictionaryTests).Assembly.GetManifestResourceNames();
            const string wpfPrefix = "LocalizationDictionaries.";
            var required = resources.Where(name => name.StartsWith(wpfPrefix, StringComparison.Ordinal))
                .Select(name => name.Substring(wpfPrefix.Length))
                .Select(file => Prefix + Path.ChangeExtension(file, ".json"));
            return required.Union(resources.Where(name => name.StartsWith(Prefix, StringComparison.Ordinal)),
                StringComparer.Ordinal);
        }

        [TestCaseSource(nameof(Dictionaries))]
        public void DictionaryKeysMatchEnglish(string name) =>
            Assert.That(ReadKeys(name), Is.EquivalentTo(ReadKeys(Prefix + "English.json")));

        private static string[] ReadKeys(string name)
        {
            using var stream = typeof(UnityUiTextDictionaryTests).Assembly.GetManifestResourceStream(name);
            Assert.That(stream, Is.Not.Null, $"Missing dictionary: {name}");
            using var document = JsonDocument.Parse(stream);
            var entries = document.RootElement.EnumerateObject().ToArray();
            Assert.That(entries, Is.Not.Empty, name);
            foreach (var entry in entries)
            {
                Assert.That(entry.Value.ValueKind, Is.EqualTo(JsonValueKind.String), $"{name}: {entry.Name}");
                Assert.That(string.IsNullOrWhiteSpace(entry.Value.GetString()), Is.False, $"{name}: {entry.Name}");
            }
            var keys = entries.Select(entry => entry.Name).ToArray();
            Assert.That(keys, Is.Unique, $"Duplicate key in {name}");
            return keys;
        }
    }
}
