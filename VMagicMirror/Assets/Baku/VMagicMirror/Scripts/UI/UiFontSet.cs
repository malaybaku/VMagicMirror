using TMPro;
using UnityEngine;

namespace Baku.VMagicMirror
{
    public class UiFontSet : ScriptableObject
    {
        [SerializeField] private TMP_FontAsset japanese;
        [SerializeField] private TMP_FontAsset simplifiedChinese;
        [SerializeField] private TMP_FontAsset traditionalChinese;

        private TMP_FontAsset ForLanguage(string language) =>
            language switch
            {
                "Chinese_Simplified" or "Korean" => simplifiedChinese,
                "Chinese_Traditional" => traditionalChinese,
                _ => japanese,
            };

        public Font GetLegacyFont(string language) => ForLanguage(language).sourceFontFile;

        public void Apply(Component root, string language)
        {
            var font = ForLanguage(language);
            foreach (var label in root.GetComponentsInChildren<TMP_Text>(true))
            {
                if (label.font == japanese || label.font == simplifiedChinese || label.font == traditionalChinese)
                {
                    label.font = font;
                }
            }
        }
    }
}
