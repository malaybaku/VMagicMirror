using System.Collections.Generic;
using UnityEngine;

namespace Baku.VMagicMirror
{
    // 左右でメッシュを分け、ペンタブ・プレゼン時には右側だけ非表示にできるようにする。
    internal sealed class KeyboardMeshBuilder
    {
        private readonly Mesh _keyMesh;
        private readonly Matrix4x4 _meshToKey;
        private readonly List<CombineInstance> _left = new();
        private readonly List<CombineInstance> _right = new();

        public KeyboardMeshBuilder(Transform keyPrefab)
        {
            var filter = keyPrefab.GetComponentInChildren<MeshFilter>();
            _keyMesh = filter.sharedMesh;
            // KeyRoot 内の板ポリゴン固有の回転とサイズは、打鍵に使う Pose には含めない。
            _meshToKey = keyPrefab.worldToLocalMatrix * filter.transform.localToWorldMatrix;
        }

        public void Add(Pose pose, bool isLeft)
        {
            var instances = isLeft ? _left : _right;
            instances.Add(new CombineInstance
            {
                mesh = _keyMesh,
                transform = Matrix4x4.TRS(pose.position, pose.rotation, Vector3.one) * _meshToKey,
            });
        }

        public (Mesh left, Mesh right) Build()
        {
            var left = new Mesh { name = "Keyboard Left" };
            var right = new Mesh { name = "Keyboard Right" };
            left.CombineMeshes(_left.ToArray());
            right.CombineMeshes(_right.ToArray());
            return (left, right);
        }
    }
}
