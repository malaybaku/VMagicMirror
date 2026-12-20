using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Xaml;

namespace Baku.VMagicMirrorConfig
{
    /// <summary>
    /// 外付けの翻訳ファイルを ResourceDictionary として読み込む。
    /// </summary>
    class LocalizationDictionaryLoader
    {
        private readonly Dictionary<string, ResourceDictionary> _dictionaries
            = new Dictionary<string, ResourceDictionary>();

        public void LoadFromDefaultLocation(Func<string, bool> isBuiltInLanguage)
        {
            _dictionaries.Clear();

            var exeDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            if (exeDir == null)
            {
                return;
            }

            var searchDir = Path.Combine(exeDir, "Localization");
            if (!Directory.Exists(searchDir))
            {
                return;
            }

            foreach (var filePath in Directory.GetFiles(searchDir))
            {
                var key = Path.GetFileNameWithoutExtension(filePath);
                if (isBuiltInLanguage(key))
                {
                    LogOutput.Instance.Write($"Localization file for built-in language '{key}' is ignored");
                    continue;
                }

                try
                {
                    var reader = new XamlXmlReader(filePath);
                    var dict = XamlServices.Load(reader) as ResourceDictionary;
                    if (dict != null)
                    {

                        _dictionaries[key] = dict;
                        LogOutput.Instance.Write("Localization file loaded: " + key);
                    }
                    else
                    {
                        LogOutput.Instance.Write("Load seems success, but Resource Dictionary was not loaded actually." + filePath);
                    }
                }
                catch (Exception ex)
                {
                    LogOutput.Instance.Write(ex);
                }
            }
        }

        public Dictionary<string, ResourceDictionary> GetLoadedDictionaries() => _dictionaries;

    }
}
