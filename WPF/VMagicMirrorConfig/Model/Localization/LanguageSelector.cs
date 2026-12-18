using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Windows;

namespace Baku.VMagicMirrorConfig
{
    class LanguageSelector : NotifiableBase
    {
        //NOTE: 外部ファイルで他の名前も指定できることに注意
        public const string LangNameJapanese = "Japanese";
        public const string LangNameEnglish = "English";
        private const string LangNameChineseSimplified = "Chinese_Simplified";
        private const string LangNameChineseTraditional = "Chinese_Traditional";
        private const string LangNameKorean = "Korean";
        private const string LangNameSpanish = "Spanish";

        private static readonly Dictionary<string, string> BuiltInCultureTags = new(StringComparer.Ordinal)
        {
            [LangNameJapanese] = "ja",
            [LangNameEnglish] = "en",
            [LangNameChineseSimplified] = "zh-Hans",
            [LangNameChineseTraditional] = "zh-Hant",
            [LangNameKorean] = "ko",
            [LangNameSpanish] = "es",
        };

        internal static string GetDefaultLanguage(CultureInfo uiCulture)
        {
            for (var culture = uiCulture; culture.Name.Length > 0; culture = culture.Parent)
            {
                foreach (var (languageName, tag) in BuiltInCultureTags)
                {
                    if (string.Equals(culture.Name, tag, StringComparison.OrdinalIgnoreCase))
                    {
                        return languageName;
                    }
                }

                // 字体を特定できない中国語は簡体字を使う。
                if (culture.Name == "zh")
                {
                    return LangNameChineseSimplified;
                }
            }
            return LangNameEnglish;
        }

        public string ResolveStartupLanguage(string? savedLanguageName) =>
            !string.IsNullOrEmpty(savedLanguageName) && IsValidLanguageName(savedLanguageName)
                ? savedLanguageName
                : GetDefaultLanguage(CultureInfo.CurrentUICulture);

        private static LanguageSelector? _instance;
        public static LanguageSelector Instance => _instance ??= new LanguageSelector();
        private LanguageSelector() 
        {
            AvailableLanguageNames = new ReadOnlyObservableCollection<string>(_availableLanguageNames);
        }

        private IMessageSender? _sender = null;
        private readonly LocalizationDictionaryLoader _dictionaryLoader = new LocalizationDictionaryLoader();

        /// <summary>
        /// <see cref="LanguageName"/>が変化すると発火します。
        /// </summary>
        /// <remarks>
        /// 切り替わったあとの言語名は現状では不要。LocalizedStringで文字列取得する分には関知不要なため。
        /// </remarks>
        public event Action? LanguageChanged;

        private readonly ObservableCollection<string> _availableLanguageNames = new(BuiltInCultureTags.Keys);
        public ReadOnlyObservableCollection<string> AvailableLanguageNames { get; }

        private string _languageName = "";
        public string LanguageName
        {
            get => _languageName;
            set
            {
                if (_languageName != value && IsValidLanguageName(value))
                {
                    _languageName = value;
                    SetLanguage(LanguageName);
                    LanguageChanged?.Invoke();
                    //NOTE: Bindingしたい人向け
                    RaisePropertyChanged();
                }
            }
        }

        public void Initialize(IMessageSender sender)
        {
            _sender = sender;
            _dictionaryLoader.LoadFromDefaultLocation(BuiltInCultureTags.ContainsKey);
            ApplyFallbackLocalize();

            foreach (var langName in _dictionaryLoader
                .GetLoadedDictionaries()
                .Keys
                //NOTE: 順番が不変じゃなくなってると嫌なので、名前順で不変にしておく
                .OrderBy(v => v)
                .ToArray()
                )
            {
                _availableLanguageNames.Add(langName);
            }
        }

        private bool IsValidLanguageName(string languageName)
        {
            return
                BuiltInCultureTags.ContainsKey(languageName) ||
                _dictionaryLoader.GetLoadedDictionaries().ContainsKey(languageName);
        }

        private void SetLanguage(string languageName)
        {
            var dict = languageName switch
            {
                LangNameEnglish => EnglishDictionary,
                _ when BuiltInCultureTags.ContainsKey(languageName) => LoadBuiltInDictionary(languageName),
                _ => _dictionaryLoader.GetLoadedDictionaries()[languageName],
            };

            Application.Current.Resources.MergedDictionaries[0] = dict;
            _sender?.SendMessage(MessageFactory.Language(languageName));
        }

        private static ResourceDictionary LoadBuiltInDictionary(string languageName) => new()
        {
            Source = new Uri($"/VMagicMirrorConfig;component/Resources/{languageName}.xaml", UriKind.Relative),
        };

        private ResourceDictionary? _englishDictionary;
        private ResourceDictionary EnglishDictionary => _englishDictionary ??= LoadBuiltInDictionary(LangNameEnglish);

        internal string GetEnglishString(string key) => (string)EnglishDictionary[key];

        /// <summary>
        /// 外付け辞書に不足しているキーを英語で補填する。
        /// </summary>
        private void ApplyFallbackLocalize()
        {
            var externalDictionaries = _dictionaryLoader.GetLoadedDictionaries();
            if (externalDictionaries.Count == 0)
            {
                return;
            }

            var englishDict = EnglishDictionary;
            var englishDictKeys = englishDict.Keys.Cast<string>().ToHashSet();

            foreach (var pair in externalDictionaries)
            {
                bool missingKeyFound = false;
                var d = pair.Value;
                var targetKeys = d.Keys.Cast<string>().ToHashSet();
                //NOTE: このExceptが重い気がするが、リソースディクショナリの仕様上こうするしかなさそうなので頑張らないでおく
                foreach (var fallbackKey in englishDictKeys.Except(targetKeys))
                {
                    d[fallbackKey] = englishDict[fallbackKey];

                    //全部指摘してもくどいので、各言語についてローカライズ漏れは最大1箇所だけの指摘に留める
                    if (!missingKeyFound)
                    {
                        missingKeyFound = true;
                        LogOutput.Instance.Write($"Localization '{pair.Key}' does not have key '{fallbackKey}'.");
                    }
                }
            }
        }
    }
}
