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
        private readonly IMessageSender _sender;
        private readonly MangaParticleView _manga;
        private readonly Dictionary<DeviceTexture, Material> _materials = new();
        private readonly Dictionary<DeviceTexture, Texture> _defaults = new();
        private readonly Dictionary<DeviceTexture, Texture2D> _custom = new();
        private readonly HashSet<DeviceTexture> _failed = new();

        [Inject]
        public DeviceTextureController(IMessageReceiver receiver, IMessageSender sender, MangaParticleView manga)
        {
            _receiver = receiver;
            _sender = sender;
            _manga = manga;
        }

        public override void Initialize()
        {
            // 他のデバイスはWPFからパスを受け取るまで標準画像のままにする。
            const DeviceTexture car = DeviceTexture.CarHandle;
            var path = SpecialFiles.GetTextureReplacementPath(car.LegacyFileName());
            if (File.Exists(path))
            {
                Apply(car, path, car.DefaultRgb(true));
            }

            _receiver.AssignCommandHandler(VmmCommands.SetDeviceTexture, command =>
            {
                var request = JsonUtility.FromJson<DeviceTextureRequest>(command.GetStringValue());
                if (!Apply(request.Type, request.FilePath, request.Rgb))
                {
                    _sender.SendCommand(MessageFactory.DeviceTextureLoadFailed(request.RequestId));
                }
            });
            _receiver.AssignCommandHandler(VmmCommands.SetDeviceTextureColor, command =>
            {
                var values = command.ToIntArray();
                if (values.Length != 2) return;
                var type = (DeviceTexture)values[0];
                // 参照切れの間はカスタム画像用の色を標準画像に適用しない。
                if (!_failed.Contains(type) && !type.IsManga())
                {
                    GetMaterial(type).color = ToColor(values[1]);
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

        private bool Apply(DeviceTexture type, string path, int rgb)
        {
            var custom = !string.IsNullOrEmpty(path);
            var next = custom ? LoadTexture(path, type.IsManga()) : null;
            var failed = custom && next == null;
            if (failed) _failed.Add(type);
            else _failed.Remove(type);

            if (type.IsManga())
            {
                _manga.SetTexture(type, next);
            }
            else
            {
                var material = GetMaterial(type);
                material.mainTexture = next != null ? next : _defaults[type];
                material.color = ToColor(failed ? type.DefaultRgb(false) : rgb);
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
            return !failed;
        }

        private static Texture2D LoadTexture(string path, bool mipmaps)
        {
            Texture2D texture = null;
            try
            {
                var bytes = File.ReadAllBytes(path);
                texture = new Texture2D(2, 2, TextureFormat.RGBA32, mipmaps);
                if (!texture.LoadImage(bytes, true)) throw new InvalidDataException(path);
                return texture;
            }
            catch (Exception ex)
            {
                Object.Destroy(texture);
                LogOutput.Instance.Write(ex);
                return null;
            }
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
