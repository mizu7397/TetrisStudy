// 穴抜けの間だけ「未使用の変数」の警告を止める（第10回の最後にこの2行を削除する）
#pragma warning disable 0414, 0649
using System.Collections.Generic;
using UnityEngine;

namespace BlockPuzzle
{
    /// <summary>
    /// パーティクル・画面揺れなどの演出をまとめて扱う。
    /// 破片は3Dの小さなブロック、光の粒はスプライトで表現し、それぞれプールして使い回す。
    /// </summary>
    public class FxSystem : MonoBehaviour
    {
        private class Shard
        {
            public Block3D block;
            public Vector3 vel, spin;
            public float life, maxLife, size;
            public bool active;
        }

        private class Glow
        {
            public SpriteRenderer sr;
            public Vector3 vel;
            public float life, maxLife, size;
            public Color color;
            public bool active;
        }

        private readonly List<Shard> shards = new List<Shard>();
        private readonly List<Glow> glows = new List<Glow>();
        private Mesh shardMesh;

        private Transform shakeTarget;
        private Vector3 shakeBase;
        private float shakeTime, shakeAmount;

        public void SetShakeTarget(Transform t)
        {
            shakeTarget = t;
            shakeBase = t.localPosition;
        }

        public void Shake(float amount, float time)
        {
            // TODO(第9回): 画面揺れの開始
        }

        private Shard GetShard()
        {
            // TODO(第9回): 破片をプールから取る
            return null;
        }

        private Glow GetGlow()
        {
            // TODO(第9回): 光の粒をプールから取る
            return null;
        }

        /// <summary>ブロックが砕けて飛び散る演出</summary>
        public void Burst(Vector3 pos, Color color, int count, float speed, float size = 0.3f)
        {
            // TODO(第9回): 破片が飛び散る
        }

        /// <summary>ふわっと光る粒</summary>
        public void Spark(Vector3 pos, Color color, Vector3 vel, float life, float size)
        {
            // TODO(第9回): 光の粒
        }

        private void Update()
        {
            // TODO(第9回): 破片・粒・揺れを動かす
        }
    }
}
