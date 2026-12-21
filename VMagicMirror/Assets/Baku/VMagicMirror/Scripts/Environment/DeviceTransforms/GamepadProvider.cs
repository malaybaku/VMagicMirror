using Baku.VMagicMirror.Installer;
using UnityEngine;
using Zenject;

namespace Baku.VMagicMirror
{
    /// <summary>
    /// 小さく、手で持って動かせるゲームパッドの位置と回転を表現するためのクラス
    /// </summary>
    public class GamepadProvider : MonoBehaviour
    {
        //このx, zはスケーリングの影響を受けて、スケールが小さいと動きも小さくなる
        [Tooltip("スティックを限界まで倒したときにゲームパッドが並進すべき距離(x, z)。")]
        [SerializeField] private Vector2 moveRange = new Vector2(0.05f, 0.05f);
         
        [Tooltip("スティックを限界まで倒したときにゲームパッドが傾くべき角度")]
        [SerializeField] private Vector2 posToEulerAngle = new Vector2(20f,20f);
        
        [SerializeField] private Transform gamepadCenter = null;
        [SerializeField] private Transform modelRoot = null;
        [SerializeField] private Transform rightHand = null;
        [SerializeField] private Transform leftHand = null; 
        
        [SerializeField] private Vector3 basePosition = new Vector3(0f, 1f, 0.24f);
        [SerializeField] private Vector3 baseRotation = new Vector3(-15, 0, 0);
        [SerializeField] private float baseScale = 0.8f;

        [SerializeField] private MeshRenderer bodyRenderer = null;
        
        [SerializeField] private Transform modelScaleTarget = null;
        public Transform ModelScaleTarget => modelScaleTarget;

        // 手首用のGamepadCenterとは別に、表示サイズ変更の対象になるmodelRoot基準で定義する。
        [System.Serializable]
        public class ContactLayout
        {
            public Vector3 stick, up, down, left, right, menu;
            public Vector3 shoulder, trigger, ring, little;

            public Vector3 Thumb(GamepadKey key, Vector2 input) => key switch
            {
                GamepadKey.A or GamepadKey.DOWN => down,
                GamepadKey.B or GamepadKey.RIGHT => right,
                GamepadKey.X or GamepadKey.LEFT => left,
                GamepadKey.Y or GamepadKey.UP => up,
                GamepadKey.Start or GamepadKey.Select => menu,
                _ => stick + new Vector3(input.x, 0, input.y) * 0.007f,
            };
        }

        [SerializeField] private ContactLayout leftContacts, rightContacts;
        public ContactLayout Contacts(bool left) => left ? leftContacts : rightContacts;
        public Vector3 ContactPosition(Vector3 local) => modelRoot.TransformPoint(local);

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (modelRoot == null) return;
            foreach (var layout in new[] { leftContacts, rightContacts })
            {
                if (layout == null) continue;
                Gizmos.color = layout == leftContacts ? Color.cyan : Color.yellow;
                foreach (var point in new[] { layout.stick, layout.up, layout.down, layout.left, layout.right,
                             layout.menu, layout.shoulder, layout.trigger, layout.ring, layout.little })
                {
                    Gizmos.DrawWireSphere(ContactPosition(point), 0.003f);
                }
            }
        }
#endif

        private GamepadVisibilityView _visibilityView = null;
        public GamepadVisibilityView GetVisibilityView()
        {
            if (_visibilityView == null)
            {
                _visibilityView = GetComponent<GamepadVisibilityView>();
            }
            return _visibilityView;
        }
        
        // NOTE: ゲームパッドは動きが追加で入っているので、GamepadProvider.transformを返すとビジュアル的にちょっとズレた位置になってしまう
        public Pose GetModelRootPose() => new(modelRoot.position, modelRoot.rotation); 

        [Inject]
        public void Initialize(IDevicesRoot parent) => transform.parent = parent.Transform;

        private void Start()
        {
            //NOTE: 現在のゲームパッドモデルはテクスチャをただ一枚だけ持つ
            bodyRenderer.material = HIDMaterialUtil.Instance.GetGamepadBodyMaterial();
        }
        
