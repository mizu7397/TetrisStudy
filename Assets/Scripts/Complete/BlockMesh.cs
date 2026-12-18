using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.UI;

namespace BlockPuzzle
{
    /// <summary>
    /// 3D表示用のメッシュとマテリアルを用意する。
    /// ブロックは角を丸めた立方体（ベベル付き）をコードで生成する。
    /// </summary>
    public static class BlockMesh
    {
        private static Mesh unitBlock;
        private static Material material;
        private static readonly Dictionary<Vector4, Mesh> cache = new Dictionary<Vector4, Mesh>();

        /// <summary>盤面1マス分のブロック（少し隙間を空けた角丸立方体）</summary>
        public static Mesh UnitBlock
        {
            get
            {
                if (unitBlock == null) unitBlock = RoundedBox(new Vector3(0.92f, 0.92f, 0.92f), 0.16f);
                return unitBlock;
            }
        }

        /// <summary>ブロック共通のライティング用マテリアル（色はMaterialPropertyBlockで指定）</summary>
        public static Material Material
        {
            get
            {
                if (material != null) return material;
                material = Resources.Load<Material>("BlockPuzzle/BlockLit");
                if (material == null)
                {
                    var shader = Shader.Find("Universal Render Pipeline/Lit");
                    if (shader == null) shader = Shader.Find("Standard");
                    material = new Material(shader);
                    material.SetFloat("_Smoothness", 0.78f);
                    material.EnableKeyword("_EMISSION");
                    material.enableInstancing = true;
                }
                return material;
            }
        }

        /// <summary>サイズと角の丸みを指定して角丸の箱メッシュを作る</summary>
        public static Mesh RoundedBox(Vector3 size, float radius)
        {
            var key = new Vector4(size.x, size.y, size.z, radius);
            if (cache.TryGetValue(key, out var cached)) return cached;
            Vector3 h = size * 0.5f;
            float r = Mathf.Min(radius, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.98f);
            Vector3 inner = h - Vector3.one * r;
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var tris = new List<int>();
            Vector3[] faces = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            foreach (var n in faces)
            {
                Vector3 u = n.x != 0 ? Vector3.forward : Vector3.right;
                Vector3 v = Vector3.Cross(n, u);
                float hu = Mathf.Abs(Vector3.Dot(u, h));
                float hv = Mathf.Abs(Vector3.Dot(v, h));
                float hn = Mathf.Abs(Vector3.Dot(n, h));
                float[] cu = Steps(hu, r);
                float[] cv = Steps(hv, r);
                int count = cu.Length;
                int start = verts.Count;
                for (int j = 0; j < count; j++)
                {
                    for (int i = 0;i < count; i++)
                    {
                        Vector3 p = n * hn + u * cu[i] + v * cv[j];
                        Vector3 c = new Vector3(
                            Mathf.Clamp(p.x, -inner.x, inner.x),
                            Mathf.Clamp(p.y, -inner.y, inner.y), 
                            Mathf.Clamp(p.z, -inner.z, inner.z));
                        Vector3 nn = (p - c).normalized;
                        verts.Add(c + nn * r);
                        norms.Add(nn);
                    }
                }
                for (int j = 0; j < count -1; j++)
                {
                    for (int i = 0; i < count - 1; i++)
                    {
                        int a = start + j * count + i;
                        int b = a + 1;
                        int c = a + count;
                        int d = c + 1;
                        tris.Add(a); tris.Add(b); tris.Add(c); tris.Add(b); tris.Add(d); tris.Add(c);
                    }
                }
            }
            var mesh = new Mesh { name = "RoundedBox" };
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            cache[key] = mesh;
            return mesh;
            // TODO(第2回): 角丸の箱メッシュを作る
        }

        // 端に近いほど細かく分割した座標列（角の丸みをなめらかにするため）
        private static float[] Steps(float half, float r)
        {
            // TODO(第2回): 分割位置の一覧
            return new[]
            {
                -half,-half +r*0.08f,-half +r * 0.3f,-half+r*0.62f,-half+r,half-r,half-r*0.62f,half-r*0.3f,half-r*0.08f,half
            };
        }
    }

    /// <summary>
    /// 1個の3Dブロック。色と発光色をMaterialPropertyBlockで変える。
    /// </summary>
    public class Block3D
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        public readonly Transform transform;
        private readonly MeshRenderer renderer;
        private readonly MaterialPropertyBlock mpb = new MaterialPropertyBlock();
        private Color lastBase = new Color(-1, 0, 0), lastEmission = new Color(-1, 0, 0);
        private bool visible = true;

        public Block3D(string name, Transform parent, Mesh mesh, bool castShadows = true)
        {
            var go = new GameObject(name);
            transform = go.transform;
            transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = BlockMesh.Material;
            renderer.shadowCastingMode = castShadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = true;
        }

        public bool Visible
        {
            get => visible;
            set
            {
                if (visible == value) return;
                visible = value;
                renderer.enabled = value;
            }
        }

        public void SetColor(Color baseColor, Color emission)
        {
            if(baseColor == lastBase && emission == lastEmission) return;
            lastBase = baseColor;
            lastEmission = emission;
            mpb.SetColor(BaseColorId, baseColor);
            mpb.SetColor(ColorId, baseColor);
            mpb.SetColor(EmissionId, emission);
            renderer.SetPropertyBlock(mpb);
            // TODO(第2回): 色と発光色を設定
        }

        /// <summary>ミノの色から、暗い背景でも映えるよう少し発光を足して設定する</summary>
        public void SetPieceColor(Color c, float glow = 0.12f)
        {
            SetColor(c, c * glow);
        }
    }
}
