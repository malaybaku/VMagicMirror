using UnityEngine;

namespace Baku.VMagicMirror
{
    // モデル読み込み時に左右別々に計測する。長さはワールド単位、方向は手首基準。
    public readonly struct HandMeasurements
    {
        public const float ReferenceLength = 0.114f;
        public const float ReferenceWristToTip = 0.12f;
        public const float DefaultWristHeight = 0.03f;
        public const float KeyWristLift = 0.02f;
        public readonly float Length;
        public readonly float Scale;
        public readonly Vector3 PalmNormal;
        public readonly float TypingThumbFold;
        private readonly float _thumbDepth;

        public HandMeasurements(Transform wrist, Transform middleDistal, Transform indexRoot,
            Transform littleRoot, Transform thumbRoot, Transform thumbDistal = null)
        {
            Vector3 Offset(Transform bone) => wrist != null && bone != null
                ? wrist.InverseTransformDirection(bone.position - wrist.position)
                : Vector3.zero;

            var length = Offset(middleDistal).magnitude;
            Length = length > 0.001f ? length : ReferenceLength;
            // 手首から指先までの推定長を標準12cm、8～17cmの範囲に収める。
            Scale = Mathf.Clamp(Length / ReferenceLength, 8f / 12f, 17f / 12f);
            _thumbDepth = Mathf.Max(0, -Offset(thumbRoot).y);

            // 手首・人差し指・小指の付け根から、手の甲を向く法線を求める。
            var index = Offset(indexRoot);
            var little = Offset(littleRoot);
            var normal = Vector3.Cross(index, little).normalized;
            if (normal.y < 0) normal = -normal;
            PalmNormal = normal.y > 0.7f ? normal : Vector3.zero;

            // 手幅方向に投影した親指末節の張り出し。半幅以内なら元のFKをそのまま使う。
            var width = index - little;
            TypingThumbFold = 0;
            if (PalmNormal != Vector3.zero && thumbDistal != null && width.sqrMagnitude > 0.000025f)
            {
                var overhang = Vector3.Dot(Offset(thumbDistal) - index, width) / width.sqrMagnitude;
                TypingThumbFold = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.5f, 1f, overhang));
            }
        }

        public float EstimatedWristToTip => ReferenceWristToTip * Scale;
        public float KeyApproachLift => 0.009f * Scale;
        public float KeyReleaseLift => 0.015f * Scale;

        public float TouchpadWristLift(float wristHeight, float maxHeight)
        {
            // 母指球の厚みと余裕を含め、親指の付け根はパッドから標準で23mm離す。
            // 指を強く曲げないとクリックできなくなる場合は持ち上げを減らす。
            var lift = Mathf.Clamp(_thumbDepth + 0.023f * Scale - wristHeight, 0.006f * Scale, 0.013f * Scale);
            return Mathf.Min(lift, Mathf.Max(0, maxHeight - wristHeight));
        }
    }
}
