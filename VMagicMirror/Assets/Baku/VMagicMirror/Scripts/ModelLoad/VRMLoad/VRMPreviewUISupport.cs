using UnityEngine;
using UnityEngine.UI;
using VRMLoader;

namespace Baku.VMagicMirror
{
    public class VRMPreviewUISupport : MonoBehaviour
    {
        [SerializeField] private UiTextDictionarySet dictionaries;
        [SerializeField] private UiFontSet fonts;
        [SerializeField] private Text headlineLabel;
        [SerializeField] private Text modelNameLabel;
        [SerializeField] private Text versionLabel;
        [SerializeField] private Text authorLabel;
        [SerializeField] private Text contactLabel;
        [SerializeField] private Text referencesLabel;
        [SerializeField] private Text avatarUsersLabel;
        [SerializeField] private Text violentExpressionsLabel;
        [SerializeField] private Text sexualExpressionsLabel;
        [SerializeField] private Text commercialUseLabel;
        [SerializeField] private Text otherPermissionsLabel;
        [SerializeField] private Text distributionLicenseLabel;
        [SerializeField] private Text otherLicenseConditionsLabel;
        [SerializeField] private Text openPermissionUrlLabel;
        [SerializeField] private Text openLicenseUrlLabel;

        [SerializeField]
        private RawImage thumbnailImage = null;

        [SerializeField]
        private Button buttonOpenOtherPermissionUrl = null;

        [SerializeField]
        private Button buttonOpenOtherLicenseUrl = null;

        public Button ButtonOpenOtherPermissionUrl => buttonOpenOtherPermissionUrl;
        public Button ButtonOpenOtherLicenseUrl => buttonOpenOtherLicenseUrl;

        public void ApplyLanguage(string name, VRMPreviewUI preview)
        {
            var font = fonts.GetLegacyFont(name);
            foreach (var label in GetComponentsInChildren<Text>(true))
            {
                label.font = font;
            }

            var texts = dictionaries.ForLanguage(name);
            headlineLabel.text = texts[UiTextKeys.Vrm0.ModelDetails];
            modelNameLabel.text = texts[UiTextKeys.Vrm0.ModelName];
            versionLabel.text = texts[UiTextKeys.Vrm0.Version];
            authorLabel.text = texts[UiTextKeys.Vrm0.Author];
            contactLabel.text = texts[UiTextKeys.Vrm0.Contact];
            referencesLabel.text = texts[UiTextKeys.Vrm0.References];
            avatarUsersLabel.text = texts[UiTextKeys.Vrm0.AvatarUsers];
            violentExpressionsLabel.text = texts[UiTextKeys.Vrm0.ViolentExpressions];
            sexualExpressionsLabel.text = texts[UiTextKeys.Vrm0.SexualExpressions];
            commercialUseLabel.text = texts[UiTextKeys.Vrm0.CommercialUse];
            otherPermissionsLabel.text = texts[UiTextKeys.Vrm0.OtherPermissions];
            distributionLicenseLabel.text = texts[UiTextKeys.Vrm0.DistributionLicense];
            otherLicenseConditionsLabel.text = texts[UiTextKeys.Vrm0.OtherLicenseConditions];
            openPermissionUrlLabel.text = texts[UiTextKeys.Vrm0.OpenUrl];
            openLicenseUrlLabel.text = texts[UiTextKeys.Vrm0.OpenUrl];

            // VRMLoaderUI v0.3 indexes these arrays by VRM.AllowedUser, UssageLicense and LicenseType.
            preview.SetSelectionText(new VRMPreviewLocale.Selections
            {
                PermissionAct = new[]
                {
                    texts[UiTextKeys.Vrm0.OnlyAuthor],
                    texts[UiTextKeys.Vrm0.LicensedUsers],
                    texts[UiTextKeys.Vrm0.Everyone],
                },
                PermissionUsage = new[]
                {
                    texts[UiTextKeys.Vrm0.Prohibited],
                    texts[UiTextKeys.Vrm0.Permitted],
                },
                LicenseType = new[]
                {
                    texts[UiTextKeys.Vrm0.RedistributionProhibited],
                    texts[UiTextKeys.Vrm0.CC0],
                    texts[UiTextKeys.Vrm0.CC_BY],
                    texts[UiTextKeys.Vrm0.CC_BY_NC],
                    texts[UiTextKeys.Vrm0.CC_BY_SA],
                    texts[UiTextKeys.Vrm0.CC_BY_NC_SA],
                    texts[UiTextKeys.Vrm0.CC_BY_ND],
                    texts[UiTextKeys.Vrm0.CC_BY_NC_ND],
                    texts[UiTextKeys.Vrm0.OtherLicense],
                },
            });
        }

        public void ResetThumbnail()
        {
            thumbnailImage.texture = null;
        }

    }
}
