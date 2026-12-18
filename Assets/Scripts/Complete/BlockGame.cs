// 穴抜けの間だけ「未使用の変数」の警告を止める（第10回の最後にこの2行を削除する）
#pragma warning disable 0414, 0649
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace BlockPuzzle
{
    /// <summary>
    /// 落ち物パズルの本体。盤面・操作・得点・演出の制御を一括で行う。
    /// 空のGameObjectにこのスクリプトを付けるだけで動作する（カメラ・UIも自動生成）。
    ///
    /// 主な仕様
    ///  - 7種1セットのランダム（7-bag）、NEXT 5個、HOLD
    ///  - SRS準拠の回転＋壁蹴り、ゴースト表示
    ///  - 接地後の固定猶予（ロックディレイ、操作でリセット最大15回）
    ///  - DAS/ARRによる横移動の連続入力
    ///  - Tスピン判定、REN（コンボ）、Back-to-Back、全消しボーナス
    ///  - 10ライン毎にレベルアップして落下速度上昇、ハイスコア保存
    /// </summary>
    public class BlockGame : MonoBehaviour
    {
        // ---------------- 設定 ----------------
        public const int Width = 10;
        public const int Height = 24;     // 内部的な高さ（上部に見えない領域あり）
        public const int Visible = 20;    // 表示する高さ

        [Header("操作感")]
        public float das = 0.15f;           // 押しっぱなしから連続移動が始まるまでの時間
        public float arr = 0.035f;          // 連続移動の間隔
        public float softDropInterval = 0.03f;
        public float lockDelay = 0.5f;
        public int maxLockResets = 15;
        public float lineClearTime = 0.35f;

        [Header("開始レベル")]
        public int startLevel = 1;

        private const string BestKey = "BlockPuzzle.Best";

        // ---------------- 状態 ----------------
        private enum State { Title, Countdown, Playing, Clearing, Paused, GameOver }
        private State state = State.Title;
        private State stateBeforePause;

        private int[,] board = new int[Width, Height]; // 0=空, 1..7=ミノ種類+1
        private float[,] cellFlash = new float[Width, Height];

        private PieceType current;
        private int rot;
        private Vector2Int pos; // 回転用の箱の左下座標
        private bool hasPiece;

        private PieceType? hold;
        private bool holdUsed;
        private readonly List<PieceType> queue = new List<PieceType>();

        private float gravityTimer, lockTimer, softTimer;
        private int lockResets, lowestY;
        private bool lastWasRotate;
        private int lastKick;

        private int score, best, level, lines, combo = -1, b2b = -1;
        private float playTime;
        private bool newRecord;

        private readonly List<int> clearingRows = new List<int>();
        private float clearTimer;
        private float countdownTimer;
        private int countdownStep;

        // 横移動の入力管理
        private int moveDir;
        private float dasTimer, arrTimer;

        // ---------------- 表示 ----------------
        private Camera cam;
        private Transform world;
        private GameHud hud;
        private FxSystem fx;
        private SfxPlayer sfx;

        private Block3D[,] cellBlocks;
        private Block3D[] activeBlocks, holdBlocks;
        private Block3D[][] nextBlocks;
        private Transform holdGroup;
        private Transform[] nextGroups;
        private SpriteRenderer[] ghostRenderers;
        private SpriteRenderer[] rowFlash;
        private SpriteRenderer frameGlow;
        private Block3D[] rails;
        private readonly List<(SpriteRenderer sr, float life)> trails = new List<(SpriteRenderer, float)>();
        private readonly List<(Block3D block, Vector3 vel, Vector3 spin)> ambient = new List<(Block3D, Vector3, Vector3)>();
        private float frameFlash;
        private static readonly Color RailColor = new Color(0.10f, 0.12f, 0.22f);
        private static readonly Color RailGlow = new Color(0.25f, 0.55f, 1.6f);

        // 操作中ミノの表示位置（なめらかに追従させる）
        private readonly Vector3[] activeVisual = new Vector3[4];
        private int pieceSerial, drawnSerial = -1;

        // カメラ
        private const float CameraFov = 34f;
        private const float CameraPitch = 10f; // 少し上から見下ろす角度
        private float cameraYaw;
        private static readonly Vector2 ContentCenter = new Vector2(5f, 10.4f);
        private static readonly Vector2 ContentSize = new Vector2(23.0f, 23.2f);

        // ======================================================================
        //  初期化
        // ======================================================================
        private void Awake()
        {
            
            Application.targetFrameRate = 120;
            BlockArt.Build();
            best = PlayerPrefs.GetInt(BestKey, 0);

            SetupCamera();
            SetupLights();

            world = new GameObject("World").transform;
            world.SetParent(transform, false);

            fx = new GameObject("Fx").AddComponent<FxSystem>();
            fx.transform.SetParent(world, false);
            fx.SetShakeTarget(world);

            sfx = gameObject.AddComponent<SfxPlayer>();

            BuildBackground();
            BuildBoardVisuals();

            //var test = new Block3D("Test,", transform, BlockMesh.RoundedBox(new Vector3(3, 3, 3), 0.5f));
            //test.transform.position = new Vector3(5, 10, -2);
            //test.transform.rotation = Quaternion.Euler(20, 35, 0);
            //test.SetColor(new Color(0.3f, 0.88f, 1f), new Color(0.03f, 0.09f, 0.1f));

            hud = new GameObject("HUD").AddComponent<GameHud>();
            hud.transform.SetParent(world, false);
            hud.Build(cam);
            hud.OnStartPressed = StartCountdown;
            hud.OnRetryPressed = StartCountdown;
            hud.OnResumePressed = () => SetPaused(false);
            hud.OnTitlePressed = GoToTitle;

            GoToTitle();
        }

        private void SetupCamera()
        {
            // TODO(第1回): カメラの設定
            cam = Camera.main; // 仮：シーンのカメラをそのまま使う
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            //遠近感のある透視投影カメラ
            cam.orthographic = false;
            cam.fieldOfView = CameraFov;
            cam.backgroundColor = new Color(0.025f, 0.03f, 0.075f);
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 200f;
            var data = cam.GetUniversalAdditionalCameraData();
            if (data != null) data.renderPostProcessing = true;
            UpdateCamera(0f);
        }
        private void SetupLights()
        {
            //環境光　（上は青紫、下は暗め）
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientEquatorColor = new Color(0.30f, 0.32f, 0.52f);
            RenderSettings.ambientEquatorColor = new Color(0.05f, 0.05f, 0.10f);
            RenderSettings.ambientEquatorColor = new Color(0.05f, 0.05f, 0.10f);

            if (FindAnyObjectByType<Light>() != null) return ;

            //メインライト：左上手前から当てて、奥の壁に影を落とす
            var key = new GameObject("Key Light").AddComponent<Light>();
            key.type = LightType.Directional;
            key.transform.rotation = Quaternion.Euler(38f, 28f, 0f);
            key.color = new Color(1f, 0.96f, 0.92f);
            key.intensity = 1.25f;
            key.shadows = LightShadows.Soft;
            key.shadowStrength = 0.75f;

            //補助ライト；右下から青っぽい光
            var fill = new GameObject("Fill Light").AddComponent<Light>(); fill.type = LightType.Directional;
            fill.transform.rotation = Quaternion.Euler(-25f, -140, 0f);
            fill.color = new Color(0.45f, 0.55f, 1f);
            fill.intensity = 0.45f;
            fill.shadows = LightShadows.None;
            // TODO(第1回): 環境光とライト
        }

        /// <summary>画面サイズに合わせて距離を決め、操作中のミノに合わせて少し首を振る</summary>
        private void UpdateCamera(float dt)
        {
            float aspect = (float)Screen.width / Mathf.Max(1,Screen.height);
            float tan = Mathf.Tan(CameraFov * 0.5f * Mathf.Deg2Rad);
            float dist = Mathf.Max(ContentSize.y * 0.5f / tan,ContentSize.x * 0.5f / (tan * aspect))* 1.02f;
            float targetYaw = Mathf.Sin(Time.time * 0.35f) * 1.2f;
            if (hasPiece && state == State.Playing)
            {
                float px = pos.x + PieceData.BoxSize(current) * 0.5f;
                    targetYaw += (px - 5f) * -0.45f;
            }
            cameraYaw = dt > 0 ? Mathf.Lerp(cameraYaw, targetYaw, dt * 2.5f) : targetYaw;
            float pitch = CameraPitch + Mathf.Sin(Time.time * 0.27f) * 0.6f;
            var target = new Vector3(ContentCenter.x, ContentCenter.y, 0);
            var rot = Quaternion.Euler(pitch, cameraYaw, 0);
            cam.transform.position = target + rot * (Vector3.back * dist);
            cam.transform.rotation = rot;
            // TODO(第1回): カメラの位置と首振り
        }

        private SpriteRenderer MakeSR(string name, Sprite sprite, int order, Transform parent = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent != null ? parent : world, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            return sr;
        }

        private void BuildBackground()
        {
            // TODO(第3回): 背景を作る
        }

        private void BuildBoardVisuals()
        {
            // TODO(第3回): 盤面の見た目を作る
        }

        private static Block3D[] MakePreviewBlocks(Transform parent, Mesh mesh)
        {
            // TODO(第3回): プレビュー用ブロック
            return new Block3D[4];
        }

        private static Vector3 CellPos(int x, int y) => new Vector3(x + 0.5f, y + 0.5f, 0);

        // ======================================================================
        //  ゲーム進行
        // ======================================================================
        private void GoToTitle()
        {
            // TODO(第4回): タイトルへ
            hud.ShowTitle(best); // 仮：タイトル画面だけ出す
        }

        private void ClearBoardState()
        {
            // TODO(第4回): 状態の初期化
        }

        private void StartCountdown()
        {
            // TODO(第4回): カウントダウン開始
        }

        private void BeginPlay()
        {
            // TODO(第4回): プレイ開始
        }

        private void SetPaused(bool pause)
        {
            // TODO(第10回): ポーズ
        }

        private void RefillQueue()
        {
            // TODO(第4回): 7種1セットで補充
        }

        private void SpawnNext()
        {
            // TODO(第4回): 次のミノを出す
        }

        private void SpawnPiece(PieceType t)
        {
            // TODO(第4回): ミノを出現させる
        }

        private static Vector2Int SpawnPos(PieceType t)
        {
            // TODO(第4回): 出現位置
            return Vector2Int.zero;
        }

        private void GameOver()
        {
            // TODO(第5回): ゲームオーバー
        }

        // ======================================================================
        //  毎フレーム
        // ======================================================================
        private void Update()
        {
            float dt = Time.deltaTime;
            UpdateCamera(dt);
            HandleGlobalInput();

            switch (state)
            {
                case State.Countdown: UpdateCountdown(dt); break;
                case State.Playing: UpdatePlaying(dt); break;
                case State.Clearing: UpdateClearing(dt); break;
            }

            if (state == State.Playing || state == State.Clearing) playTime += dt;

            UpdateVisuals(dt);
            UpdateHudStats();
        }

        private void HandleGlobalInput()
        {
            // TODO(第4回): 画面ごとのキー入力
        }

        private void UpdateCountdown(float dt)
        {
            // TODO(第4回): カウントダウンを進める
        }

        private float GravityInterval()
        {
            // TODO(第5回): 落下間隔
            return 1f;
        }

        private void UpdatePlaying(float dt)
        {
            // TODO(第5回): プレイ中の操作
        }

        private void StartMove(int dir)
        {
            // TODO(第5回): 横移動の開始
        }

        // ======================================================================
        //  ミノの操作
        // ======================================================================
        private bool Fits(PieceType t, int r, Vector2Int p)
        {
            // TODO(第5回): 当たり判定
            return true; // 仮：どこにでも置ける
        }

        private bool TryMove(int dx, int dy)
        {
            // TODO(第5回): 移動を試す
            return false;
        }

        private void TryRotate(int dir)
        {
            // TODO(第6回): 回転（壁蹴りつき）
        }

        // 移動・回転が成功したときのロックディレイ処理
        private void OnPieceMoved()
        {
            // TODO(第5回): ロックディレイの延長
        }

        private void DoHold()
        {
            // TODO(第6回): ホールド
        }

        private int DropDistance()
        {
            // TODO(第5回): 落下できる段数
            return 0;
        }

        private void HardDrop()
        {
            // TODO(第5回): ハードドロップ
        }

        private void SpawnTrail(int x, int fromY, int toY, Color color)
        {
            // TODO(第9回): 落下の軌跡を出す
        }

        // ======================================================================
        //  固定・ライン消去・得点
        // ======================================================================
        private void LockPiece()
        {
            // TODO(第5回): ミノの固定
        }

        /// <summary>操作中のミノを盤面に書き込む。全セルが表示領域より上なら true を返す</summary>
        private bool WritePieceToBoard()
        {
            // TODO(第5回): 盤面に書き込む
            return false;
        }

        /// <summary>横一列が全部埋まった行を探して clearingRows に入れる</summary>
        private void FindFullRows()
        {
            // TODO(第7回): 揃った行を探す
            clearingRows.Clear();
        }

        /// <summary>ライン消去の演出を始める（実際に消すのは UpdateClearing）</summary>
        private void BeginClearing()
        {
            // TODO(第7回): 消去演出の開始
        }

        private int DetectTSpin()
        {
            // TODO(第8回): Tスピン判定
            return 0;
        }

        /// <summary>消したライン数 n と Tスピンの種類から得点を計算し、ポップアップと効果音を出す</summary>
        private void ScoreClear(int n, int tspin)
        {
            // TODO(第7回): 得点計算
        }

        /// <summary>Tスピンの基本点と表示名（tspin: 1=ミニ, 2=通常）</summary>
        private void TSpinScore(int n, int tspin, out int baseScore, out string label, out bool difficult)
        {
            // TODO(第8回): Tスピンの得点
            baseScore = 0;
            label = null;
            difficult = false;
        }

        /// <summary>REN（combo）と Back-to-Back（b2b）を更新し、得点倍率を返す</summary>
        private float UpdateChain(int n, bool difficult)
        {
            // TODO(第8回): REN と Back-to-Back
            return 1f;
        }

        /// <summary>全消し（消える行を除いて盤面が空）ならボーナス点を返す</summary>
        private int PerfectClearBonus(int n)
        {
            // TODO(第8回): 全消しボーナス
            return 0;
        }

        private void UpdateClearing(float dt)
        {
            // TODO(第7回): 行を消して詰める
        }

        // ======================================================================
        //  描画更新
        // ======================================================================
        private static readonly Color GreyBlock = new Color(0.32f, 0.35f, 0.45f);

        private Color BlockColor(int v)
        {
            // TODO(第3回): 盤面の値→色
            return Color.white;
        }

        /// <summary>毎フレームの見た目の更新。役割ごとのメソッドを順に呼ぶ</summary>
        private void UpdateVisuals(float dt)
        {
            UpdateAmbient(dt);
            int highest = UpdateBoardCells(dt);
            UpdateRowFlash();
            UpdateActivePiece(dt);
            UpdatePreviews();
            UpdateTrails(dt);
            UpdateFrameGlow(dt, highest);
        }

        /// <summary>ライン消去演出の進み具合（0→1）</summary>
        private float ClearProgress()
        {
            return state == State.Clearing ? Mathf.Clamp01(clearTimer / lineClearTime) : 0f;
        }

        /// <summary>背景の漂うブロックを動かす</summary>
        private void UpdateAmbient(float dt)
        {
            // TODO(第9回): 背景ブロックを漂わせる
        }

        /// <summary>盤面の配列 board の内容をブロックの表示に反映する。積まれている高さを返す</summary>
        private int UpdateBoardCells(float dt)
        {
            // TODO(第3回): 盤面の表示を更新
            return 0;
        }

        /// <summary>消える行のブロック：強く光りながら回転して縮み、手前に飛び出す。発光色を返す</summary>
        private Color AnimateClearingCell(Transform tr, int x, int y, Color c, float clearK)
        {
            // TODO(第7回): 消えるブロックの動き
            return Color.white;
        }

        /// <summary>消える行に重ねる白い帯</summary>
        private void UpdateRowFlash()
        {
            // TODO(第7回): 消える行の帯
        }

        /// <summary>操作中のミノとゴースト（落下予測位置）を表示する</summary>
        private void UpdateActivePiece(float dt)
        {
            // TODO(第4回): 操作中のミノを表示
        }

        /// <summary>ホールドとネクスト（ゆっくり揺れて立体感を見せる）</summary>
        private void UpdatePreviews()
        {
            // TODO(第4回): HOLD/NEXTの表示
        }

        /// <summary>ハードドロップの軌跡を薄くしていく</summary>
        private void UpdateTrails(float dt)
        {
            // TODO(第9回): 軌跡を消していく
        }

        /// <summary>フレームの発光（危険時は赤く点滅、消去時は白く光る）</summary>
        private void UpdateFrameGlow(float dt, int highest)
        {
            // TODO(第9回): フレームの発光
        }

        private void DrawPreview(Block3D[] blocks, PieceType? t, float scale, float alpha)
        {
            // TODO(第4回): プレビュー1個を描く
        }

        private void UpdateHudStats()
        {
            if (hud == null) return;
            hud.SetStats(score, best, level, lines, playTime);
        }
    }
}
