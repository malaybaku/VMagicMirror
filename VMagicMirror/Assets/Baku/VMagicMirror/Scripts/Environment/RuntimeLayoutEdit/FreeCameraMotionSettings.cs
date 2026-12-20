using UnityEngine;

namespace Baku.VMagicMirror
{
    [CreateAssetMenu(menuName = "VMagicMirror/Free Camera Motion Settings", fileName = "FreeCameraMotionSettings")]
    public sealed class FreeCameraMotionSettings : ScriptableObject
    {
        public const float DefaultPanScreenSensitivity = 0.6f;

        [Tooltip("オフにすると、操作量をすべてそのフレームで反映します。")]
        [SerializeField] private bool enableSmoothing = true;

        [Header("パンの感度")]
        [Tooltip("ドラッグ量に対する画面上の移動倍率。ウィンドウを掴んで動かす操作と区別できるよう、1より小さくしています。")]
        [SerializeField, Range(0.1f, 1f)] private float panScreenSensitivity = DefaultPanScreenSensitivity;

        [Header("後続フレームに繰り越す割合（0で即時反映）")]
        [SerializeField, Range(0f, 1f)] private float rotationCarry = 0.5f;
        [SerializeField, Range(0f, 1f)] private float panCarry = 0.4f;
        [SerializeField, Range(0f, 1f)] private float wheelCarry = 0.35f;

        [Header("回転の微調整")]
        [Tooltip("縦横ともにこのピクセル数以下の入力は即時反映します。")]
        [SerializeField, Min(0f)] private float fineRotationPixels = 1f;
        [Tooltip("繰り越す回転角度の上限（度）")]
        [SerializeField, Min(0f)] private float maxPendingAngle = 5f;

        [Header("余韻の長さ（ミリ秒）")]
        [Tooltip("減衰の時定数。大きくするほどゆっくり追従します。")]
        [SerializeField, Min(1f)] private float decayTimeMs = 30f;
        [Tooltip("入力が止まってから残りの移動量をすべて反映するまでの時間です。")]
        [SerializeField, Min(1f)] private float settleTimeMs = 100f;

        public bool EnableSmoothing => enableSmoothing;
        public float PanScreenSensitivity => panScreenSensitivity;
        public float RotationCarry => rotationCarry;
        public float PanCarry => panCarry;
        public float WheelCarry => wheelCarry;
        public float FineRotationPixels => fineRotationPixels;
        public float MaxPendingAngle => maxPendingAngle;
        public float DecayTime => decayTimeMs * 0.001f;
        public float SettleTime => settleTimeMs * 0.001f;
    }
}
