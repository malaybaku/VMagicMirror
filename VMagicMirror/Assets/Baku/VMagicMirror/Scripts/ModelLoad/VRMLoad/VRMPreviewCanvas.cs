using System;
using R3;
using UnityEngine;
using UniVRM10.Migration;
using VRM;
using Zenject;
using AllowedUser = VRM.AllowedUser;
using UssageLicense = VRM.UssageLicense;
using LicenseType = VRM.LicenseType;

namespace Baku.VMagicMirror
{
    public class VRMPreviewCanvas : MonoBehaviour
    {
        [SerializeField] private VRMPreviewCanvasView canvasPrefab = null;
    
        private VRMPreviewCanvasView _canvas;
        private LanguageSettingRepository _language;
        private IDisposable _languageSubscription;

        private string _otherPermissionUrl = "";
        private string _otherLicenseUrl = "";

        [Inject]
        public void Initialize(LanguageSettingRepository language)
        {
            _language = language;
        }

        private void CreateCanvasIfNotExist()
        {
            if (_canvas != null)
            {
                return;
            }
            
            _canvas = Instantiate(canvasPrefab, transform);
            _canvas.UISupport
                .ButtonOpenOtherPermissionUrl
                .onClick
                .AddListener(() => Application.OpenURL(_otherPermissionUrl));
            _canvas.UISupport
                .ButtonOpenOtherLicenseUrl
                .onClick
                .AddListener(() => Application.OpenURL(_otherLicenseUrl));
        }

        public void Show(Vrm0Meta meta, Texture2D thumbnail)
        {
            CreateCanvasIfNotExist();
            
            _otherPermissionUrl = meta.otherPermissionUrl ?? "";
            _otherLicenseUrl = meta.otherLicenseUrl ?? "";
            _canvas.UISupport.ButtonOpenOtherPermissionUrl.interactable = !string.IsNullOrEmpty(_otherPermissionUrl);
            _canvas.UISupport.ButtonOpenOtherLicenseUrl.interactable = !string.IsNullOrEmpty(_otherLicenseUrl);

            //サムネが無いVRMをロードするとき、前回のサムネが残っちゃうのを防ぐ
            _canvas.UISupport.ResetThumbnail();
            
            _languageSubscription?.Dispose();
            _languageSubscription = _language.Language.Subscribe(name =>
            {
                _canvas.UISupport.ApplyLanguage(name, _canvas.PreviewUI);
                // v0.3 copies the current selection strings into the labels when setMeta is called.
                var oldMeta = CreateOldMetaObject(meta, thumbnail);
                _canvas.PreviewUI.setMeta(oldMeta);
                Destroy(oldMeta);
            });
            _canvas.gameObject.SetActive(true);
        }
        
        public void Hide()
        {
            _languageSubscription?.Dispose();
            _languageSubscription = null;
            if (_canvas != null)
            {
                _canvas.gameObject.SetActive(false);
            }
        }

        private void OnDestroy() => _languageSubscription?.Dispose();

        private static VRMMetaObject CreateOldMetaObject(Vrm0Meta meta, Texture2D thumbnail)
        {
            var result = ScriptableObject.CreateInstance<VRMMetaObject>();
            result.Thumbnail = thumbnail;

            //NOTE: ExporterVersionないが、まあ不要ということで…
            result.ExporterVersion = "";
            result.Title = meta.title;
            result.Version = meta.version;
            result.Author = meta.author;
            result.ContactInformation = meta.contactInformation;
            result.Reference = meta.reference;
            result.AllowedUser = (AllowedUser) meta.allowedUser;
            result.ViolentUssage = meta.violentUsage ? UssageLicense.Allow : UssageLicense.Disallow;
            result.SexualUssage = meta.sexualUsage ? UssageLicense.Allow : UssageLicense.Disallow;
            result.CommercialUssage = meta.commercialUsage ? UssageLicense.Allow : UssageLicense.Disallow;

            result.OtherPermissionUrl = meta.otherPermissionUrl;

            result.LicenseType = (LicenseType) meta.licenseType;
            result.OtherLicenseUrl = meta.otherLicenseUrl;

            return result;
        }
        
    }
}
