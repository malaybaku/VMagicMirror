using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace Baku.VMagicMirror
{
    // ランダム化済みのキー名から、アバターが叩くキーだけを決める。入力イベントの識別には元の名前を使う。
    internal static class KeyboardKeyMapper
    {
        private static readonly Dictionary<string, Keys> KeyNames = CreateKeyNames();

        private static Dictionary<string, Keys> CreateKeyNames()
        {
            // Return / Enter や Oem1 / OemSemicolon など、同じ仮想キーの別名もすべて受け付ける。
            var names = new Dictionary<string, Keys>();
            foreach (var name in Enum.GetNames(typeof(Keys)))
            {
                names.Add(name, (Keys)Enum.Parse(typeof(Keys), name));
            }
            return names;
        }

        public static KeyboardKey Resolve(string name, bool leftHandOnly)
        {
            var keys = KeyboardLayout.KeysById;
            if (!KeyNames.TryGetValue(name, out var input) || !keys.TryGetValue(Map(input), out var key))
            {
                key = keys[Keys.LControlKey];
            }
            return leftHandOnly ? keys[key.LeftHandId] : key;
        }

        private static Keys Map(Keys key) => key switch
        {
            >= Keys.NumPad0 and <= Keys.NumPad9 => Keys.D0 + (key - Keys.NumPad0),
            Keys.Clear => Keys.D5,
            Keys.Decimal => Keys.OemPeriod,
            Keys.Separator => Keys.Oemcomma,
            Keys.Add => Keys.Oemplus,
            Keys.Subtract => Keys.OemMinus,
            Keys.Multiply => Keys.D8,
            Keys.Divide => Keys.OemQuestion,
            Keys.NumLock or Keys.Insert or Keys.PrintScreen => Keys.Delete,
            Keys.PageUp or Keys.Scroll => Keys.Home,
            Keys.PageDown or Keys.Pause => Keys.End,
            Keys.OemPipe or Keys.Oem8 => Keys.OemCloseBrackets,
            Keys.ShiftKey => Keys.LShiftKey,
            Keys.Menu or Keys.Alt => Keys.LMenu,
            _ => key,
        };
    }
}