        /// <summary>
        /// リセット処理などで明示的に呼ばれた場合、指定されたパラメタベースでゲームパッドの位置を初期化します。
        /// </summary>
        /// <param name="parameters"></param>
        public void SetLayoutByParameter(DeviceLayoutAutoAdjustParameters parameters)
        {
            var t = transform;
            t.localRotation = Quaternion.Euler(baseRotation);
            t.localPosition = new Vector3(
                basePosition.x * parameters.ArmLengthFactor,
                basePosition.y * parameters.HeightFactor,
                basePosition.z * parameters.ArmLengthFactor
                );
            // 手首とモデルを一緒に補正する。モデル単体に対するユーザー指定の倍率は維持する。
            t.localScale = (baseScale * parameters.GamepadSizeFactor) * Vector3.one;
        }

        /// <summary>
        /// このゲームパッドを持っているはずの両手の位置の中点、およびスティックの傾きを表す値を指定することで、
        /// コントローラの望ましい位置、姿勢を生成します。
        /// </summary>
        /// <param name="pos"></param>
        /// <param name="posOffset"></param>
        /// <param name="rotOffset"></param>
        public void SetFilteredPositionAndRotation(Vector2 pos, Vector3 posOffset, Quaternion rotOffset)
        {
            //NOTE: 2種類のTransformを使ってるのはローカルスケールの適用をやる関係で両者を分けておきたいから。
            //…なんだけど
            var localPos =new Vector3(moveRange.x * pos.x, 0.0f, moveRange.y * pos.y);
            var localRot = rotOffset * 
                Quaternion.Euler(pos.y * posToEulerAngle.y, 0, -pos.x * posToEulerAngle.x);

            gamepadCenter.localPosition = localPos;
            gamepadCenter.position += posOffset;
            gamepadCenter.localRotation = localRot;

            modelRoot.localPosition = localPos;
            modelRoot.position += posOffset;
            modelRoot.localRotation = localRot;
        }
        
        //ワールドのを渡す点に注意
        public (Vector3, Quaternion) GetRightHand() => (rightHand.position, rightHand.rotation);
        public (Vector3, Quaternion) GetLeftHand() => (leftHand.position, leftHand.rotation);

        // 左右の手首間隔と表示倍率は別設定。モデル中心のずれを含め、手が小さいほど
        // グリップ側へ寄せる。自由配置で大きく拡縮しても補正だけで手が飛ばないよう制限する。
        internal Vector3 FitGrip(Vector3 position, bool left, FingerContacts contacts)
        {
            var middle = left ? FingerConsts.LeftMiddle : FingerConsts.RightMiddle;
            if (contacts?.StrikeOffset(middle) == null) return position;
            var scale = ModelScaleTarget.lossyScale.x;
            var shortfall = Mathf.Max(0f, 0.133f * scale - contacts.HandLength(left));
            var inward = 0.015f * scale + shortfall * 0.75f;
            var offset = new Vector3(left ? inward : -inward, 0.003f * scale + shortfall * 0.2f,
                -0.003f * scale - shortfall * 0.5f);
            var localCenter = (leftContacts.ring + rightContacts.ring) * 0.5f;
            offset.x += localCenter.x * scale;
            return position + ModelScaleTarget.rotation * Vector3.ClampMagnitude(offset, 0.03f);
        }


        public static ReactedHand GetPreferredReactionHand(GamepadKey key)
        {
            switch (key)
            {
                case GamepadKey.Start:
                case GamepadKey.B:
                case GamepadKey.A:
                case GamepadKey.X:
                case GamepadKey.Y:
                case GamepadKey.RShoulder:
                case GamepadKey.RTrigger:
                    return ReactedHand.Right;
                case GamepadKey.Select:
                case GamepadKey.UP:
                case GamepadKey.RIGHT:
                case GamepadKey.DOWN:
                case GamepadKey.LEFT:
                case GamepadKey.LShoulder:
                case GamepadKey.LTrigger:
                    return ReactedHand.Left;
                default:
                    return ReactedHand.None;
            }
        }

        public static bool IsSideKey(GamepadKey key)
        {
            switch (key)
            {
                case GamepadKey.RShoulder:
                case GamepadKey.RTrigger:
                case GamepadKey.LShoulder:
                case GamepadKey.LTrigger:
                    return true;
                default:
                    return false;
            }
        }

    }
}
