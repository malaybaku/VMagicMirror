using System;
using Baku.VMagicMirror.IK.Utils;
using RootMotion.FinalIK;
using UnityEngine;

namespace Baku.VMagicMirror.IK
{
    /// <summary>ロード時の姿勢で作った拍手の軌道を、現在の胸の位置と向きに合わせる。</summary>
    internal sealed class ClapMotionBodyFollow : IDisposable
    {
        private readonly Transform _root;
        private readonly Transform _chest;
        private readonly IKSolverFullBodyBiped _solver;
        private readonly Pose _referenceChest;
        private Pose _chestInRoot;

        public ClapMotionBodyFollow(VrmLoadedInfo info)
        {
            _root = info.VrmRoot;
            _chest = info.AvatarBones.Chest != null ? info.AvatarBones.Chest : info.AvatarBones.Spine;
            _referenceChest = new Pose(_chest.position, _chest.rotation);
            _solver = info.FbbIk.solver;
            CaptureChest();
            _solver.OnPostUpdate += CaptureChest;
        }

        public void Dispose() => _solver.OnPostUpdate -= CaptureChest;

        // 前フレームのIK適用後の姿勢をルート相対で保存し、顔トラッキングによるルート移動は今フレームの値を使う。
        private void CaptureChest()
        {
            _chestInRoot = new Pose(
                _root.InverseTransformPoint(_chest.position),
                Quaternion.Inverse(_root.rotation) * _chest.rotation
            );
        }

        // ロード時の胸の位置を中心に回転し、現在の胸の位置へ移動する共通の変換。
        private Pose GetBodyMotion()
        {
            var rotation = _root.rotation * _chestInRoot.rotation * Quaternion.Inverse(_referenceChest.rotation);
            var position = _root.TransformPoint(_chestInRoot.position) - rotation * _referenceChest.position;
            return new Pose(position, rotation);
        }

        public HandPoses ToReference(IIKData left, IIKData right)
        {
            var motion = GetBodyMotion();
            var inverse = Quaternion.Inverse(motion.rotation);
            HandPose Convert(IIKData hand) =>
                new(inverse * (hand.Position - motion.position), inverse * hand.Rotation);

            return new HandPoses(Convert(left), Convert(right));
        }

        public HandPoses ToWorld(HandPoses poses)
        {
            var motion = GetBodyMotion();
            HandPose Convert(HandPose hand) =>
                new(motion.position + motion.rotation * hand.Position, motion.rotation * hand.Rotation);

            return new HandPoses(Convert(poses.Left), Convert(poses.Right));
        }
    }
}
