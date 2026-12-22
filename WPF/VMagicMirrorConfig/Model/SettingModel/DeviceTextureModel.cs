using Baku.VMagicMirror;
using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;

namespace Baku.VMagicMirrorConfig
{
    internal sealed class DeviceTextureModel
    {
        private readonly IMessageSender _sender;
        private bool _settingColor;
        public DeviceTexture Type { get; }
        public string FilePath { get; }
        public RProperty<bool> HasCustomImage { get; }
        public RProperty<bool> IsBusy { get; } = new(false);
        public bool HasColor => !Type.IsManga();
        public int DefaultRgb => Type.DefaultRgb(HasCustomImage.Value);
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
            FilePath = Path.Combine(directory, type.FileName());
            HasCustomImage = new(File.Exists(FilePath));
            R = new(DefaultRgb >> 16, _ => SendColor());
            G = new((DefaultRgb >> 8) & 255, _ => SendColor());
            B = new(DefaultRgb & 255, _ => SendColor());
        }

        public void SetColor(int rgb)
        {
            if (!HasColor) return;
            var previous = Rgb;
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
            if (Rgb != previous) SendColor();
        }

        private void SendColor()
        {
            if (!_settingColor && HasColor)
            {
                _sender.SendMessage(MessageFactory.SetDeviceTextureColor(Type, Rgb));
            }
        }

        // source == null のときは固定パスの画像を削除する。確認するのは既存の画像を失う場合のみ。
        public async Task ChangeImageAsync(string? source, Func<Task<bool>> confirm)
        {
            if (IsBusy.Value) return;
            IsBusy.Value = true;
            try
            {
                var exists = File.Exists(FilePath);
                var sameFile = source != null &&
                    string.Equals(Path.GetFullPath(source), FilePath, StringComparison.OrdinalIgnoreCase);
                if (exists && !sameFile && !await confirm()) return;

                if (sameFile || (!exists && source == null))
                {
                    await ReloadAsync();
                }
                else
                {
                    await ReplaceFileAsync(source, exists);
                }
                HasCustomImage.Value = source != null;
                SetColor(DefaultRgb);
            }
            finally
            {
                IsBusy.Value = false;
            }
        }

        private async Task ReplaceFileAsync(string? source, bool exists)
        {
            var directory = Path.GetDirectoryName(FilePath)!;
            Directory.CreateDirectory(directory);
            var temp = Path.Combine(directory, Path.GetRandomFileName());
            var backup = temp + ".bak";
            if (source == null)
            {
                File.Move(FilePath, backup);
            }
            else
            {
                try
                {
                    // 検証したバイト列だけを固定パスに反映する。途中で元画像が変わっても影響しない。
                    await Task.Run(() =>
                    {
                        using var input = File.OpenRead(source);
                        using var output = new FileStream(temp, FileMode.CreateNew, FileAccess.ReadWrite);
                        input.CopyTo(output);
                        output.Position = 0;
                        _ = new PngBitmapDecoder(output, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
                    });
                    if (exists) File.Replace(temp, FilePath, backup);
                    else File.Move(temp, FilePath);
                }
                finally
                {
                    File.Delete(temp);
                }
            }

            // Unityが読み込めなかった場合は色もファイルも変更前に戻す。
            try
            {
                await ReloadAsync();
            }
            catch
            {
                if (exists) File.Move(backup, FilePath, true);
                else File.Delete(FilePath);
                throw;
            }
            // ここでは既にUnityへの反映が完了している。後片付けの失敗でUIだけ元の状態にしない。
            if (exists)
            {
                try
                {
                    File.Delete(backup);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    LogOutput.Instance.Write(ex);
                }
            }
        }

        private async Task ReloadAsync()
        {
            var result = await _sender.QueryMessageAsync(MessageFactory.ReloadDeviceTexture(Type));
            if (!bool.TryParse(result, out var success) || !success)
            {
                throw new InvalidDataException(FilePath);
            }
        }
    }
}
