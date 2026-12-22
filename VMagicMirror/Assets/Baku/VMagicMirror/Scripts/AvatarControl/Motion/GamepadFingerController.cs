using System.Collections.Generic;
using UnityEngine;

namespace Baku.VMagicMirror
{
    public class GamepadFingerController : MonoBehaviour
    {
        [SerializeField] private FingerController fingerController = null;

        private readonly Grip _left = new();
        private readonly Grip _right = new();
        private Grip GetGrip(int finger) => finger < 5 ? _left : _right;

        // 1本の親指が複数ボタンを担当する。直近のボタンを離したら、その前から保持中のボタンへ戻す。
        private sealed class Grip
        {
            private const float ThumbReturnDelay = 0.48f;
            private const float ThumbReturnSpeedFactor = 0.5f;
            private readonly List<GamepadKey> _buttons = new(7);
            private GamepadKey _lastThumb = GamepadKey.Unknown;
            private float _thumbReturnTime;
            public Vector2 Stick;
            private Vector3 _thumb;
            private bool _initialized;
            private float _shoulder, _trigger;

            public void SetButton(GamepadKey key, bool down)
            {
                var removed = _buttons.Remove(key);
                if (down) _buttons.Add(key);
                else if (removed && !GamepadProvider.IsSideKey(key))
                {
                    _lastThumb = key;
                    _thumbReturnTime = Time.time + ThumbReturnDelay;
                }
            }

            public bool Pressed(int finger) => Latest(finger) != GamepadKey.Unknown;

            private GamepadKey Latest(int finger)
            {
                for (var i = _buttons.Count - 1; i >= 0; i--)
                {
                    if (KeyToFingerNumber(_buttons[i]) == finger) return _buttons[i];
                }
                return GamepadKey.Unknown;
            }

            public void ResetPose() => _initialized = false;

            public void ClearInput()
            {
                _buttons.Clear();
                _lastThumb = GamepadKey.Unknown;
                _thumbReturnTime = 0f;
                Stick = Vector2.zero;
                _shoulder = _trigger = 0f;
            }

            private (GamepadKey key, bool returning) UnpressedThumbTarget(bool left)
            {
                if (Stick.sqrMagnitude >= 0.01f)
                {
                    // スティックを反対側に倒す途中で中央を通っても、すぐにAボタンに戻らないようにする。
                    if (!left)
                    {
                        _lastThumb = GamepadKey.Unknown;
                        _thumbReturnTime = Time.time + ThumbReturnDelay;
                    }
                    return (GamepadKey.Unknown, false);
                }

                if (Time.time < _thumbReturnTime) return (_lastThumb, false);
                return (left ? GamepadKey.Unknown : GamepadKey.A, true);
            }

            public void Apply(GamepadProvider pad, bool left, FingerContacts contacts, float weight)
            {
                var layout = pad.Contacts(left);
                var first = left ? FingerConsts.LeftThumb : FingerConsts.RightThumb;
                var key = Latest(first);
                var pressing = key != GamepadKey.Unknown;
                var returning = false;
                if (!pressing) (key, returning) = UnpressedThumbTarget(left);

                var goal = layout.Thumb(key, Vector2.ClampMagnitude(Stick, 1));
                // 中央の小さいボタンは親指に近い縁を狙う。
                if (key is GamepadKey.Start or GamepadKey.Select)
                {
                    goal += new Vector3(left ? -0.003f : 0.003f, 0, -0.002f);
                }
                if (!pressing && key != GamepadKey.Unknown) goal.y += 0.005f;
                // 待機位置に戻るときだけ、目標位置の補間とIKの関節回転を同じ比率で遅くする。
                var thumbDeltaTime = Time.deltaTime * (returning ? ThumbReturnSpeedFactor : 1f);
                // ローカル空間で補間することで本体の揺れに遅れず追従する。
                _thumb = _initialized ? Vector3.MoveTowards(_thumb, goal, thumbDeltaTime * 0.85f) : goal;
                _initialized = true;
                _shoulder = Mathf.MoveTowards(_shoulder, Pressed(first + 1) ? 1 : 0, 18 * Time.deltaTime);
                _trigger = Mathf.MoveTowards(_trigger, Pressed(first + 2) ? 1 : 0, 18 * Time.deltaTime);
                var shoulder = layout.shoulder + Vector3.forward * (0.006f * (1 - _shoulder));
                var trigger = layout.trigger + Vector3.forward * (0.008f * (1 - _trigger));

                contacts.ApplyGamepadThumb(left, pad.ContactPosition(_thumb), weight, thumbDeltaTime);
                contacts.Reach(first + 1, pad.ContactPosition(shoulder), weight, new Vector4(0, 10, 65, 35));
                contacts.Reach(first + 2, pad.ContactPosition(trigger), weight, new Vector4(0, 15, 65, 35));
                var grip = new Vector4(0, 75, 80, 50);
                contacts.Reach(first + 3, pad.ContactPosition(layout.ring), weight, grip);
                contacts.Reach(first + 4, pad.ContactPosition(layout.little), weight, grip);
            }
        }

