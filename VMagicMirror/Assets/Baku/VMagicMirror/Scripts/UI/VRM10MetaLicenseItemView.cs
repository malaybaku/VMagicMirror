using System.Collections.Generic;
using TMPro;
using R3;
using UnityEngine;
using UnityEngine.UI;

namespace Baku.VMagicMirror
{
    public class VRM10MetaLicenseItemView : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI noneText = null;
        [SerializeField] private TextMeshProUGUI openUrlLabel = null;
        [SerializeField] private Button openUrlButton = null;
        [SerializeField] private TextMeshProUGUI urlText = null;

        //NOTE: 勝手にApplication.OpenUrlしてもそんなに害はないが、いちおうMetaViewControllerに読ます
        public Observable<string> OpenUrlRequested => openUrlButton
            .OnClickAsObservable()
            .Select(_ => urlText.text);

        public void SetUrl(string url, IReadOnlyDictionary<string, string> texts)
        {
            noneText.text = texts[UiTextKeys.Vrm10.None];
            openUrlLabel.text = texts[UiTextKeys.Vrm10.OpenUrl];
            if (string.IsNullOrEmpty(url))
            {
                urlText.gameObject.SetActive(false);
                openUrlButton.gameObject.SetActive(false);
                noneText.gameObject.SetActive(true);
            }
            else
            {
                urlText.text = url;
                urlText.gameObject.SetActive(true);
                openUrlButton.gameObject.SetActive(true);
                noneText.gameObject.SetActive(false);
            }
        }
    }
}
