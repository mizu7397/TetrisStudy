using UnityEngine;

namespace BlockPuzzle
{
    /// <summary>ミノの種類</summary>
    public enum PieceType { I = 0, O, T, S, Z, J, L }

    /// <summary>
    /// ミノの形・色・回転補正（SRS準拠のキックテーブル）をまとめた静的データ。
    /// 座標系は「x=右, y=上」。
    /// </summary>
    public static class PieceData
    {
        public const int Count = 7;

        // 回転の基準となる箱のサイズ（I=4x4, O=2x2, その他=3x3）
        public static int BoxSize(PieceType t) => t == PieceType.I ? 4 : (t == PieceType.O ? 2 : 3);

        // 出現時（回転状態0）のセル。箱の左下を(0,0)とした座標
        private static readonly Vector2Int[][] SpawnCells =
        {
            // TODO(第4回): ミノの形を入力する（今は全部のセルが (0,0) の仮データ）
            new Vector2Int[4], // I
            new Vector2Int[4], // O
            new Vector2Int[4], // T
            new Vector2Int[4], // S
            new Vector2Int[4], // Z
            new Vector2Int[4], // J
            new Vector2Int[4], // L
        };

        // [種類][回転状態][セル番号]
        private static Vector2Int[][][] cells;

        public static Vector2Int[] GetCells(PieceType t, int rotation)
        {
            // TODO(第4回): ミノのセルを取得
            return new Vector2Int[4];
        }

        private static void Build()
        {
            // TODO(第6回): 4方向の形を計算
            // 仮：回転しても形が変わらない
            cells = new Vector2Int[Count][][];
            for (int t = 0; t < Count; t++)
                cells[t] = new[] { SpawnCells[t], SpawnCells[t], SpawnCells[t], SpawnCells[t] };
        }

        /// <summary>ミノの基本色（独自のネオン調パレット）</summary>
        public static Color GetColor(PieceType t)
        {
            // TODO(第3回): ミノの色
            return Color.white;
        }

        // ---- SRSキックテーブル ----
        private static readonly Vector2Int[] K_0R = { V(0, 0), V(-1, 0), V(-1, 1), V(0, -2), V(-1, -2) };
        private static readonly Vector2Int[] K_R0 = { V(0, 0), V(1, 0), V(1, -1), V(0, 2), V(1, 2) };
        private static readonly Vector2Int[] K_R2 = { V(0, 0), V(1, 0), V(1, -1), V(0, 2), V(1, 2) };
        private static readonly Vector2Int[] K_2R = { V(0, 0), V(-1, 0), V(-1, 1), V(0, -2), V(-1, -2) };
        private static readonly Vector2Int[] K_2L = { V(0, 0), V(1, 0), V(1, 1), V(0, -2), V(1, -2) };
        private static readonly Vector2Int[] K_L2 = { V(0, 0), V(-1, 0), V(-1, -1), V(0, 2), V(-1, 2) };
        private static readonly Vector2Int[] K_L0 = { V(0, 0), V(-1, 0), V(-1, -1), V(0, 2), V(-1, 2) };
        private static readonly Vector2Int[] K_0L = { V(0, 0), V(1, 0), V(1, 1), V(0, -2), V(1, -2) };

        private static readonly Vector2Int[] I_0R = { V(0, 0), V(-2, 0), V(1, 0), V(-2, -1), V(1, 2) };
        private static readonly Vector2Int[] I_R0 = { V(0, 0), V(2, 0), V(-1, 0), V(2, 1), V(-1, -2) };
        private static readonly Vector2Int[] I_R2 = { V(0, 0), V(-1, 0), V(2, 0), V(-1, 2), V(2, -1) };
        private static readonly Vector2Int[] I_2R = { V(0, 0), V(1, 0), V(-2, 0), V(1, -2), V(-2, 1) };
        private static readonly Vector2Int[] I_2L = { V(0, 0), V(2, 0), V(-1, 0), V(2, 1), V(-1, -2) };
        private static readonly Vector2Int[] I_L2 = { V(0, 0), V(-2, 0), V(1, 0), V(-2, -1), V(1, 2) };
        private static readonly Vector2Int[] I_L0 = { V(0, 0), V(1, 0), V(-2, 0), V(1, -2), V(-2, 1) };
        private static readonly Vector2Int[] I_0L = { V(0, 0), V(-1, 0), V(2, 0), V(-1, 2), V(2, -1) };

        private static readonly Vector2Int[] NoKick = { V(0, 0) };

        private static Vector2Int V(int x, int y) => new Vector2Int(x, y);

        /// <summary>回転 from → to のときに試すオフセット一覧</summary>
        public static Vector2Int[] GetKicks(PieceType t, int from, int to)
        {
            // TODO(第6回): キックテーブルの選択
            return NoKick;
        }
    }
}
