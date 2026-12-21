using System;
using UnityEngine;

namespace Baku.VMagicMirror
{
    //NOTE: このクラスはUnityとWPFで同じメンバ構成にするが、シリアライザの都合でUnity: フィールド, WPF: プロパティとかの使い分けは適宜行う。
    [Serializable]
    public class AutoAdjustParameters
    {
        public int LengthFromWristToTip = 12;
        //カメラ位置は不要: ポーリングで取得してるから勝手に反映される
    }

    /// <summary>
    /// デバイス配置を決めるときに使う、体格補正パラメータ。
    /// リファレンスはMegumi Baxterさんです
    /// </summary>
    public class DeviceLayoutAutoAdjustParameters
    {
        public float HeightFactor { get; set; } = 1.0f;
        public float ArmLengthFactor { get; set; } = 1.0f;
        public float GamepadSizeFactor { get; set; } = 1.0f;

        // 標準サイズのグリップに合わせた中指の指腹までの長さと、人差し指～小指の付け根の幅。
        // 指が短く掌だけ広いモデルでもボタンが遠くなりすぎないよう、幅による補正は小さくする。
        public static float? HandSizeFactor(float length, float width)
        {
            if (!(length is > 0.02f and < 0.5f)) return null;
            var reach = length / 0.12f;
            if (!(width is > 0.005f and < 0.2f)) return reach;
            var palm = Mathf.Clamp(width / 0.043f, reach * 0.8f, reach * 1.2f);
            return Mathf.Lerp(reach, palm, 0.4f);
        }
    }
}
