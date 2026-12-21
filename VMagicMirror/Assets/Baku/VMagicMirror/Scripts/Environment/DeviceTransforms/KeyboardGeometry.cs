using System;
using UnityEngine;

namespace Baku.VMagicMirror
{
    // 距離はすべてキーボードのローカル座標 [m]。初期スケールでは実寸はこの半分になる。
    [Serializable]
    public sealed class KeyboardShape
    {
        [Serializable]
        public struct Row
        {
            public float stagger;
            public float height;
            public float tilt;
        }

        [Tooltip("Distance between the innermost key centres")]
        [Min(0)] public float centerGap;
        [Min(0)] public float curveHeight;
        public float curveTilt;
        [Tooltip("How far the outer keys curve towards the avatar")]
        public float sweep;
        public float openingAngle;
        [Tooltip("Space, ZXCV, ASDF, QWER, numbers, function keys. Distances in local metres, angles in degrees.")]
        public Row[] rows = new Row[KeyboardLayout.RowCount];
    }

    internal static class KeyboardGeometry
    {
        // 一体型は全体の中央、分割型は各手の担当領域の中央を凹面の底にする。
        // いずれもホーム行の中央を基準にし、ペンタブ時も左側を移動しない。
        public static Pose GetLocalPose(KeyboardKey key, Vector2 pitch, KeyboardShape shape, bool split)
        {
            var row = shape.rows[key.Row];
            var side = key.IsLeft ? -1f : 1f;
            var halfSpan = pitch.x * (KeyboardLayout.ColumnsPerSide - 1) * 0.5f;
            var center = split ? side * (shape.centerGap * 0.5f + halfSpan) : 0f;
            var radius = split ? halfSpan : shape.centerGap * 0.5f + 2 * halfSpan;
            var x = side * (shape.centerGap * 0.5f + key.Column * pitch.x) + row.stagger;
            var u = (x - center) / radius;
            var local = new Vector3(
                x - center,
                row.height + shape.curveHeight * u * u,
                (key.Row - KeyboardLayout.HomeRow) * pitch.y - shape.sweep * u * u
            );

            // 各キーの傾きは高さと独立に調整する。開き角は左右のブロック全体に適用。
            var yaw = split ? -side * shape.openingAngle : 0f;
            var block = Quaternion.AngleAxis(yaw, Vector3.up);
            var origin = new Vector3(center, 0, KeyboardLayout.HomeRow * pitch.y);
            var rotation = Quaternion.Euler(row.tilt, 0, u * shape.curveTilt);
            return new Pose(origin + block * local, block * rotation);
        }
    }
}
