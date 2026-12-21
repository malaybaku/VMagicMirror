using System;
using System.Linq;
using Baku.VMagicMirror.IK;
using UnityEngine;
using RootMotion;
using RootMotion.FinalIK;
using UniVRM10;

namespace Baku.VMagicMirror
{
    /// <summary> <see cref="VRMLoadControllerHelper"/>の後継版で、VRM1.0形式に対応したもの </summary>
    public static class VRM10LoadControllerHelper
    {
        public readonly struct SetupResult
        {
            public SetupResult(
                FullBodyBipedIK fbbik,
                LimbIK leftLegIk,
                LimbIK rightLegIk,
                TwistRelaxer leftArmTwistRelaxer,
                TwistRelaxer rightArmTwistRelaxer
                )
            {
                Fbbik = fbbik;
                LeftLegIk = leftLegIk;
                RightLegIk = rightLegIk;
                LeftArmTwistRelaxer = leftArmTwistRelaxer;
                RightArmTwistRelaxer = rightArmTwistRelaxer;
            }

            public FullBodyBipedIK Fbbik { get; }
            public LimbIK LeftLegIk { get; }
            public LimbIK RightLegIk { get; }
            public TwistRelaxer LeftArmTwistRelaxer { get; }
            public TwistRelaxer RightArmTwistRelaxer { get; }
        }
        
        public static SetupResult SetupVrm(Vrm10Instance instance, IKTargetTransforms ikTargets)
        {
            
            var animator = instance.GetComponent<Animator>();
            animator.applyRootMotion = false;

            var controlRig = instance.Runtime.ControlRig;
            var controlRigRoot = controlRig.GetBoneTransform(HumanBodyBones.Hips).parent;
            var bipedReferences = LoadReferencesFromVrm(controlRig, controlRigRoot);
            var fbbik = AddFBBIK(controlRig.GetBoneTransform(HumanBodyBones.Hips).parent.gameObject, ikTargets, bipedReferences);
            var (leftLegIk, rightLegIk) = AddLegIK(controlRigRoot.gameObject, ikTargets, bipedReferences);
            
            var (leftTwistRelaxer, rightTwistRelaxer) = AddTwistRelaxer(animator, fbbik);

            //NOTE: 要するに勝手にLookAt結果を代入しなければいい、という話.
            //VRM0ではCurveMapを勝手にいじってたが、これはモデルを尊重してない行為だと思うので廃止
            instance.LookAtTargetType = VRM10ObjectLookAt.LookAtTargetTypes.SpecifiedTransform;
            instance.LookAtTarget = ikTargets.LookAt;
            
            AddLookAtIK(controlRigRoot.gameObject, ikTargets.LookAt, controlRig, bipedReferences.root);
            
            return new SetupResult(fbbik, leftLegIk, rightLegIk, leftTwistRelaxer, rightTwistRelaxer);
        }

        private static FullBodyBipedIK AddFBBIK(GameObject go, IKTargetTransforms ikTargets, BipedReferences reference)
        {
            var fbbik = go.AddComponent<FullBodyBipedIK>();
            fbbik.SetReferences(reference, null);

            //IK目標をロードしたVRMのspineに合わせることで、BodyIKがいきなり動いてしまうのを防ぐ。
            //bodyTargetは実際には多階層なので当て方に注意
            ikTargets.Body.position = reference.spine[0].position;
            fbbik.solver.bodyEffector.target = ikTargets.Body;
            fbbik.solver.bodyEffector.positionWeight = 0.5f;
            //Editorで "FBBIK > Body > Mapping > Maintain Head Rot"を選んだ時の値を↓で入れてる(デフォルト0、ある程度大きくするとLook Atの見栄えがよい)
            fbbik.solver.boneMappings[0].maintainRotationWeight = 0.7f;

            fbbik.solver.leftHandEffector.target = ikTargets.LeftHand;
            fbbik.solver.leftHandEffector.positionWeight = 1.0f;
            fbbik.solver.leftHandEffector.rotationWeight = 1.0f;

            fbbik.solver.rightHandEffector.target = ikTargets.RightHand;
            fbbik.solver.rightHandEffector.positionWeight = 1.0f;
            fbbik.solver.rightHandEffector.rotationWeight = 1.0f;

            //右手のpullを小さくするのはプレゼンモード中にキャラが吹っ飛んでいかないための対策。
            //右だけやるとバランス的におかしいので、左も揃える。
            //※「0でも良いのでは？」という説も近年出ている
            fbbik.solver.rightArmChain.pull = 0.1f;
            fbbik.solver.leftArmChain.pull = 0.1f;

            //NOTE: 足はHipsを巻き込まないように、FBBIKではなくLimbIKで処理する。
            fbbik.solver.leftFootEffector.positionWeight = 0f;
            fbbik.solver.leftFootEffector.rotationWeight = 0f;
            fbbik.solver.leftLegChain.pull = 0f;
            
            fbbik.solver.rightFootEffector.positionWeight = 0f;
            fbbik.solver.rightFootEffector.rotationWeight = 0f;
            fbbik.solver.rightLegChain.pull = 0f;

            fbbik.solver.SetLimbOrientations(new BipedLimbOrientations(
                new BipedLimbOrientations.LimbOrientation(Vector3.forward, Vector3.forward, Vector3.up),
                new BipedLimbOrientations.LimbOrientation(Vector3.forward, Vector3.forward, Vector3.down),
                new BipedLimbOrientations.LimbOrientation(Vector3.forward, Vector3.forward, Vector3.left),
                new BipedLimbOrientations.LimbOrientation(Vector3.forward, Vector3.forward, Vector3.left)
            ));

            return fbbik;
        }

