using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BlockPuzzle
{
    /// <summary>
    /// スコア表示・各種パネル・タイトル/ポーズ/ゲームオーバー画面をコードで構築する。
    /// ワールド空間Canvasを使い、盤面と同じ座標（1マス=1ユニット）で配置する。
    /// </summary>
    public class GameHud : MonoBehaviour
    {
        // ---- 配色 ----
        public static readonly Color PanelColor = new Color(0.06f, 0.08f, 0.17f, 0.88f);
        public static readonly Color BorderColor = new Color(0.36f, 0.55f, 1.00f, 0.55f);
        public static readonly Color LabelColor = new Color(0.55f, 0.66f, 0.92f, 1f);
        public static readonly Color ValueColor = new Color(0.96f, 0.97f, 1.00f, 1f);
        public static readonly Color AccentColor = new Color(0.40f, 0.90f, 1.00f, 1f);

        // 盤面座標の原点からのオフセット（Canvasの左下）
        private static readonly Vector2 CanvasOrigin = new Vector2(-20, -20);

        private Font font;
        private Canvas backCanvas, frontCanvas;

        private Text scoreText, bestText, levelText, linesText, timeText, comboText, b2bText;
        private Image progressFill;

        private GameObject titleOverlay, pauseOverlay, gameOverOverlay, countdownOverlay;
        private Text countdownText, finalScoreText, finalBestText, newRecordText, finalStatsText;

        private class Popup { public Text text; public float life; public float maxLife; public Vector2 basePos; }
        private readonly List<Popup> popups = new List<Popup>();

        public Action OnStartPressed, OnRetryPressed, OnResumePressed, OnTitlePressed;

        // ---- レイアウト定数（盤面は x:0..10, y:0..20） ----
        public static readonly Vector2 HoldCenter = new Vector2(-3.2f, 17.3f);
        public static readonly Vector2 NextFirst = new Vector2(13.2f, 17.0f);
        public const float NextSpacing = 2.35f;

        public void Build(Camera cam)
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // 奥のパネルはブロックより後ろ、文字や画面は手前に置いて立体的に重ねる
            backCanvas = MakeCanvas("HUD Back", cam, -10, 0.6f);
            frontCanvas = MakeCanvas("HUD Front", cam, 100, -0.9f);

            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }

            BuildLeftPanel();
            BuildRightPanel();
            // ポップアップ文字はオーバーレイより奥に描画されるよう先に作る
            for (int i = 0; i < 5; i++)
            {
                var t = MakeText(frontCanvas.transform, "", new Vector2(5, 10), new Vector2(12, 1.2f), 64, ValueColor, TextAnchor.MiddleCenter);
                t.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.8f);
                t.gameObject.SetActive(false);
                popups.Add(new Popup { text = t });
            }
            BuildOverlays();
        }

        private void ClearPopups()
        {
            foreach (var p in popups)
            {
                p.life = 0;
                p.text.gameObject.SetActive(false);
            }
        }

        // ---------------- 構築ヘルパー ----------------

        private Canvas MakeCanvas(string name, Camera cam, int order, float z)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = cam;
            canvas.sortingOrder = order;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 2;
            go.AddComponent<GraphicRaycaster>();
            var rt = (RectTransform)go.transform;
            rt.pivot = Vector2.zero;
            rt.sizeDelta = new Vector2(6000, 6000);
            rt.localPosition = new Vector3(CanvasOrigin.x, CanvasOrigin.y, z);
            rt.localScale = Vector3.one * 0.01f;
            return canvas;
        }

        private static RectTransform Place(GameObject go, Transform parent, Vector2 worldCenter, Vector2 worldSize)
        {
            var rt = go.GetComponent<RectTransform>();
            if (rt == null) rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = (worldCenter - CanvasOrigin) * 100f;
            rt.sizeDelta = worldSize * 100f;
            return rt;
        }

        private static RectTransform PlaceLocal(GameObject go, Transform parent, Vector2 localCenter, Vector2 size)
        {
            var rt = go.GetComponent<RectTransform>();
            if (rt == null) rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = localCenter * 100f;
            rt.sizeDelta = size * 100f;
            return rt;
        }

        private Image MakePanel(Transform parent, Vector2 center, Vector2 size, Color fill, Color border)
        {
            var go = new GameObject("Panel");
            Place(go, parent, center, size);
            var img = go.AddComponent<Image>();
            img.sprite = BlockArt.Panel;
            img.type = Image.Type.Sliced;
            img.color = fill;
            img.raycastTarget = false;

            var b = new GameObject("Border");
            var brt = b.AddComponent<RectTransform>();
            brt.SetParent(go.transform, false);
            brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one;
            brt.offsetMin = brt.offsetMax = Vector2.zero;
            var bimg = b.AddComponent<Image>();
            bimg.sprite = BlockArt.PanelBorder;
            bimg.type = Image.Type.Sliced;
            bimg.color = border;
            bimg.raycastTarget = false;
            return img;
        }

        private Text MakeText(Transform parent, string s, Vector2 center, Vector2 size, int fontSize, Color color, TextAnchor anchor, bool local = false)
        {
            var go = new GameObject("Text");
            if (local) PlaceLocal(go, parent, center, size); else Place(go, parent, center, size);
            var t = go.AddComponent<Text>();
            t.font = font;
            t.text = s;
            t.fontSize = fontSize;
            t.fontStyle = FontStyle.Bold;
            t.color = color;
            t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        private Button MakeButton(Transform parent, string label, Vector2 localCenter, Action onClick, Color color)
        {
            var go = new GameObject("Button " + label);
            PlaceLocal(go, parent, localCenter, new Vector2(4.6f, 1.05f));
            var img = go.AddComponent<Image>();
            img.sprite = BlockArt.Panel;
            img.type = Image.Type.Sliced;
            img.color = color;
            var btn = go.AddComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f);
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f);
            colors.fadeDuration = 0.08f;
            btn.colors = colors;
            btn.onClick.AddListener(() => onClick?.Invoke());
            MakeText(go.transform, label, Vector2.zero, new Vector2(4.6f, 1.05f), 40, new Color(0.04f, 0.06f, 0.14f), TextAnchor.MiddleCenter, true);
            return btn;
        }

        private GameObject MakeOverlay(string name, float height)
        {
            var go = new GameObject(name);
            Place(go, frontCanvas.transform, new Vector2(5f, 10f), new Vector2(10.6f, 20.6f));
            var dim = go.AddComponent<Image>();
            dim.sprite = BlockArt.Panel;
            dim.type = Image.Type.Sliced;
            dim.color = new Color(0.02f, 0.03f, 0.08f, 0.78f);

            var card = new GameObject("Card");
            PlaceLocal(card, go.transform, Vector2.zero, new Vector2(9.4f, height));
            var img = card.AddComponent<Image>();
            img.sprite = BlockArt.Panel;
            img.type = Image.Type.Sliced;
            img.color = new Color(0.08f, 0.10f, 0.22f, 0.96f);
            var b = new GameObject("Border");
            var brt = b.AddComponent<RectTransform>();
            brt.SetParent(card.transform, false);
            brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one;
            brt.offsetMin = brt.offsetMax = Vector2.zero;
            var bimg = b.AddComponent<Image>();
            bimg.sprite = BlockArt.PanelBorder;
            bimg.type = Image.Type.Sliced;
            bimg.color = AccentColor * new Color(1, 1, 1, 0.8f);
            bimg.raycastTarget = false;
            go.SetActive(false);
            return go;
        }

        private Text StatPair(string label, float y)
        {
            MakeText(backCanvas.transform, label, new Vector2(-3.2f, y + 0.55f), new Vector2(4.6f, 0.5f), 30, LabelColor, TextAnchor.MiddleCenter);
            var v = MakeText(backCanvas.transform, "0", new Vector2(-3.2f, y - 0.2f), new Vector2(4.6f, 0.8f), 54, ValueColor, TextAnchor.MiddleCenter);
            v.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.6f);
            return v;
        }

        private void BuildLeftPanel()
        {
            // HOLD
            MakePanel(backCanvas.transform, new Vector2(-3.2f, 17.55f), new Vector2(5.2f, 4.7f), PanelColor, BorderColor);
            MakeText(backCanvas.transform, "HOLD", new Vector2(-3.2f, 19.35f), new Vector2(5, 0.6f), 34, LabelColor, TextAnchor.MiddleCenter);

            // スコア類
            MakePanel(backCanvas.transform, new Vector2(-3.2f, 9.55f), new Vector2(5.2f, 10.5f), PanelColor, BorderColor);
            scoreText = StatPair("SCORE", 13.6f);
            bestText = StatPair("BEST", 11.6f);
            levelText = StatPair("LEVEL", 9.6f);
            linesText = StatPair("LINES", 7.6f);
            timeText = StatPair("TIME", 5.6f);
            scoreText.color = AccentColor;

            // 操作説明
            MakePanel(backCanvas.transform, new Vector2(-3.2f, 1.9f), new Vector2(5.2f, 3.9f), PanelColor * new Color(1, 1, 1, 0.7f), BorderColor * new Color(1, 1, 1, 0.5f));
            string[] keys = { "LEFT / RIGHT", "DOWN", "SPACE", "UP / X", "Z / CTRL", "C / SHIFT", "ESC" };
            string[] acts = { "MOVE", "SOFT DROP", "HARD DROP", "ROTATE R", "ROTATE L", "HOLD", "PAUSE" };
            var k = MakeText(backCanvas.transform, string.Join("\n", keys), new Vector2(-3.25f, 1.9f), new Vector2(4.6f, 3.6f), 28, ValueColor, TextAnchor.MiddleLeft);
            var a = MakeText(backCanvas.transform, string.Join("\n", acts), new Vector2(-3.15f, 1.9f), new Vector2(4.6f, 3.6f), 28, LabelColor, TextAnchor.MiddleRight);
            k.lineSpacing = a.lineSpacing = 1.1f;
        }

        private void BuildRightPanel()
        {
            MakePanel(backCanvas.transform, new Vector2(13.2f, 13.05f), new Vector2(5.2f, 13.7f), PanelColor, BorderColor);
            MakeText(backCanvas.transform, "NEXT", new Vector2(13.2f, 19.35f), new Vector2(5, 0.6f), 34, LabelColor, TextAnchor.MiddleCenter);

            MakePanel(backCanvas.transform, new Vector2(13.2f, 2.95f), new Vector2(5.2f, 6.0f), PanelColor, BorderColor);
            MakeText(backCanvas.transform, "LEVEL UP", new Vector2(13.2f, 5.3f), new Vector2(5, 0.5f), 28, LabelColor, TextAnchor.MiddleCenter);

            // レベル進捗バー
            var barBg = new GameObject("BarBg");
            Place(barBg, backCanvas.transform, new Vector2(13.2f, 4.55f), new Vector2(4.2f, 0.42f));
            var bgImg = barBg.AddComponent<Image>();
            bgImg.sprite = BlockArt.Panel; bgImg.type = Image.Type.Sliced;
            bgImg.color = new Color(1, 1, 1, 0.08f);
            bgImg.raycastTarget = false;

            var fill = new GameObject("BarFill");
            var frt = fill.AddComponent<RectTransform>();
            frt.SetParent(barBg.transform, false);
            frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one;
            frt.offsetMin = new Vector2(4, 4); frt.offsetMax = new Vector2(-4, -4);
            progressFill = fill.AddComponent<Image>();
            progressFill.sprite = BlockArt.Square;
            progressFill.type = Image.Type.Filled;
            progressFill.fillMethod = Image.FillMethod.Horizontal;
            progressFill.color = AccentColor;
            progressFill.fillAmount = 0;
            progressFill.raycastTarget = false;

            MakeText(backCanvas.transform, "COMBO", new Vector2(13.2f, 3.55f), new Vector2(5, 0.5f), 28, LabelColor, TextAnchor.MiddleCenter);
            comboText = MakeText(backCanvas.transform, "-", new Vector2(13.2f, 2.85f), new Vector2(5, 0.8f), 48, ValueColor, TextAnchor.MiddleCenter);
            MakeText(backCanvas.transform, "BACK-TO-BACK", new Vector2(13.2f, 1.95f), new Vector2(5, 0.5f), 28, LabelColor, TextAnchor.MiddleCenter);
            b2bText = MakeText(backCanvas.transform, "-", new Vector2(13.2f, 1.2f), new Vector2(5, 0.8f), 48, ValueColor, TextAnchor.MiddleCenter);
        }

        private void BuildOverlays()
        {
            // ---- タイトル ----
            titleOverlay = MakeOverlay("Title", 13.5f);
            var card = titleOverlay.transform.GetChild(0);
            var logo1 = MakeText(card, "BLOCK", new Vector2(0, 4.9f), new Vector2(9, 1.6f), 150, AccentColor, TextAnchor.MiddleCenter, true);
            logo1.gameObject.AddComponent<Outline>().effectColor = new Color(0.1f, 0.3f, 1f, 0.6f);
            var logo2 = MakeText(card, "DROP", new Vector2(0, 3.4f), new Vector2(9, 1.6f), 150, new Color(1f, 0.55f, 0.75f), TextAnchor.MiddleCenter, true);
            logo2.gameObject.AddComponent<Outline>().effectColor = new Color(0.8f, 0.1f, 0.4f, 0.6f);
            MakeText(card, "A FALLING BLOCK PUZZLE", new Vector2(0, 2.2f), new Vector2(9, 0.5f), 28, LabelColor, TextAnchor.MiddleCenter, true);
            var info = MakeText(card,
                "Clear lines to score.\nStack 10 lines to level up.\nHow far can you go?",
                new Vector2(0, 0.6f), new Vector2(8.6f, 2f), 32, ValueColor, TextAnchor.MiddleCenter, true);
            info.lineSpacing = 1.2f;
            MakeButton(card, "START", new Vector2(0, -1.6f), () => OnStartPressed?.Invoke(), AccentColor);
            MakeText(card, "PRESS  ENTER", new Vector2(0, -2.7f), new Vector2(9, 0.5f), 28, LabelColor, TextAnchor.MiddleCenter, true);
            MakeText(card, "BEST", new Vector2(0, -3.9f), new Vector2(9, 0.5f), 28, LabelColor, TextAnchor.MiddleCenter, true);
            titleBestText = MakeText(card, "0", new Vector2(0, -4.7f), new Vector2(9, 0.9f), 56, ValueColor, TextAnchor.MiddleCenter, true);

            // ---- ポーズ ----
            pauseOverlay = MakeOverlay("Pause", 7.0f);
            card = pauseOverlay.transform.GetChild(0);
            MakeText(card, "PAUSED", new Vector2(0, 2.2f), new Vector2(9, 1.2f), 100, AccentColor, TextAnchor.MiddleCenter, true);
            MakeButton(card, "RESUME", new Vector2(0, 0.4f), () => OnResumePressed?.Invoke(), AccentColor);
            MakeButton(card, "RETRY", new Vector2(0, -0.9f), () => OnRetryPressed?.Invoke(), new Color(1f, 0.84f, 0.3f));
            MakeButton(card, "TITLE", new Vector2(0, -2.2f), () => OnTitlePressed?.Invoke(), new Color(0.7f, 0.75f, 0.9f));

            // ---- ゲームオーバー ----
            gameOverOverlay = MakeOverlay("GameOver", 12.5f);
            card = gameOverOverlay.transform.GetChild(0);
            var go = MakeText(card, "GAME OVER", new Vector2(0, 4.9f), new Vector2(9, 1.4f), 110, new Color(1f, 0.4f, 0.5f), TextAnchor.MiddleCenter, true);
            go.gameObject.AddComponent<Outline>().effectColor = new Color(0.6f, 0f, 0.2f, 0.6f);
            MakeText(card, "SCORE", new Vector2(0, 3.5f), new Vector2(9, 0.5f), 30, LabelColor, TextAnchor.MiddleCenter, true);
            finalScoreText = MakeText(card, "0", new Vector2(0, 2.6f), new Vector2(9, 1.2f), 96, AccentColor, TextAnchor.MiddleCenter, true);
            newRecordText = MakeText(card, "NEW RECORD!", new Vector2(0, 1.6f), new Vector2(9, 0.6f), 40, new Color(1f, 0.84f, 0.3f), TextAnchor.MiddleCenter, true);
            finalBestText = MakeText(card, "BEST 0", new Vector2(0, 0.8f), new Vector2(9, 0.6f), 34, ValueColor, TextAnchor.MiddleCenter, true);
            finalStatsText = MakeText(card, "", new Vector2(0, -0.6f), new Vector2(9, 1.6f), 30, LabelColor, TextAnchor.MiddleCenter, true);
            finalStatsText.lineSpacing = 1.2f;
            MakeButton(card, "RETRY", new Vector2(0, -2.6f), () => OnRetryPressed?.Invoke(), AccentColor);
            MakeButton(card, "TITLE", new Vector2(0, -3.9f), () => OnTitlePressed?.Invoke(), new Color(0.7f, 0.75f, 0.9f));
            MakeText(card, "R : RETRY     ESC : TITLE", new Vector2(0, -5.0f), new Vector2(9, 0.5f), 26, LabelColor, TextAnchor.MiddleCenter, true);

            // ---- カウントダウン ----
            countdownOverlay = new GameObject("Countdown");
            Place(countdownOverlay, frontCanvas.transform, new Vector2(5, 10), new Vector2(10, 4));
            countdownText = MakeText(countdownOverlay.transform, "3", Vector2.zero, new Vector2(10, 4), 260, ValueColor, TextAnchor.MiddleCenter, true);
            countdownText.gameObject.AddComponent<Outline>().effectColor = new Color(0.1f, 0.4f, 1f, 0.7f);
            countdownOverlay.SetActive(false);
        }

        private Text titleBestText;

        // ---------------- 外部から呼ぶ更新処理 ----------------

        public void SetStats(int score, int best, int level, int lines, float time)
        {
            // TODO(第7回): スコア表示
        }

        public void SetCombo(int combo, int b2b)
        {
            // TODO(第8回): REN/B2Bの表示
        }

        public void ShowPopup(string text, Color color, float yOffset = 0f, int size = 64)
        {
            Popup target = null;
            foreach (var p in popups) if (p.life <= 0) { target = p; break; }
            if (target == null) target = popups[0];
            target.text.text = text;
            target.text.color = color;
            target.text.fontSize = size;
            target.maxLife = target.life = 1.3f;
            target.basePos = new Vector2(5f, 11.5f + yOffset);
            target.text.gameObject.SetActive(true);
        }

        public void ShowTitle(int best)
        {
            HideAll();
            titleBestText.text = best.ToString("N0");
            titleOverlay.SetActive(true);
        }

        public void ShowPause(bool on)
        {
            if (on) ClearPopups();
            pauseOverlay.SetActive(on);
        }

        public void ShowGameOver(int score, int best, bool record, int level, int lines, float time)
        {
            // TODO(第10回): ゲームオーバー画面
            HideAll();
            gameOverOverlay.SetActive(true);
        }

        public void ShowCountdown(string s)
        {
            countdownOverlay.SetActive(!string.IsNullOrEmpty(s));
            countdownText.text = s;
            countdownText.transform.localScale = Vector3.one * 1.4f;
        }

        public void HideAll()
        {
            ClearPopups();
            titleOverlay.SetActive(false);
            pauseOverlay.SetActive(false);
            gameOverOverlay.SetActive(false);
            countdownOverlay.SetActive(false);
        }

        public bool IsGameOverVisible => gameOverOverlay.activeSelf;

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            foreach (var p in popups)
            {
                if (p.life <= 0) continue;
                p.life -= dt;
                float k = 1f - p.life / p.maxLife;
                var rt = p.text.rectTransform;
                rt.anchoredPosition = (p.basePos + new Vector2(0, k * 1.2f) - CanvasOrigin) * 100f;
                float scale = k < 0.12f ? Mathf.Lerp(1.6f, 1f, k / 0.12f) : 1f;
                rt.localScale = Vector3.one * scale;
                var c = p.text.color;
                c.a = k > 0.7f ? Mathf.Lerp(1f, 0f, (k - 0.7f) / 0.3f) : 1f;
                p.text.color = c;
                if (p.life <= 0) p.text.gameObject.SetActive(false);
            }

            if (countdownOverlay.activeSelf)
            {
                var tr = countdownText.transform;
                tr.localScale = Vector3.Lerp(tr.localScale, Vector3.one, dt * 10f);
            }
        }
    }
}
