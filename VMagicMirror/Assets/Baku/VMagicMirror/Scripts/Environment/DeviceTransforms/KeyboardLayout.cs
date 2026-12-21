using System.Collections.Generic;
using System.Windows.Forms;
using static Baku.VMagicMirror.FingerConsts;
using static System.Windows.Forms.Keys;

namespace Baku.VMagicMirror
{
    internal readonly struct KeyboardKey
    {
        public readonly Keys Id;
        public readonly Keys LeftHandId;
        public readonly int Finger;
        public readonly int Row;
        public readonly int Column;
        public bool IsLeft => Id == LeftHandId;

        public KeyboardKey(Keys id, Keys leftHandId, int finger, int row, int column)
            => (Id, LeftHandId, Finger, Row, Column) = (id, leftHandId, finger, row, column);
    }

    internal static class KeyboardLayout
    {
        public const int ColumnsPerSide = 7;
        public const int RowCount = 6;
        public const int HomeRow = 2;
        public static readonly IReadOnlyDictionary<Keys, KeyboardKey> KeysById = CreateLayout();

        // 行は手前から、列は中央から外側へ。各組の右キーはペンタブ・プレゼン時に左キーを叩く。
        private static Dictionary<Keys, KeyboardKey> CreateLayout()
        {
            var keys = new Dictionary<Keys, KeyboardKey>();
            AddRow(0,
                (Space, LeftThumb, RMenu, RightThumb),
                (IMEConvert, LeftThumb, RWin, RightIndex),
                (IMENonconvert, LeftThumb, Apps, RightIndex),
                (KanaMode, LeftMiddle, RControlKey, RightLittle),
                (LMenu, LeftMiddle, Left, RightIndex),
                (LWin, LeftRing, Down, RightMiddle),
                (LControlKey, LeftLittle, Right, RightRing));
            AddRow(1,
                (B, LeftIndex, N, RightIndex),
                (V, LeftIndex, M, RightIndex),
                (C, LeftMiddle, Oemcomma, RightMiddle),
                (X, LeftRing, OemPeriod, RightRing),
                (Z, LeftLittle, OemQuestion, RightLittle),
                (LShiftKey, LeftLittle, Up, RightMiddle),
                (OemBackslash, LeftLittle, RShiftKey, RightLittle));
            AddRow(2,
                (G, LeftIndex, H, RightIndex),
                (F, LeftIndex, J, RightIndex),
                (D, LeftMiddle, K, RightMiddle),
                (S, LeftRing, L, RightRing),
                (A, LeftLittle, OemSemicolon, RightLittle),
                (CapsLock, LeftLittle, OemQuotes, RightLittle),
                (End, LeftLittle, Enter, RightLittle));
            AddRow(3,
                (T, LeftIndex, Y, RightIndex),
                (R, LeftIndex, U, RightIndex),
                (E, LeftMiddle, I, RightMiddle),
                (W, LeftRing, O, RightRing),
                (Q, LeftLittle, P, RightLittle),
                (Tab, LeftLittle, OemOpenBrackets, RightLittle),
                (Home, LeftLittle, OemCloseBrackets, RightLittle));
            AddRow(4,
                (D6, LeftIndex, D7, RightIndex),
                (D5, LeftIndex, D8, RightMiddle),
                (D4, LeftIndex, D9, RightRing),
                (D3, LeftMiddle, D0, RightLittle),
                (D2, LeftRing, OemMinus, RightLittle),
                (D1, LeftLittle, Oemplus, RightLittle),
                (Oemtilde, LeftLittle, Back, RightLittle));
            AddRow(5,
                (F6, LeftIndex, F7, RightIndex),
                (F5, LeftIndex, F8, RightIndex),
                (F4, LeftMiddle, F9, RightMiddle),
                (F3, LeftMiddle, F10, RightMiddle),
                (F2, LeftRing, F11, RightRing),
                (F1, LeftRing, F12, RightRing),
                (Escape, LeftLittle, Delete, RightLittle));
            return keys;

            void AddRow(int row, params (Keys left, int leftFinger, Keys right, int rightFinger)[] pairs)
            {
                for (var col = 0; col < pairs.Length; col++)
                {
                    var (left, leftFinger, right, rightFinger) = pairs[col];
                    keys.Add(left, new KeyboardKey(left, left, leftFinger, row, col));
                    keys.Add(right, new KeyboardKey(right, left, rightFinger, row, col));
                }
            }
        }
    }
}
