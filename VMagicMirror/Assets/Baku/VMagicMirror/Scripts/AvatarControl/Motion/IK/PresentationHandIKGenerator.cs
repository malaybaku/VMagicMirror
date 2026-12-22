using UnityEngine;

namespace Baku.VMagicMirror.IK
{
    /// <summary>プレゼンテーション時、利き手でカーソルを指す。</summary>
    public class PresentationHandIKGenerator : PointerHandIkGenerator
    {
        private const float PresentationArmRollFixedAngle = 25.0f;
        //シグモイドの最大値: 1.0fより小さくすることで腕がピンと伸びるのを防ぐ
        private const float SigmoidMax = 0.95f;
        //シグモイド関数を横方向に圧縮する
        private const float SigmoidGain = 1.0f;
        //シグモイド関数を右方向にずらす
        private const float SigmoidSlide = 1.0f;

        //Time.deltaTimeを掛けた値をLerpに適用する
        private const float SpeedFactor = 12f;
        
        protected override void OnEnter(bool left) =>
            Dependency.Reactions.FingerController.PresentationHand = left ? ReactedHand.Left : ReactedHand.Right;

        protected override void OnQuit(bool left, HandTargetType next) =>
            Dependency.Reactions.FingerController.PresentationHand = ReactedHand.None;

        public float PresentationArmRadiusMin { get; set; } = 0.2f;

        private readonly Camera _camera;
        private Transform _head;
        private Arm _leftArm;
        private Arm _rightArm;
        private Arm ActiveArm => IsLeft ? _leftArm : _rightArm;
        private Vector3 _targetPosition;

        private readonly struct Arm
        {
            public readonly Transform Shoulder;
            public readonly float Length;

            public Arm(Transform shoulder, Transform upper, Transform lower, Transform wrist)
            {
                Shoulder = shoulder != null ? shoulder : upper;
                Length = Vector3.Distance(Shoulder.position, upper.position) +
                         Vector3.Distance(upper.position, lower.position) +
                         Vector3.Distance(lower.position, wrist.position);
            }
        }

        public PresentationHandIKGenerator(HandIkGeneratorDependency dependency, IVRMLoadable vrmLoadable, Camera cam)
            : base(dependency, HandTargetType.Presentation)
        {
            _camera = cam;
            vrmLoadable.VrmLoaded += info =>
            {
                var bones = info.AvatarBones;
                _leftArm = new Arm(bones.LeftShoulder, bones.LeftUpperArm, bones.LeftLowerArm, bones.LeftHand);
                _rightArm = new Arm(bones.RightShoulder, bones.RightUpperArm, bones.RightLowerArm, bones.RightHand);
                _head = bones.Head;
                ResetPointer();
            };
            vrmLoadable.VrmDisposing += () =>
            {
                _head = null;
                _leftArm = _rightArm = default;
            };

            dependency.Events.MoveMouse += pos =>
            {
                if (_head == null) return;
                MoveMouse(pos);
                if (dependency.Config.KeyboardAndMouseMotionMode.CurrentValue == KeyboardAndMouseMotionModes.Presentation)
                    RequestHand();
            };
        }

        private void MoveMouse(Vector3 mousePosition)
        {
            mousePosition.z = Vector3.Distance(_camera.transform.position, _head.position);
            var target = _camera.ScreenToWorldPoint(mousePosition);
            _targetPosition = GetTarget(target, ActiveArm.Shoulder.position, ActiveArm.Length, IsLeft, PresentationArmRadiusMin);
            if (NeedsReset)
            {
                HandPose.Position = _targetPosition;
                NeedsReset = false;
            }
        }

        public static Vector3 GetTarget(Vector3 target, Vector3 shoulder, float length, bool left, float radius)
        {
            var diff = target - shoulder;
            var pos = shoulder + diff.normalized * (length * Sigmoid(diff.magnitude / Mathf.Max(length, 0.001f)));

            // 反対側・背中側に腕が回らないようにし、胴体から指定半径を確保する。
            var side = left ? -1f : 1f;
            if (pos.x * side <= 0f) pos.x = 0.01f * side;
            pos.z = Mathf.Max(0f, pos.z);
            var horizontal = new Vector2(pos.x, pos.z);
            if (horizontal.magnitude < radius)
            {
                horizontal = radius * horizontal.normalized;
                pos.x = horizontal.x;
                pos.z = horizontal.y;
            }
            return pos;
        }

        public override void Update()
        {
            if (_head == null || NeedsReset) return;

            var hand = HandPose;
            hand.Position = Vector3.Lerp(hand.Position, _targetPosition, SpeedFactor * Time.deltaTime);
            // X 平面の反射では X 軸まわりのひねりは同じ符号になる。
            hand.Rotation = Quaternion.FromToRotation(IsLeft ? Vector3.left : Vector3.right,
                (hand.Position - ActiveArm.Shoulder.position).normalized) *
                Quaternion.AngleAxis(PresentationArmRollFixedAngle, Vector3.right);
        }

        //普通のシグモイド関数
        private static float Sigmoid(float x) 
            => SigmoidMax / (1.0f + Mathf.Exp(-(x - SigmoidSlide) * SigmoidGain));
    }
}