        private static (LimbIK left, LimbIK right) AddLegIK(
            GameObject go,
            IKTargetTransforms ikTargets,
            BipedReferences reference
            )
        {
            var left = AddLegIK(
                go,
                AvatarIKGoal.LeftFoot,
                reference.leftThigh,
                reference.leftCalf,
                reference.leftFoot,
                ikTargets.LeftFoot,
                reference.root
                );

            var right = AddLegIK(
                go,
                AvatarIKGoal.RightFoot,
                reference.rightThigh,
                reference.rightCalf,
                reference.rightFoot,
                ikTargets.RightFoot,
                reference.root
                );

            return (left, right);
        }

        private static LimbIK AddLegIK(
            GameObject go,
            AvatarIKGoal goal,
            Transform thigh,
            Transform calf,
            Transform foot,
            Transform target,
            Transform root
            )
        {
            var limbIk = go.AddComponent<LimbIK>();
            limbIk.solver.goal = goal;
            limbIk.solver.target = target;
            limbIk.solver.IKPositionWeight = 1f;
            limbIk.solver.IKRotationWeight = 0f;
            limbIk.solver.maintainRotationWeight = 1f;
            limbIk.solver.bendModifier = IKSolverLimb.BendModifier.Animation;
            limbIk.solver.SetChain(thigh, calf, foot, root);
            limbIk.enabled = false;

            return limbIk;
        }

        private static void AddLookAtIK(GameObject go, Transform headTarget, Vrm10RuntimeControlRig controlRig, Transform referenceRoot)
        {
            var lookAtIk = go.AddComponent<LookAtIK>();
            lookAtIk.solver.SetChain(
                new[]
                {
                    controlRig.GetBoneTransform(HumanBodyBones.Spine),
                    controlRig.GetBoneTransform(HumanBodyBones.Chest),
                    controlRig.GetBoneTransform(HumanBodyBones.UpperChest),
                    controlRig.GetBoneTransform(HumanBodyBones.Neck),
                }
                    .Where(t => t != null)
                    .ToArray(),
                controlRig.GetBoneTransform(HumanBodyBones.Head),
                Array.Empty<Transform>(),
                referenceRoot
                );

            lookAtIk.solver.target = headTarget;
            lookAtIk.solver.bodyWeight = 0.2f;
            lookAtIk.solver.headWeight = 0.5f;
        }
        
        private static BipedReferences LoadReferencesFromVrm(Vrm10RuntimeControlRig controlRig, Transform root)
        {
            return new BipedReferences()
            {
                root = root,
                pelvis = controlRig.GetBoneTransform(HumanBodyBones.Hips),

                leftThigh = controlRig.GetBoneTransform(HumanBodyBones.LeftUpperLeg),
                leftCalf = controlRig.GetBoneTransform(HumanBodyBones.LeftLowerLeg),
                leftFoot = controlRig.GetBoneTransform(HumanBodyBones.LeftFoot),

                rightThigh = controlRig.GetBoneTransform(HumanBodyBones.RightUpperLeg),
                rightCalf = controlRig.GetBoneTransform(HumanBodyBones.RightLowerLeg),
                rightFoot = controlRig.GetBoneTransform(HumanBodyBones.RightFoot),

                leftUpperArm = controlRig.GetBoneTransform(HumanBodyBones.LeftUpperArm),
                leftForearm = controlRig.GetBoneTransform(HumanBodyBones.LeftLowerArm),
                leftHand = controlRig.GetBoneTransform(HumanBodyBones.LeftHand),

                rightUpperArm = controlRig.GetBoneTransform(HumanBodyBones.RightUpperArm),
                rightForearm = controlRig.GetBoneTransform(HumanBodyBones.RightLowerArm),
                rightHand = controlRig.GetBoneTransform(HumanBodyBones.RightHand),

                head = controlRig.GetBoneTransform(HumanBodyBones.Head),

                spine = new []
                {
                    controlRig.GetBoneTransform(HumanBodyBones.Spine),
                },

                eyes = Array.Empty<Transform>(),
            };
        }

        // NOTE: とくにハンドトラッキング中のねじれの対策として追加する。
        // Word To Motionが動いてるときだけオフにし、それ以外ではつねに動作させて良い想定
        private static (TwistRelaxer left, TwistRelaxer right) AddTwistRelaxer(Animator animator, FullBodyBipedIK fbbik)
        {
            const float Weight = 0.4f;
            const float ParentChildCrossfade = 0.5f;
            
            var leftLowerArm = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            var leftRelaxer = leftLowerArm.gameObject.AddComponent<TwistRelaxer>();
            leftRelaxer.ik = fbbik;
            leftRelaxer.twistSolvers = new[]
            {
                new TwistSolver()
                {
                    transform = leftRelaxer.transform,
                    weight = Weight,
                    parentChildCrossfade = ParentChildCrossfade,
                },
            };

            var rightLowerArm = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            var rightRelaxer = rightLowerArm.gameObject.AddComponent<TwistRelaxer>();
            rightRelaxer.ik = fbbik;
            rightRelaxer.twistSolvers = new[] 
            { 
                new TwistSolver()
                {
                    transform = rightRelaxer.transform,
                    weight = Weight,
                    parentChildCrossfade = ParentChildCrossfade,
                },
            };
            
            return (leftRelaxer, rightRelaxer);
        }
    }
}
