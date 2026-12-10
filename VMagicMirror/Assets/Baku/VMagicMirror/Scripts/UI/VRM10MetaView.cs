using System;
using System.Collections.Generic;
using TMPro;
using UniGLTF.Extensions.VRMC_vrm;
using R3;
using UnityEngine;
using UnityEngine.UI;

namespace Baku.VMagicMirror
{
    /// <summary> VRM1.0用のメタ情報を表示するUI </summary>
    public class VRM10MetaView : MonoBehaviour
    {
        [Serializable]
        class Headers
        {
            //要らんものはprefab側でobjectを消したりしてもよい
            [SerializeField] private TextMeshProUGUI title;
            [SerializeField] private TextMeshProUGUI version;
            [SerializeField] private TextMeshProUGUI authors;
            [SerializeField] private TextMeshProUGUI copyright;
            [SerializeField] private TextMeshProUGUI contactInformation;
            [SerializeField] private TextMeshProUGUI references;
            [SerializeField] private TextMeshProUGUI thirdPartyLicenses;
            [SerializeField] private TextMeshProUGUI licenseUrl;
            [SerializeField] private TextMeshProUGUI usageHeader;
            [SerializeField] private TextMeshProUGUI avatarPermission;
            [SerializeField] private TextMeshProUGUI allowExcessiveViolentUsage;
            [SerializeField] private TextMeshProUGUI allowExcessiveSexualUsage;
            [SerializeField] private TextMeshProUGUI allowPoliticalOrReligiousUsage;
            [SerializeField] private TextMeshProUGUI allowAntisocialOrHateUsage;
            [SerializeField] private TextMeshProUGUI creditNotation;
            [SerializeField] private TextMeshProUGUI allowRedistribution;
            [SerializeField] private TextMeshProUGUI modification;
            [SerializeField] private TextMeshProUGUI commercialUsage;
            [SerializeField] private TextMeshProUGUI otherLicenseUrl;

            [SerializeField] private TextMeshProUGUI licenseUrls;
            [SerializeField] private TextMeshProUGUI noImage;

            public void SetLabels(IReadOnlyDictionary<string, string> texts)
            {
                title.text = texts[UiTextKeys.Vrm10.Title];
                version.text = texts[UiTextKeys.Vrm10.Version];
                authors.text = texts[UiTextKeys.Vrm10.Authors];
                copyright.text = texts[UiTextKeys.Vrm10.Copyright];
                contactInformation.text = texts[UiTextKeys.Vrm10.ContactInformation];
                references.text = texts[UiTextKeys.Vrm10.References];
                thirdPartyLicenses.text = texts[UiTextKeys.Vrm10.ThirdPartyLicenses];
                licenseUrl.text = texts[UiTextKeys.Vrm10.LicenseUrl];
                usageHeader.text = texts[UiTextKeys.Vrm10.UsageHeader];
                avatarPermission.text = texts[UiTextKeys.Vrm10.AvatarPermission];
                allowExcessiveViolentUsage.text = texts[UiTextKeys.Vrm10.AllowExcessiveViolentUsage];
                allowExcessiveSexualUsage.text = texts[UiTextKeys.Vrm10.AllowExcessiveSexualUsage];
                allowPoliticalOrReligiousUsage.text = texts[UiTextKeys.Vrm10.AllowPoliticalOrReligiousUsage];
                allowAntisocialOrHateUsage.text = texts[UiTextKeys.Vrm10.AllowAntisocialOrHateUsage];
                commercialUsage.text = texts[UiTextKeys.Vrm10.CommercialUsage];
                creditNotation.text = texts[UiTextKeys.Vrm10.CreditNotation];
                allowRedistribution.text = texts[UiTextKeys.Vrm10.AllowRedistribution];
                modification.text = texts[UiTextKeys.Vrm10.Modification];
                otherLicenseUrl.text = texts[UiTextKeys.Vrm10.OtherLicenseUrl];
                licenseUrls.text = texts[UiTextKeys.Vrm10.LicenseUrls];
                noImage.text = texts[UiTextKeys.Vrm10.NoImage];
            }
        }

        [Serializable]
        class Inputs
        {
            [SerializeField] private TextMeshProUGUI title;
            [SerializeField] private TextMeshProUGUI version;
            [SerializeField] private TextMeshProUGUI authors;
            [SerializeField] private TextMeshProUGUI copyright;
            [SerializeField] private TextMeshProUGUI contactInformation;
            [SerializeField] private TextMeshProUGUI references;

            [SerializeField] private TextMeshProUGUI avatarPermission;
            [SerializeField] private TextMeshProUGUI allowExcessiveViolentUsage;
            [SerializeField] private TextMeshProUGUI allowExcessiveSexualUsage;
            [SerializeField] private TextMeshProUGUI allowPoliticalOrReligiousUsage;
            [SerializeField] private TextMeshProUGUI allowAntisocialOrHateUsage;
            [SerializeField] private TextMeshProUGUI creditNotation;
            [SerializeField] private TextMeshProUGUI allowRedistribution;
            [SerializeField] private TextMeshProUGUI modification;
            [SerializeField] private TextMeshProUGUI commercialUsage;

