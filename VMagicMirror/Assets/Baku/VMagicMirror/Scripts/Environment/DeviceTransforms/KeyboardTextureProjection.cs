using UnityEngine;

namespace Baku.VMagicMirror
{
    // 左右の表示状態や表示演出にかかわらず、生成時のキーボード全体を投影範囲にする。
    public sealed class KeyboardTextureProjection
    {
        private readonly Half _left;
        private readonly Half _right;
        private readonly float _aspect;
        private bool _entire;

        public KeyboardTextureProjection(Mesh left, MeshFilter leftFilter, Mesh right, MeshFilter rightFilter)
        {
            var bounds = left.bounds;
            bounds.Encapsulate(right.bounds);
            _aspect = bounds.size.x / bounds.size.z;
            _left = new Half(left, leftFilter, bounds);
            _right = new Half(right, rightFilter, bounds);
        }

        // 全体用の画像がない場合、正方形でないカスタム画像も従来通りキー全面に貼る。
        public void Apply(Material material, Texture2D entireKeyboardTexture)
        {
            var entire = entireKeyboardTexture != null;
            if (_entire != entire)
            {
                _entire = entire;
                _left.SetMapping(entire);
                _right.SetMapping(entire);
            }

            var scale = Vector2.one;
            if (entire)
            {
                // 画像の縦横比を維持し、外接矩形を埋めるように中央を切り出す。
                var imageAspect = (float)entireKeyboardTexture.width / entireKeyboardTexture.height;
                scale = new Vector2(Mathf.Min(1f, _aspect / imageAspect), Mathf.Min(1f, imageAspect / _aspect));
            }
            material.mainTextureScale = scale;
            material.mainTextureOffset = (Vector2.one - scale) * 0.5f;
        }

        private sealed class Half
        {
            private readonly Mesh _original;
            private readonly MeshFilter _filter;
            private readonly Vector2[] _perKey;
            private readonly Vector2[] _entireKeyboard;

            public Half(Mesh mesh, MeshFilter filter, Bounds bounds)
            {
                _original = mesh;
                _filter = filter;
                _perKey = mesh.uv;
                var vertices = mesh.vertices;
                _entireKeyboard = new Vector2[vertices.Length];
                for (var i = 0; i < vertices.Length; i++)
                {
                    // アバターから見て右が +X、奥（ファンクションキー側）が +Z。
                    var p = vertices[i] - bounds.min;
                    _entireKeyboard[i] = new Vector2(p.x / bounds.size.x, p.z / bounds.size.z);
                }
            }

            public void SetMapping(bool entire)
            {
                var uv = entire ? _entireKeyboard : _perKey;
                _original.uv = uv;

                // Deformable は有効化のたびに元メッシュを複製するため、描画中のメッシュは都度取得する。
                var current = _filter.sharedMesh;
                if (current != null && current != _original)
                {
                    current.uv = uv;
                }
            }
        }
    }
}
