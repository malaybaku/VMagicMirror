using UnityEngine;

namespace Baku.VMagicMirror
{
    public static class MathUtil
    {
        // X=0 の平面について姿勢を反転する。回転は反射行列 S に対する S R S。
        public static Vector3 MirrorX(Vector3 v) => new(-v.x, v.y, v.z);
        public static Quaternion MirrorX(Quaternion q) => new(q.x, -q.y, -q.z, q.w);

        public static float Sqrt(float v) => v > 0f ? Mathf.Sqrt(v) : 0f;

        /// <summary>
        /// Atan2の結果を[-180, 180]に収まることを保証して返します。
        /// </summary>
        /// <param name="y"></param>
        /// <param name="x"></param>
        /// <returns></returns>
        public static float ClampedAtan2Deg(float y, float x) => ClampAngle(Mathf.Rad2Deg * Mathf.Atan2(y, x));

        /// <summary>
        /// 角度[deg]を[-180, 180]の範囲に収まるようにします。
        /// </summary>
        /// <param name="angle"></param>
        /// <returns></returns>
        public static float ClampAngle(float angle)
            => Mathf.Repeat(angle + 180f, 360f) - 180f;
        
        /// <summary>
        /// [0, 1]の範囲の値を3次補間の曲線に乗るようなカーブに変換します。
        /// </summary>
        /// <param name="rate"></param>
        /// <returns></returns>
        public static float CubicEase(float rate) => 2 * rate * rate * (1.5f - rate);

        /// <summary>
        /// ベクトルを要素どうしで掛けた値を取得します。
        /// </summary>
        /// <param name="u"></param>
        /// <param name="v"></param>
        /// <returns></returns>
        public static Vector3 Mul(Vector3 u, Vector3 v) => new Vector3(u.x * v.x, u.y * v.y, u.z * v.z);

        /// <summary>
        /// ベクトルの各成分を指定した最小、最大値でClampします。
        /// </summary>
        /// <param name="v"></param>
        /// <param name="min"></param>
        /// <param name="max"></param>
        /// <returns></returns>
        public static Vector3 ClampVector3(Vector3 v, Vector3 min, Vector3 max) => new Vector3(
            Mathf.Clamp(v.x, min.x, max.x),
            Mathf.Clamp(v.y, min.y, max.y),
            Mathf.Clamp(v.z, min.z, max.z)
        );
        
        /// <summary>
        /// 2次ベジエ曲線に沿った点を取得します。
        /// </summary>
        /// <param name="start"></param>
        /// <param name="end"></param>
        /// <param name="control"></param>
        /// <param name="t"></param>
        /// <returns></returns>
        public static Vector3 CalculateBezier(Vector3 start, Vector3 end, Vector3 control, float t) 
            => (1 - t) * (1 - t) * start + 2 * (1 - t) * t * control + t * t * end;

        public static bool IsNaN(Vector3 v) => float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z);
    }
}