        public void ButtonDown(GamepadKey key) => SetButton(key, true);
        public void ButtonUp(GamepadKey key) => SetButton(key, false);

        internal void ClearInput()
        {
            _left.ClearInput();
            _right.ClearInput();
        }

        private void SetButton(GamepadKey key, bool down)
        {
            var finger = KeyToFingerNumber(key);
            var grip = GetGrip(finger);
            grip.SetButton(key, down);
            fingerController.Hold(finger, GetBendingAngle(finger, grip.Pressed(finger)));
        }

        public void LeftStick(Vector2 stickPos) => _left.Stick = stickPos;
        public void RightStick(Vector2 stickPos) => _right.Stick = stickPos;

        internal void ApplyContacts(GamepadProvider pad, bool left, FingerContacts contacts, float weight)
            => (left ? _left : _right).Apply(pad, left, contacts, weight);

        public void GripRightHand() => HoldHand(FingerConsts.RightThumb);
        public void GripLeftHand() => HoldHand(FingerConsts.LeftThumb);

        private void HoldHand(int first)
        {
            var grip = GetGrip(first);
            grip.ResetPose();
            for (var finger = first; finger < first + 5; finger++)
            {
                fingerController.Hold(finger, GetBendingAngle(finger, grip.Pressed(finger)));
            }
        }

        /// <summary>右手をコントローラから離します。</summary>
        public void ReleaseRightHand()
        {
            fingerController.Release(FingerConsts.RightThumb);
            fingerController.Release(FingerConsts.RightIndex);
            fingerController.Release(FingerConsts.RightMiddle);
            fingerController.Release(FingerConsts.RightRing);
            fingerController.Release(FingerConsts.RightLittle);
        }

        /// <summary>左手をコントローラから離します。</summary>
        public void ReleaseLeftHand()
        {
            fingerController.Release(FingerConsts.LeftThumb);
            fingerController.Release(FingerConsts.LeftIndex);
            fingerController.Release(FingerConsts.LeftMiddle);
            fingerController.Release(FingerConsts.LeftRing);
            fingerController.Release(FingerConsts.LeftLittle);
        }
        
        private static int KeyToFingerNumber(GamepadKey key)
        {
            switch (key)
            {
                case GamepadKey.Start:
                case GamepadKey.A:
                case GamepadKey.B:
                case GamepadKey.X:
                case GamepadKey.Y:
                    return FingerConsts.RightThumb;
                case GamepadKey.Select:
                case GamepadKey.UP:
                case GamepadKey.RIGHT:
                case GamepadKey.LEFT:
                case GamepadKey.DOWN:
                    return FingerConsts.LeftThumb;
                case GamepadKey.RShoulder:
                    return FingerConsts.RightIndex;
                case GamepadKey.RTrigger:
                    return FingerConsts.RightMiddle;
                case GamepadKey.LShoulder:
                    return FingerConsts.LeftIndex;
                case GamepadKey.LTrigger:
                    return FingerConsts.LeftMiddle;
                default:
                    return FingerConsts.RightThumb;
            }
        }
        
        /// <summary>
        /// 指と、その指がボタンを押しているかどうかを用いて、指の望ましい曲げ角度を取得します。
        /// </summary>
        /// <param name="fingerNumber"></param>
        /// <param name="isPressed"></param>
        /// <returns></returns>
        private static float GetBendingAngle(int fingerNumber, bool isPressed)
        {
            //必要な場合分け:
            // - 親指, ひとさし-中指, 薬指-小指の区分
            // - 押す/押さない

            switch (fingerNumber)
            {
                case FingerConsts.LeftRing:
                case FingerConsts.LeftLittle:
                case FingerConsts.RightRing:
                case FingerConsts.RightLittle:
                    return 80f;
                case FingerConsts.RightIndex:
                case FingerConsts.RightMiddle:
                case FingerConsts.LeftIndex:
                case FingerConsts.LeftMiddle:
                    return isPressed ? 45f : 30f;
                case FingerConsts.LeftThumb:
                case FingerConsts.RightThumb:
                    return isPressed ? 45f: 30f;
                default:
                    return 25f;
            }
        }
    }
}
