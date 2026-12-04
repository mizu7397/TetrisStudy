using UnityEngine;

namespace BlockPuzzle
{
    /// <summary>
    /// 画像アセットを使わず、ブロック・枠・光などのスプライトをコードで生成する。
    /// 全て白ベースで作り、SpriteRenderer.color / Image.color で着色して使う。
    /// </summary>
    public static class BlockArt
    {
        public static Sprite Block { get; private set; }
        public static Sprite Ghost { get; private set; }
        public static Sprite Cell { get; private set; }
        public static Sprite Panel { get; private set; }
        public static Sprite PanelBorder { get; private set; }
        public static Sprite Glow { get; private set; }
        public static Sprite Square { get; private set; }
        public static Sprite Gradient { get; private set; }

        private static bool built;

        public static void Build()
        {
            if (built) return;
            built = true;
            Block = MakeBlock();
            Ghost = MakeGhost();
            Cell = MakeCell();
            Panel = MakeRoundRect(64, 18, false);
            PanelBorder = MakeRoundRect(64, 18, true);
            Glow = MakeGlow();
            Square = MakeSquare();
            Gradient = MakeGradient();
        }

        private static Texture2D NewTex(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            return tex;
        }

        // 角丸矩形の内側までの距離（正なら内側）
        private static float RoundRectDist(float x, float y, float size, float radius)
        {
            float half = size * 0.5f;
            float px = Mathf.Abs(x - half) - (half - radius);
            float py = Mathf.Abs(y - half) - (half - radius);
            float outside = new Vector2(Mathf.Max(px, 0), Mathf.Max(py, 0)).magnitude;
            float inside = Mathf.Min(Mathf.Max(px, py), 0);
            return radius - (outside + inside);
        }

        private static Sprite MakeBlock()
        {
            const int s = 64;
            var tex = NewTex(s, s);
            var px = new Color[s * s];
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float fx = x + 0.5f, fy = y + 0.5f;
                    // 外周に1pxの余白を取った角丸矩形
                    float d = RoundRectDist(fx - 1, fy - 1, s - 2, 9);
                    float a = Mathf.Clamp01(d);

                    float v;
                    if (d < 5f)
                    {
                        // ベベル：上と左は明るく、下と右は暗く
                        float tl = (fy / s) * 0.6f + (1f - fx / s) * 0.4f;
                        v = Mathf.Lerp(0.45f, 1.0f, tl);
                    }
                    else
                    {
                        // 内側：上から下への緩いグラデーション
                        v = Mathf.Lerp(0.70f, 0.92f, fy / s);
                        // 左上の光沢
                        float gx = (fx - s * 0.32f) / (s * 0.30f);
                        float gy = (fy - s * 0.70f) / (s * 0.18f);
                        float gloss = Mathf.Clamp01(1f - (gx * gx + gy * gy));
                        v = Mathf.Lerp(v, 1f, gloss * 0.55f);
                    }
                    px[y * s + x] = new Color(v, v, v, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
        }

        private static Sprite MakeGhost()
        {
            const int s = 64;
            var tex = NewTex(s, s);
            var px = new Color[s * s];
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float d = RoundRectDist(x + 0.5f - 2, y + 0.5f - 2, s - 4, 9);
                    float a;
                    if (d < 0) a = 0;
                    else if (d < 4f) a = Mathf.Clamp01(d) * 0.9f;
                    else a = 0.16f;
                    px[y * s + x] = new Color(1, 1, 1, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
        }

        private static Sprite MakeCell()
        {
            const int s = 64;
            var tex = NewTex(s, s);
            var px = new Color[s * s];
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    bool edge = x < 1 || y < 1 || x >= s - 1 || y >= s - 1;
                    float a = edge ? 0.55f : 0.0f;
                    // 角に小さな点
                    if ((x < 4 || x >= s - 4) && (y < 4 || y >= s - 4)) a = 0.9f;
                    px[y * s + x] = new Color(1, 1, 1, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
        }

        private static Sprite MakeRoundRect(int s, int radius, bool borderOnly)
        {
            var tex = NewTex(s, s);
            var px = new Color[s * s];
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float d = RoundRectDist(x + 0.5f, y + 0.5f, s, radius);
                    float a = Mathf.Clamp01(d);
                    if (borderOnly)
                    {
                        a *= Mathf.Clamp01(3.5f - d);
                    }
                    px[y * s + x] = new Color(1, 1, 1, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            int b = radius + 2;
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100, 0,
                SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }

        private static Sprite MakeGlow()
        {
            const int s = 64;
            var tex = NewTex(s, s);
            var px = new Color[s * s];
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = (x + 0.5f) / s * 2 - 1;
                    float dy = (y + 0.5f) / s * 2 - 1;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1 - r);
                    a = a * a;
                    px[y * s + x] = new Color(1, 1, 1, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
        }

        private static Sprite MakeSquare()
        {
            const int s = 8;
            var tex = NewTex(s, s);
            var px = new Color[s * s];
            for (int i = 0; i < px.Length; i++) px[i] = Color.white;
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
        }

        // 縦方向のグラデーション（上が白、下が透明）
        private static Sprite MakeGradient()
        {
            const int w = 4, h = 64;
            var tex = NewTex(w, h);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                float a = (float)y / (h - 1);
                for (int x = 0; x < w; x++) px[y * w + x] = new Color(1, 1, 1, a);
            }
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), h);
        }
    }
}
