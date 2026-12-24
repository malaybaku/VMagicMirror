using System;
using System.Collections.Generic;
using System.IO;
using R3;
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

        // 標準画像・読み込み失敗・キー単位の場合はすべて null とし、従来のUVを使う。
        private readonly ReactiveProperty<Texture2D> _entireKeyboardTexture = new(null);
        public ReadOnlyReactiveProperty<Texture2D> EntireKeyboardTexture => _entireKeyboardTexture;

        [Inject]
        public DeviceTextureController(IMessageReceiver receiver, MangaParticleView manga)
        {
            _receiver = receiver;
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
                Apply(request.Type, request.FilePath, request.Rgb);
                if (request.Type == DeviceTexture.Key)
                {
                    SetKeyboardMapping(request.KeyboardMapping);
                }
            });
            _receiver.AssignCommandHandler(VmmCommands.SetKeyboardTextureMapping,
                command => SetKeyboardMapping((KeyboardTextureMapping)command.ToInt()));
            _receiver.AssignCommandHandler(VmmCommands.SetDeviceTextureColor, command =>
            {
                var values = command.ToIntArray();
                if (values.Length != 2) return;
                var type = (DeviceTexture)values[0];
                if (!type.IsManga())
                {
                    GetMaterial(type).color = ToColor(values[1]);
                }
            });
        }

        private void SetKeyboardMapping(KeyboardTextureMapping mapping)
        {
            var entire = mapping == KeyboardTextureMapping.EntireKeyboard;
            if (_custom.TryGetValue(DeviceTexture.Key, out var texture))
            {
                texture.wrapMode = entire ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            }
            _entireKeyboardTexture.Value = entire ? texture : null;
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

        private void Apply(DeviceTexture type, string path, int rgb)
        {
            var next = LoadTexture(path, type.IsManga());
            if (type.IsManga())
            {
                _manga.SetTexture(type, next);
            }
            else
            {
                var material = GetMaterial(type);
                material.mainTexture = next != null ? next : _defaults[type];
                material.color = ToColor(rgb);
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
        }

        private static Texture2D LoadTexture(string path, bool mipmaps)
        {
            Texture2D texture = null;
            try
            {
                if (string.IsNullOrEmpty(path) || !path.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ||
                    !Path.IsPathFullyQualified(path) || !File.Exists(path))
                {
                    return null;
                }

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
            _entireKeyboardTexture.Dispose();
            foreach (var material in _materials.Values) Object.Destroy(material);
            foreach (var texture in _custom.Values) Object.Destroy(texture);
            base.Dispose();
        }
    }
}
