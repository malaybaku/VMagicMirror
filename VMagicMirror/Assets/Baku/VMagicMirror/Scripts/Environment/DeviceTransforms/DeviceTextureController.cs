using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Zenject;
using Object = UnityEngine.Object;

namespace Baku.VMagicMirror
{
    // ProviderのAwakeからも取得されるため、マテリアルの生成と起動時の画像適用を分ける。
    public sealed class DeviceTextureController : PresenterBase
    {
        private readonly IMessageReceiver _receiver;
        private readonly MangaParticleView _manga;
        private readonly Dictionary<DeviceTexture, Material> _materials = new();
        private readonly Dictionary<DeviceTexture, Texture> _defaults = new();
        private readonly Dictionary<DeviceTexture, Texture2D> _custom = new();

        [Inject]
        public DeviceTextureController(IMessageReceiver receiver, MangaParticleView manga)
        {
            _receiver = receiver;
            _manga = manga;
        }

        public override void Initialize()
        {
            foreach (DeviceTexture type in Enum.GetValues(typeof(DeviceTexture)))
            {
                Reload(type);
            }

            _receiver.AssignQueryHandler(VmmCommands.ReloadDeviceTexture, query =>
            {
                var type = (DeviceTexture)query.ToInt();
                query.Result = Reload(type).ToString();
            });
            _receiver.AssignCommandHandler(VmmCommands.SetDeviceTextureColor, command =>
            {
                var values = command.ToIntArray();
                if (values.Length == 2 && _materials.TryGetValue((DeviceTexture)values[0], out var material))
                {
                    material.color = ToColor(values[1]);
                }
            });
        }

        public Material GetMaterial(DeviceTexture type)
        {
            if (_materials.TryGetValue(type, out var material))
            {
                return material;
            }

            var name = type == DeviceTexture.ArcadeStick ? "ArcadeStickItem" : type.ToString();
            material = new Material(Resources.Load<Material>("Materials/" + name));
            material.color = ToColor(type.DefaultRgb(false));
            _materials.Add(type, material);
            _defaults.Add(type, material.mainTexture);
            return material;
        }

        private bool Reload(DeviceTexture type)
        {
            Texture2D next = null;
            try
            {
                var path = SpecialFiles.GetTextureReplacementPath(type.FileName());
                if (File.Exists(path))
                {
                    var bytes = File.ReadAllBytes(path);
                    next = new Texture2D(2, 2, TextureFormat.RGBA32, type.IsManga());
                    if (!next.LoadImage(bytes, true))
                    {
                        throw new InvalidDataException(path);
                    }
                }

                if (type.IsManga())
                {
                    _manga.SetTexture(type, next);
                }
                else
                {
                    var material = GetMaterial(type);
                    material.mainTexture = next != null ? next : _defaults[type];
                    material.color = ToColor(type.DefaultRgb(next != null));
                }
            }
            catch (Exception ex)
            {
                Object.Destroy(next);
                LogOutput.Instance.Write(ex);
                return false;
            }

            // 同じ画像を使う全Renderer/RawImageを更新してから古い画像を破棄する。
            if (_custom.Remove(type, out var previous))
            {
                Object.Destroy(previous);
            }
            if (next != null)
            {
                _custom.Add(type, next);
            }
            return true;
        }

        private static Color32 ToColor(int rgb) => new((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        public override void Dispose()
        {
            foreach (var material in _materials.Values) Object.Destroy(material);
            foreach (var texture in _custom.Values) Object.Destroy(texture);
            base.Dispose();
        }
    }
}
