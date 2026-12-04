using System.Collections.Generic;
using UnityEngine;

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
            // TODO(第2回): 角丸の箱メッシュを作る
            return new Mesh(); // 仮：中身が空のメッシュ
        }

        // 端に近いほど細かく分割した座標列（角の丸みをなめらかにするため）
        private static float[] Steps(float half, float r)
        {
            // TODO(第2回): 分割位置の一覧
            return new float[0];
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
            // TODO(第2回): 色と発光色を設定
        }

        /// <summary>ミノの色から、暗い背景でも映えるよう少し発光を足して設定する</summary>
        public void SetPieceColor(Color c, float glow = 0.12f)
        {
            SetColor(c, c * glow);
        }
    }
}
