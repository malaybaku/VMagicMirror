using System;
using UnityEngine;

namespace Baku.VMagicMirror
{
    // 距離はすべてキーボードのローカル座標 [m]。初期スケールでは実寸はこの半分になる。
    [Serializable]
    public sealed class KeyboardGeometry
    {
        [Serializable]
        public struct Row
        {
            public float stagger;
            public float height;
            public float tilt;
        }

        [Tooltip("Local spacing in metres (column, row)")]
        public Vector2 pitch = new(0.032f, 0.030f);
        [Tooltip("Extra space between the left and right hands, in local metres. Zero uses the normal column spacing.")]
        [Min(0)] public float extraCenterGap;
        [Min(0)] public float curveHeight;
        public float curveTilt;
        [Tooltip("How far the outer keys curve towards the avatar")]
        public float sweep;
        [Tooltip("Space, ZXCV, ASDF, QWER, numbers, function keys. Distances in local metres, angles in degrees.")]
        public Row[] rows = new Row[KeyboardLayout.RowCount];

        public void Validate()
        {
            pitch.x = Mathf.Max(0.001f, pitch.x);
            pitch.y = Mathf.Max(0.001f, pitch.y);
            Array.Resize(ref rows, KeyboardLayout.RowCount);
        }

        public Pose GetLocalPose(KeyboardKey key)
        {
            var row = rows[key.Row];
            var side = key.IsLeft ? -1f : 1f;
            // 中央に空きを足しても、左右は同じ凹面上に置く。外端の高さと傾きは維持する。
            var innerX = (pitch.x + extraCenterGap) * 0.5f;
            var outerX = innerX + (KeyboardLayout.ColumnsPerSide - 1) * pitch.x;
            var x = side * (innerX + key.Column * pitch.x) + row.stagger;
            var u = x / outerX;
            var position = new Vector3(
                x,
                row.height + curveHeight * u * u,
                key.Row * pitch.y - sweep * u * u
            );
            var rotation = Quaternion.Euler(row.tilt, 0, u * curveTilt);
            return new Pose(position, rotation);
        }
    }
}
