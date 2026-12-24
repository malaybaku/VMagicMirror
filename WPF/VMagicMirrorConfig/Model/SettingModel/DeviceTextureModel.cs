using Baku.VMagicMirror;
using System;
using System.IO;
using System.Xml;

namespace Baku.VMagicMirrorConfig
{
    internal sealed class DeviceTextureModel
    {
        private readonly IMessageSender _sender;
        private readonly string _legacyPath;
        private bool _settingColor;

        public DeviceTexture Type { get; }
        public RProperty<string> FilePath { get; } = new("");
        public bool HasColor => !Type.IsManga();
        public int DefaultRgb => Type.DefaultRgb(FilePath.Value.Length != 0);
        public RProperty<int> R { get; }
        public RProperty<int> G { get; }
        public RProperty<int> B { get; }
        // 色編集ウィンドウの数値欄には範囲外の値も入力できる。プレビューと同じ範囲に丸める。
        public int Rgb => (Math.Clamp(R.Value, 0, 255) << 16) |
                          (Math.Clamp(G.Value, 0, 255) << 8) |
                          Math.Clamp(B.Value, 0, 255);

        public DeviceTextureModel(DeviceTexture type, string directory, IMessageSender sender)
        {
            Type = type;
            _sender = sender;
            _legacyPath = Path.Combine(directory, type.LegacyFileName());
            R = new(DefaultRgb >> 16, _ => SendColor());
            G = new((DefaultRgb >> 8) & 255, _ => SendColor());
            B = new(DefaultRgb & 255, _ => SendColor());
        }

        public DeviceTextureSetting Save() => new()
        {
            Type = Type,
            FilePath = FilePath.Value,
            Rgb = HasColor ? Rgb : null,
        };

        public void Load(DeviceTextureSetting? setting)
        {
            // 新規起動では旧フォルダを走査しない。旧設定を読み込んだときだけパスを補完する。
            var path = setting?.FilePath ?? (File.Exists(_legacyPath) ? _legacyPath : "");
            Apply(path, setting?.Rgb);
        }

        public void SelectImage(string path)
        {
            // 直接入力した制御文字で設定全体の保存が失敗しないよう、画像や色を変える前に検査する。
            try
            {
                XmlConvert.VerifyXmlChars(path);
            }
            catch (XmlException)
            {
                return;
            }

            // 空欄から画像を指定するときだけ白にする。差し替え・再読込・クリアでは編集中の色を保つ。
            Apply(path, FilePath.Value.Length == 0 && path.Length != 0 ? Type.DefaultRgb(true) : Rgb);
        }

        public void ClearImage() => SelectImage("");
        public void ResetToDefault() => Apply("", null);

        private void Apply(string path, int? rgb)
        {
            var wasDefault = FilePath.Value.Length == 0;
            var previous = Rgb;
            FilePath.Value = path;
            SetComponents(rgb ?? DefaultRgb);

            // カスタム画像は同一パスでも再読込する。標準画像同士で変化がなければ送信不要。
            if (wasDefault && path.Length == 0 && Rgb == previous) return;
            _sender.SendMessage(MessageFactory.SetDeviceTexture(new DeviceTextureRequest
            {
                Type = Type,
                FilePath = path,
                Rgb = Rgb,
            }));
        }

        public void SetColor(int rgb)
        {
            var previous = Rgb;
            SetComponents(rgb);
            if (Rgb != previous) SendColor();
        }

        private void SetComponents(int rgb)
        {
            if (!HasColor) return;
            _settingColor = true;
            try
            {
                R.Value = (rgb >> 16) & 255;
                G.Value = (rgb >> 8) & 255;
                B.Value = rgb & 255;
            }
            finally
            {
                _settingColor = false;
            }
        }

        private void SendColor()
        {
            if (!_settingColor && HasColor)
            {
                _sender.SendMessage(MessageFactory.SetDeviceTextureColor(Type, Rgb));
            }
        }
    }
}
