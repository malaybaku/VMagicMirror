using System;

namespace Baku.VMagicMirror
{
    // WPFとUnityの両方で固定パスを組み立てる。ユーザーが選択したパスはIPCに渡さない。
    public enum DeviceTexture
    {
        Key, Pad, GamepadBody, ArcadeStick, Pen, PenTablet, MidiNote, MidiKnob,
        MangaKeyDown, MangaEnterKeyDown, MangaClick, MangaGamepadButton, MangaGamepadStick,
        CarHandle, // 従来の手動配置のみ
    }

    public static class DeviceTextureExtensions
    {
        public static string FileName(this DeviceTexture type) => type switch
        {
            DeviceTexture.Key => "key.png",
            DeviceTexture.Pad => "pad.png",
            DeviceTexture.GamepadBody => "gamepad_body.png",
            DeviceTexture.ArcadeStick => "arcade_stick.png",
            DeviceTexture.Pen => "pen.png",
            DeviceTexture.PenTablet => "pen_tablet.png",
            DeviceTexture.MidiNote => "midi_note.png",
            DeviceTexture.MidiKnob => "midi_knob.png",
            DeviceTexture.MangaKeyDown => "manga_keydown.png",
            DeviceTexture.MangaEnterKeyDown => "manga_enter_keydown.png",
            DeviceTexture.MangaClick => "manga_click.png",
            DeviceTexture.MangaGamepadButton => "manga_gamepad_button.png",
            DeviceTexture.MangaGamepadStick => "manga_gamepad_stick.png",
            DeviceTexture.CarHandle => "car_handle.png",
            _ => throw new ArgumentOutOfRangeException(nameof(type)),
        };

        public static bool IsManga(this DeviceTexture type) => type is
            DeviceTexture.MangaKeyDown or DeviceTexture.MangaEnterKeyDown or DeviceTexture.MangaClick or
            DeviceTexture.MangaGamepadButton or DeviceTexture.MangaGamepadStick;

        // 標準画像はインポート時に青成分をRGBに展開する。Pad系の輪郭は元画像のBが224なので
        // Gを229にすると乗算後に従来の #00C9E0 に近くなる。カスタム画像は元の色を保つ。
        public static int DefaultRgb(this DeviceTexture type, bool custom) => custom ? 0xFFFFFF : type switch
        {
            DeviceTexture.Key or DeviceTexture.ArcadeStick or DeviceTexture.MidiNote or DeviceTexture.Pen => 0x00FFFF,
            DeviceTexture.Pad or DeviceTexture.PenTablet or DeviceTexture.MidiKnob => 0x00E5FF,
            _ => 0xFFFFFF,
        };
    }
}
