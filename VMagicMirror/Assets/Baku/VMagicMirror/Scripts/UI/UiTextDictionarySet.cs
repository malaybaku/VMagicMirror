using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

namespace Baku.VMagicMirror
{
    [CreateAssetMenu(menuName = "VMagicMirror/UI Text Dictionary Set")]
    public sealed class UiTextDictionarySet : ScriptableObject
    {
        [SerializeField] private TextAsset[] dictionaries;
        private Dictionary<string, Dictionary<string, string>> _languages;

        public IReadOnlyDictionary<string, string> ForLanguage(string languageName)
        {
            _languages ??= LoadDictionaries();
            return _languages.TryGetValue(languageName, out var texts) ? texts : _languages["English"];
        }

        private Dictionary<string, Dictionary<string, string>> LoadDictionaries()
        {
            var languages = new Dictionary<string, Dictionary<string, string>>();
            foreach (var asset in dictionaries)
            {
                languages.Add(asset.name, JsonConvert.DeserializeObject<Dictionary<string, string>>(asset.text));
            }
            return languages;
        }
    }
}
