using System.Windows.Forms;
using R3;
using UnityEngine;
using Zenject;

//コード元: http://esprog.hatenablog.com/entry/2016/03/20/033322
namespace Baku.VMagicMirror
{
    /// <summary> Sceneビューのようなカメラの動きをマウス操作によって実現する </summary>
    public class CameraTransformController : MonoBehaviour
    {
        private const int LeftMouseButton = 0;
        private const int RightMouseButton = 1;
        private const int MiddleMouseButton = 2;

        private const float DefaultPanDepth = 1.3f;
        // 身長10cmを画面の縦2160pxいっぱいに映すと、感度0.6で約0.028mm/px。その場合も下限にかからない値。
        private const float MinPanUnitsPerPixel = 0.00001f;

        [SerializeField, Range(0.1f, 10f)] private float wheelSpeed = 1f;
        [Tooltip("従来の60fps時のパン移動量を上限として使用します。")]
        [SerializeField, Range(0.1f, 10f)] private float moveSpeed = 0.3f;
        [SerializeField, Range(0.1f, 10f)] private float rotateSpeed = 0.3f;
        [SerializeField] private FreeCameraMotionSettings motionSettings;

        private CameraUtilWrapper _camera;
        private Vector3 _preMousePos;
        private Vector3 _rotateCenterInThisAngleMove;
        private bool _wasRotating;
        private bool _wasTranslating;
        private float _panUnitsPerPixel;
        private Vector3 _pendingMove;
        private Vector2 _pendingAngle;
        private float _idleTime;

        //NOTE: ビルドではRawInputによる妨害があるため、Input.GetKeyDownはまともに動作しない
        private bool _alt;
        private bool _shift;

        // 頭のモーションで感度が変動しないよう、ロード時の位置を使う。
        internal Vector3? AvatarHeadPosition { private get; set; }
        
        [Inject]
        public void Inject(CameraUtilWrapper cameraUtilWrapper, IKeyMouseEventSource keySource)
        {
            _camera = cameraUtilWrapper;
            //NOTE: ここでSubscribeした内容が使われるのはビルドのみ
            keySource.RawKeyDown
                .Subscribe(key =>
                {
                    if (key == nameof(Keys.RMenu) || key == nameof(Keys.LMenu))
                    {
                        _alt = true;
                    }
                    else if (key == nameof(Keys.LShiftKey) || key == nameof(Keys.RShiftKey))
                    {
                        _shift = true;
                    }
                })
                .AddTo(this);
            
            keySource.RawKeyUp
                .Subscribe(key =>
                {
                    //NOTE: LAlt押す > RAlt押す > LAlt離す、みたいな手順をとると整合しなくなるが、これは許容する。
                    //狙って押さなければ問題にならないし、両方とも離せばデフォルト状態には戻るため。
                    if (key == nameof(Keys.RMenu) || key == nameof(Keys.LMenu))
                    {
                        _alt = false;
                    }
                    else if (key == nameof(Keys.LShiftKey) || key == nameof(Keys.RShiftKey))
                    {
                        _shift = false;
                    }
                })
                .AddTo(this);
        }

        private void OnEnable() => _preMousePos = Input.mousePosition;

        private void OnDisable() => FlushPendingMotion();

        public void FlushPendingMotion()
        {
            ApplyMotion(_pendingMove, _pendingAngle);
            CancelPendingMotion();
        }

        public void CancelPendingMotion()
        {
            ClearPendingMotion();
            // ドラッグ中に視点が切り替わった場合も、次の操作は新しい姿勢を基準にする。
            _wasRotating = false;
            _wasTranslating = false;
            _preMousePos = Input.mousePosition;
        }

        private void ClearPendingMotion()
        {
            _pendingMove = Vector3.zero;
            _pendingAngle = Vector2.zero;
            _idleTime = 0f;
        }

        private void Update()
        {
            var mousePos = Input.mousePosition;
            if (Input.GetMouseButtonDown(LeftMouseButton) ||
                Input.GetMouseButtonDown(RightMouseButton) ||
                Input.GetMouseButtonDown(MiddleMouseButton))
            {
                _preMousePos = mousePos;
            }

            var diff = (Vector2)(mousePos - _preMousePos);
            _preMousePos = mousePos;
            var translating = IsTranslating();
            var rotating = !translating && IsRotating();
            var wheel = Input.mouseScrollDelta.y * 0.1f * wheelSpeed;
            if (wheel != 0f && !CheckMousePositionIsInsideWindow(mousePos))
            {
                wheel = 0f;
            }

            if (rotating && !_wasRotating)
            {
                // 前の中心での回転と、このフレームのホイール移動を確定してからRayを取る。
                FlushPendingMotion();
                if (wheel != 0f)
                {
                    transform.position += transform.forward * wheel;
                    wheel = 0f;
                }
                _rotateCenterInThisAngleMove = CheckRotateCenter(mousePos);
            }
            _wasRotating = rotating;

            // ドラッグ中にズームやウィンドウサイズの変更があっても感度は固定する。
            if (translating && !_wasTranslating)
            {
                _panUnitsPerPixel = GetPanUnitsPerPixel();
            }
            _wasTranslating = translating;

            var pan = translating ? -diff * _panUnitsPerPixel : Vector2.zero;
            var angle = rotating ? new Vector2(-diff.y, diff.x) * rotateSpeed : Vector2.zero;
            UpdateMotion(new Vector3(pan.x, pan.y, wheel), angle, Time.unscaledDeltaTime);
        }

