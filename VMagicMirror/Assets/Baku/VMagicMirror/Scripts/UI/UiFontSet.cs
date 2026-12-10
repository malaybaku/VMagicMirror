using TMPro;
using UnityEngine;

namespace Baku.VMagicMirror
{
    public class UiFontSet : ScriptableObject
    {
        [SerializeField] private TMP_FontAsset japanese;
        [SerializeField] private TMP_FontAsset simplifiedChinese;
        [SerializeField] private TMP_FontAsset traditionalChinese;

        public void Apply(Component root, string language)
        {
            var font = language switch
            {
                "Chinese_Simplified" or "Korean" => simplifiedChinese,
                "Chinese_Traditional" => traditionalChinese,
                _ => japanese,
            };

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