            [SerializeField] private VRM10MetaLicenseItemView licenseUrlItem;
            [SerializeField] private VRM10MetaLicenseItemView thirdPartyLicenseUrlItem;
            [SerializeField] private VRM10MetaLicenseItemView otherLicenseUrlItem;

            public Observable<string> OpenUrlRequested => Observable.Merge(
                licenseUrlItem.OpenUrlRequested,
                thirdPartyLicenseUrlItem.OpenUrlRequested,
                otherLicenseUrlItem.OpenUrlRequested
            );

            public void Update(Meta meta, IReadOnlyDictionary<string, string> texts)
            {
                title.text = meta.Name;
                version.text = meta.Version;
                authors.text = string.Join(", ", meta.Authors);
                copyright.text = meta.CopyrightInformation ?? "";
                contactInformation.text = meta.ContactInformation ?? "";
                references.text = (meta.References != null && meta.References.Count > 0)
                    ? string.Join(", ", meta.References)
                    : "";
                
                avatarPermission.text = texts[GetAvatarPermissionKey(meta.AvatarPermission)];
                SetUsage(allowExcessiveViolentUsage, meta.AllowExcessivelyViolentUsage == true, texts);
                SetUsage(allowExcessiveSexualUsage, meta.AllowExcessivelySexualUsage == true, texts);
                SetUsage(allowPoliticalOrReligiousUsage, meta.AllowPoliticalOrReligiousUsage == true, texts);
                SetUsage(allowAntisocialOrHateUsage, meta.AllowAntisocialOrHateUsage == true, texts);

                creditNotation.text = texts[meta.CreditNotation == CreditNotationType.required
                    ? UiTextKeys.Vrm10.Required
                    : UiTextKeys.Vrm10.Unnecessary];
                SetUsage(allowRedistribution, meta.AllowRedistribution == true, texts);
                commercialUsage.text = texts[GetCommercialUsageKey(meta.CommercialUsage)];
                modification.text = texts[GetModificationPermissionKey(meta.Modification)];
                
                licenseUrlItem.SetUrl(meta.LicenseUrl, texts);
                thirdPartyLicenseUrlItem.SetUrl(meta.ThirdPartyLicenses, texts);
                otherLicenseUrlItem.SetUrl(meta.OtherLicenseUrl, texts);
            }

            private static readonly Color _allowedColor = new Color(3 / 255f, 175 / 255f, 122 / 255f);
            private static readonly Color _prohibitedColor = new Color(1f, 75 / 255f, 0f);

            private static void SetUsage(TextMeshProUGUI label, bool allowed, IReadOnlyDictionary<string, string> texts)
            {
                label.text = texts[allowed ? UiTextKeys.Vrm10.Allowed : UiTextKeys.Vrm10.Prohibited];
                label.color = allowed ? _allowedColor : _prohibitedColor;
            }

            private static string GetAvatarPermissionKey(AvatarPermissionType type) =>
                type switch
                {
                    AvatarPermissionType.everyone => UiTextKeys.Vrm10.Everyone,
                    AvatarPermissionType.onlySeparatelyLicensedPerson => UiTextKeys.Vrm10.OnlyLicensedPerson,
                    _ => UiTextKeys.Vrm10.OnlyAuthor,
                };

            private static string GetCommercialUsageKey(CommercialUsageType type) =>
                type switch
                {
                    CommercialUsageType.personalProfit => UiTextKeys.Vrm10.PersonalProfit,
                    CommercialUsageType.corporation => UiTextKeys.Vrm10.Corporation,
                    _ => UiTextKeys.Vrm10.PersonalNonProfit,
                };

            private static string GetModificationPermissionKey(ModificationType type) =>
                type switch
                {
                    ModificationType.allowModificationRedistribution => UiTextKeys.Vrm10.ModifyAndRedistribute,
                    ModificationType.allowModification => UiTextKeys.Vrm10.ModifyOnly,
                    _ => UiTextKeys.Vrm10.ModificationProhibited,
                };
        }

        [SerializeField] private UiTextDictionarySet dictionaries;
        [SerializeField] private UiFontSet fonts;
        [SerializeField] private Headers headers;
        [SerializeField] private Inputs inputs;
        [SerializeField] private RawImage thumbnailImage;

        private IReadOnlyDictionary<string, string> _texts;
        private Meta _meta = null;

        public Observable<string> OpenUrlRequested => inputs.OpenUrlRequested;

        public void SetMeta(Meta metaData)
        {
            _meta = metaData;
            inputs.Update(metaData, _texts);
        }

        //nullも許可: テクスチャの破棄直前にはnullが来るのを期待
        public void SetThumbnail(Texture2D thumbnail)
        {
            thumbnailImage.texture = thumbnail;
            thumbnailImage.gameObject.SetActive(thumbnail != null);
        }

        public void SetLanguage(string languageName)
        {
            fonts.Apply(this, languageName);
            _texts = dictionaries.ForLanguage(languageName);
            headers.SetLabels(_texts);
            if (_meta != null)
            {
                inputs.Update(_meta, _texts);
            }
        }

        public void SetActive(bool active) => gameObject.SetActive(active);
    }
}