        private float GetPanUnitsPerPixel()
        {
            var depth = AvatarHeadPosition is Vector3 head
                ? Vector3.Dot(head - transform.position, transform.forward)
                : DefaultPanDepth;
            var sensitivity = motionSettings != null
                ? motionSettings.PanScreenSensitivity
                : FreeCameraMotionSettings.DefaultPanScreenSensitivity;
            var unitsPerPixel = _camera.GetWorldUnitsPerPixel(depth) * sensitivity;
            return Mathf.Clamp(unitsPerPixel, MinPanUnitsPerPixel, moveSpeed / 60f);
        }

        private static bool CheckMousePositionIsInsideWindow(Vector3 mousePos)
        {
            return
                mousePos.x > 0 && mousePos.x < Screen.width &&
                mousePos.y > 0 && mousePos.y < Screen.height;
        }

        private void UpdateMotion(Vector3 move, Vector2 angle, float deltaTime)
        {
            if (move.sqrMagnitude == 0f && angle.sqrMagnitude == 0f)
            {
                if (_pendingMove.sqrMagnitude == 0f && _pendingAngle.sqrMagnitude == 0f)
                {
                    return;
                }
                _idleTime += deltaTime;
            }
            else
            {
                _idleTime = 0f;
            }

            // 再生中に補間をオフにしても、ドラッグの回転中心は変えずに残量を確定する。
            if (motionSettings == null || !motionSettings.EnableSmoothing || _idleTime >= motionSettings.SettleTime)
            {
                ApplyMotion(move + _pendingMove, angle + _pendingAngle);
                ClearPendingMotion();
                return;
            }

            var decay = Mathf.Exp(-deltaTime / motionSettings.DecayTime);
            var nextMove = new Vector3(
                CarryOver(_pendingMove.x, move.x, motionSettings.PanCarry, decay),
                CarryOver(_pendingMove.y, move.y, motionSettings.PanCarry, decay),
                CarryOver(_pendingMove.z, move.z, motionSettings.WheelCarry, decay)
            );
            var fineAngle = motionSettings.FineRotationPixels * rotateSpeed;
            var carry = Mathf.Max(Mathf.Abs(angle.x), Mathf.Abs(angle.y)) <= fineAngle ? 0f : motionSettings.RotationCarry;
            var nextAngle = Vector2.ClampMagnitude(new Vector2(
                CarryOver(_pendingAngle.x, angle.x, carry, decay),
                CarryOver(_pendingAngle.y, angle.y, carry, decay)
            ), motionSettings.MaxPendingAngle);

            // 繰り越した分を差し引くことで、収束後の総移動量を元の入力と一致させる。
            ApplyMotion(move + _pendingMove - nextMove, angle + _pendingAngle - nextAngle);
            _pendingMove = nextMove;
            _pendingAngle = nextAngle;
        }

        private static float CarryOver(float pending, float input, float carry, float decay)
        {
            // 切り返しでは先に逆向きの入力を相殺し、行き過ぎてから戻るのを防ぐ。
            if (pending * input < 0f)
            {
                return (pending + input) * (Mathf.Abs(input) >= Mathf.Abs(pending) ? carry : decay);
            }
            return pending * decay + input * carry;
        }

        private void ApplyMotion(Vector3 move, Vector2 angle)
        {
            if (move.sqrMagnitude > 0f)
            {
                transform.Translate(move);
            }
            if (angle.sqrMagnitude > 0f)
            {
                transform.RotateAround(_rotateCenterInThisAngleMove, transform.right, angle.x);
                transform.RotateAround(_rotateCenterInThisAngleMove, Vector3.up, angle.y);
            }
        }

        private Vector3 CheckRotateCenter(Vector3 mousePosition)
        {
            //やりたいこと: 
            // - マウス位置から求めたカメラレイと、Y軸の2直線間の最短距離になるようなカメラレイ上の点を求める
            // - 求めた点をそのまんまカメラの回転中心にする
            // - 結果として「Y軸にちかいところで頑張って回転してます」感が出ればOK
            //ref: http://marupeke296.com/COL_3D_No19_LinesDistAndPos.html

            var camRay = _camera.ScreenPointToRay(mousePosition);
            var p1 = camRay.origin;
            var v1 = camRay.direction;

            var p2 = Vector3.zero;
            var v2 = Vector3.up;

            float d1 = Vector3.Dot(p2 - p1, v1);
            float d2 = Vector3.Dot(p2 - p1, v2);
            float dv = Vector3.Dot(v1, v2);

            if (dv * dv > 0.999)
            {
                //ふたつのRayがほとんど平行: つまりカメラが真下か真上を向いているので、このときはその場回転でOK
                return transform.position;
            }
            else
            {
                //note: 元記事では最短距離をつくる点を求めてるが、ここではq1(カメラレイ側の点)が分かったら十分
                float t1 = (d1 - d2 * dv) / (1 - dv * dv);
                return p1 + t1 * v1;
            }
        }

        private bool IsTranslating()
        {
            // 2つ目はマウスのないノートPC環境のための代替的なオプション
            return Input.GetMouseButton(MiddleMouseButton) || 
                Input.GetMouseButton(LeftMouseButton) && GetShiftKey();
        }
        
        private bool IsRotating()
        {
            // 2つ目はマウスのないノートPC環境のための代替的なオプション
            return Input.GetMouseButton(RightMouseButton) ||
                Input.GetMouseButton(LeftMouseButton) && GetAltKey();
        }

        private bool GetShiftKey()
        {
            if (Application.isEditor)
            {
                return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            }
            else
            {
                return _shift;                
            }
        }
        
        private bool GetAltKey()
        {
            if (Application.isEditor)
            {
                return Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
            }
            else
            {
                return _alt;
            }
        }
    }
}
