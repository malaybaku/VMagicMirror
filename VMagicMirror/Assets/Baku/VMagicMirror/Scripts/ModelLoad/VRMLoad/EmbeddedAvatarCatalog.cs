using System;
using System.Linq;
using UnityEngine;

namespace Baku.VMagicMirror
{
    [CreateAssetMenu(menuName = "VMagicMirror/Embedded Avatar Catalog")]
    public class EmbeddedAvatarCatalog : ScriptableObject
    {
        public EmbeddedAvatarList avatars = new();
    }

    [Serializable]
    public class EmbeddedAvatarList
    {
        [SerializeField] private EmbeddedAvatar[] entries = Array.Empty<EmbeddedAvatar>();
        public System.Collections.Generic.IEnumerable<EmbeddedAvatar> Available =>
            entries.Where(entry => entry != null && entry.model && !string.IsNullOrEmpty(entry.info?.id));
    }

    [Serializable]
    public class EmbeddedAvatar
    {
        public EmbeddedAvatarInfo info;
        public TextAsset model;
        public bool isMouv;
#if UNITY_EDITOR
        [Tooltip("Optional PNG for the control panel. Exported as <id>.png.")]
        public Texture2D thumbnail;
#endif
    }

    // Only these fields are published to the control panel.
    [Serializable]
    public class EmbeddedAvatarInfo
    {
        public string id;
        public string displayName;
        public string author;
        public string license;
        public string sourceUrl;
    }
}
