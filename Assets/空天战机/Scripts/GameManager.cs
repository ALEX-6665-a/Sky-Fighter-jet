using UnityEngine;

namespace KongTian
{
    public enum GameState { Playing, Won, Lost }
    public enum GameFlow { Menu, Playing, Result, LevelSelect, Paused, Countdown }

    /// <summary>游戏管理：选关流程、关卡配置、胜负、计分、HUD。M3：两种关卡逻辑 + 顺序解锁。</summary>
    public class GameManager : MonoBehaviour
    {
        public GameState State { get; private set; }
        public GameFlow Flow { get; private set; }
        public bool HardMode { get; private set; }
        private bool Frozen => Flow == GameFlow.Paused || Flow == GameFlow.Countdown;
        private double _resumeAt;
        private GUIStyle _pauseText;
        /// <summary>实体是否应活动：仅在实际游玩中。</summary>
        public bool IsActivelyPlaying => Flow == GameFlow.Playing && State == GameState.Playing;
        public int AliveEnemies { get; private set; }
        public int Score { get; private set; }
        public int Kills { get; private set; }
        public float TimeLeft { get; private set; }
        public LevelConfig CurrentLevel => _levels != null ? _levels[_currentIndex] : null;

        private LevelConfig[] _levels;
        private int _currentIndex;
        public GameObject PlayerObject { get; set; }
        private PlayerController _player;
        private EnemySpawner _spawner;
        private ObjectPool<Enemy> _enemyPool;
        private ObjectPool<Bullet> _bulletPool;

        private GUIStyle _hud, _center, _title, _button;
        private float _uiScale = 1f;

        public void Init(PlayerController player, EnemySpawner spawner,
                         ObjectPool<Enemy> enemyPool, ObjectPool<Bullet> bulletPool)
        {
            _player = player;
            _spawner = spawner;
            _enemyPool = enemyPool;
            _bulletPool = bulletPool;
            _levels = LevelLibrary.LoadAll();
            Flow = GameFlow.Menu;
            State = GameState.Playing;
        }

        /// <summary>进入指定关卡。</summary>
        public void StartLevel(int index)
        {
            if (!ProgressManager.IsUnlocked(index)) return;
            ReleasePause();
            _currentIndex = Mathf.Clamp(index, 0, _levels.Length - 1);

            State = GameState.Playing;
            Flow = GameFlow.Playing;
            AliveEnemies = 0;
            Score = 0;
            Kills = 0;
            TimeLeft = CurrentLevel.mode == LevelMode.Survival ? CurrentLevel.duration : 0f;

            if (_bulletPool != null) _bulletPool.Reset();
            if (_enemyPool != null) _enemyPool.Reset();
            FxManager.Clear();
            GameFeel.Clear();
            if (PlayerObject != null) PlayerObject.SetActive(true);
            if (_player != null) _player.ResetForRestart();
            if (_spawner != null)
            {
                _spawner.Init(CurrentLevel, this, _enemyPool, _bulletPool,
                              _player != null ? _player.transform : null,
                              new Vector2(GameConfig.FieldHalfWidth, GameConfig.FieldHalfHeight));
            }
        }

        /// <summary>重开当前关卡。</summary>
        public void Restart() { StartLevel(_currentIndex); }

        /// <summary>回到选关界面。</summary>
        public void BackToMenu()
        {
            ReleasePause();
            Flow = GameFlow.LevelSelect;
            if (PlayerObject != null) PlayerObject.SetActive(false);
            if (_bulletPool != null) _bulletPool.Reset();
            if (_enemyPool != null) _enemyPool.Reset();
            FxManager.Clear();
            GameFeel.Clear();
            AliveEnemies = 0;
        }

        private void ShowHome()
        {
            HardMode = false;
            Flow = GameFlow.Menu;
        }

        private static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void Pause()
        {
            // 先结束命中慢动作，避免 GameFeel.Tick 在暂停期间恢复时间。
            GameFeel.Clear();
            Flow = GameFlow.Paused;
            Time.timeScale = 0f;
            AudioListener.pause = true;
        }

        private void ReleasePause()
        {
            if (!Frozen) return;
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }

        private void OnDestroy() => ReleasePause();

        private void Update()
        {
            if (Flow == GameFlow.Menu) return;
            if (Flow == GameFlow.LevelSelect)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) ShowHome();
                return;
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (Flow == GameFlow.Result) BackToMenu();
                else if (IsActivelyPlaying) Pause();
                else if (Flow == GameFlow.Countdown) Flow = GameFlow.Paused;
                return;
            }

            if (Frozen)
            {
                if (Flow == GameFlow.Countdown && Time.unscaledTimeAsDouble >= _resumeAt)
                {
                    ReleasePause();
                    Flow = GameFlow.Playing;
                }
                return;
            }

            if (Flow == GameFlow.Result)
            {
                if (Input.GetKeyDown(KeyCode.R)) Restart();
                return;
            }

            // 生存型：倒计时到 0 胜利（波次型胜利由 EnemySpawner 触发）
            if (State == GameState.Playing && CurrentLevel != null && CurrentLevel.mode == LevelMode.Survival)
            {
                TimeLeft -= Time.deltaTime;
                if (TimeLeft <= 0f)
                {
                    TimeLeft = 0f;
                    GameOver(true);
                }
            }
        }

        public void AddScore(int s) { Score += s; Kills++; }
        public void NotifyEnemySpawned() { AliveEnemies++; }
        public void NotifyEnemyRemoved() { if (AliveEnemies > 0) AliveEnemies--; }
        public void OnPlayerDamaged() { /* 受击反馈由玩家闪烁承担 */ }

        public void GameOver(bool won)
        {
            if (State != GameState.Playing || Flow != GameFlow.Playing) return;
            State = won ? GameState.Won : GameState.Lost;
            Flow = GameFlow.Result;
            AudioManager.Play(won ? AudioManager.Sfx.Win : AudioManager.Sfx.Lose);
            if (won) ProgressManager.CompleteLevel(_currentIndex);
        }

        private void EnsureStyles()
        {
            if (_hud != null) return;
            _hud = new GUIStyle(GUI.skin.label) { fontSize = 24, normal = { textColor = Color.white } };
            _center = new GUIStyle(GUI.skin.label) { fontSize = 40, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
            _title = new GUIStyle(GUI.skin.label) { fontSize = 64, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(1f, 0.85f, 0.3f) } };
            _button = new GUIStyle(GUI.skin.button) { fontSize = 26 };
        }

        private void ApplyScale()
        {
            _uiScale = Mathf.Max(1f, Screen.height / 720f);
            _hud.fontSize = Mathf.RoundToInt(24 * _uiScale);
            _center.fontSize = Mathf.RoundToInt(40 * _uiScale);
            _title.fontSize = Mathf.RoundToInt(64 * _uiScale);
            _button.fontSize = Mathf.RoundToInt(26 * _uiScale);
        }

        private void OnGUI()
        {
            EnsureStyles();
            ApplyScale();
            if (Flow == GameFlow.Menu || Flow == GameFlow.LevelSelect) DrawMenu();
            else { DrawHud(); if (Flow == GameFlow.Result) DrawResult(); }
            GameFeel.DrawFlash();
            if (Frozen) DrawPause();
        }

        // ---------------- 选关界面 ----------------
        private Texture2D _menuSky;
        private GUIStyle _menuText;
        private static readonly Color Cyan = new Color32(88, 225, 255, 255);
        private static readonly Color Ink = new Color32(5, 26, 48, 255);
        private static readonly Color Muted = new Color32(158, 183, 208, 255);

        private static void Fill(Rect rect, Color color, float radius = 0)
        {
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill,
                true, 0, color, 0, radius);
        }

        private void DrawMenu()
        {
            if (_menuText == null)
            {
                _menuSky = Resources.Load<Texture2D>("MenuSky");
                _menuText = new GUIStyle(GUI.skin.label)
                {
                    padding = new RectOffset(), wordWrap = false, clipping = TextClipping.Clip
                };
            }

            float w = Screen.width, h = Screen.height;
            if (w <= 0 || h <= 0) return;
            Rect screen = new Rect(0, 0, w, h);
            if (_menuSky != null)
                GUI.DrawTexture(screen, _menuSky, ScaleMode.ScaleAndCrop);
            else
                Fill(screen, Ink);

            // 以 360 宽的右侧菜单为基准，窄窗口下增加衬底以保证文字可读。
            float s = Mathf.Min(h / 720f, w / 960f);
            float left = w - 360 * s - w * .065f;
            float top = (h - 530 * s) / 2;
            Rect Box(float x, float y, float width, float height) =>
                new Rect(left + x * s, top + y * s, width * s, height * s);

            void Label(Rect area, string value, int size, Color color, bool bold = false,
                       TextAnchor align = TextAnchor.MiddleLeft)
            {
                _menuText.fontSize = Mathf.Max(1, Mathf.RoundToInt(size * s));
                _menuText.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
                _menuText.alignment = align;
                _menuText.normal.textColor = color;
                GUI.Label(area, value, _menuText);
            }

            if (w / h < 1.6f)
                Fill(Box(-22, -24, 404, 578), new Color(.01f, .04f, .11f, .84f), 16 * s);

            Fill(Box(0, 8, 34, 3), Cyan);
            Label(Box(45, 0, 310, 20), "S K Y   /   S T R I K E", 14, Cyan, true);
            Label(Box(-3, 25, 366, 91), "空 天 战 机", 64, Color.white, true);
            if (Flow == GameFlow.Menu)
            {
                bool ActionButton(int row, string title, string subtitle, Color accent)
                {
                    float y = 160 + row * 105;
                    Rect rect = Box(0, y, 360, 86);
                    bool hover = rect.Contains(Event.current.mousePosition);
                    bool bright = hover || row == 0;
                    Color face = bright ? accent : new Color32(13, 30, 55, 245);
                    if (hover)
                        face = Color.Lerp(face, GUIUtility.hotControl == 0 ? Color.white : Ink, .22f);
                    Fill(rect, accent, 9 * s);
                    Fill(Box(1, y + 1, 358, 84), face, 8 * s);
                    Fill(Box(0, y + 25, 4, 36), bright ? Color.white : accent);
                    Label(Box(23, y + 9, 260, 37), title, 25, bright ? Ink : Color.white, true);
                    Label(Box(24, y + 47, 300, 26), subtitle, 15, bright ? Ink : accent);
                    Label(Box(307, y, 38, 86), ">", 25, bright ? Ink : accent, true, TextAnchor.MiddleCenter);
                    return GUI.Button(rect, GUIContent.none, GUIStyle.none);
                }

                bool normal = ActionButton(0, "开始游戏", "普通模式", Cyan);
                bool hard = ActionButton(1, "困难模式", "敌机生命 +25%   /   移速 +20%", new Color32(255, 177, 86, 255));
                if (ActionButton(2, "退出游戏", "结束本次飞行", Muted)) QuitGame();
                if (normal || hard)
                {
                    HardMode = hard;
                    Flow = GameFlow.LevelSelect;
                }
                Fill(Box(0, 498, 360, 1), new Color32(70, 108, 144, 200));
                Label(Box(0, 505, 360, 28), "WASD 移动   /   鼠标瞄准   /   自动射击", 16, Muted);
                return;
            }

            Label(Box(0, 142, 200, 30), HardMode ? "困难模式 · 选关" : "普通模式 · 选关",
                20, HardMode ? new Color32(255, 177, 86, 255) : Color.white, true);
            int latest = Mathf.Min(ProgressManager.UnlockedIndex, _levels.Length - 1);
            Label(Box(190, 142, 170, 30), $"已解锁  {latest + 1} / {_levels.Length}",
                15, Cyan, false, TextAnchor.MiddleRight);

            for (int i = 0; i < _levels.Length; i++)
            {
                LevelConfig level = _levels[i];
                bool open = ProgressManager.IsUnlocked(i);
                float y = 188 + i * 96;
                Rect card = Box(0, y, 360, 82);
                bool hover = open && card.Contains(Event.current.mousePosition);
                bool pressed = hover && GUIUtility.hotControl != 0;
                bool highlight = open && (hover || i == latest);
                Color face = highlight ? (pressed ? new Color32(49, 179, 214, 255) :
                    hover ? new Color32(157, 243, 255, 255) : Cyan) :
                    open ? new Color32(16, 49, 78, 245) : new Color32(13, 27, 51, 235);
                Color text = highlight ? Ink : open ? Color.white : Muted;
                Color detail = highlight ? Ink : open ? Cyan : Muted;

                Fill(card, open ? Cyan : new Color32(53, 76, 103, 255), 9 * s);
                Fill(Box(1, y + 1, 358, 80), face, 8 * s);
                Fill(Box(0, y + 24, 4, 34), highlight ? Color.white : detail);
                Label(Box(22, y + 8, 235, 37), level.levelName, 23, text, true);
                string goal = level.mode == LevelMode.Survival
                    ? $"生存 {level.duration:0} 秒" : $"消灭全部 {level.waves?.Length ?? 0} 波敌机";
                Label(Box(23, y + 44, 225, 27), goal, 15, detail);
                Label(Box(240, y, 100, 82), open ? "出击  >" : "未解锁", 17, detail,
                    true, TextAnchor.MiddleRight);

                if (open && GUI.Button(card, GUIContent.none, GUIStyle.none))
                {
                    StartLevel(i);
                    return;
                }
                if (!open && card.Contains(Event.current.mousePosition))
                    Label(Box(0, 468, 360, 27), "通关上一关后解锁", 15, Cyan);
            }

            Fill(Box(0, 498, 360, 1), new Color32(70, 108, 144, 200));
            Rect back = Box(0, 503, 175, 36);
            Label(back, "<  返回首页  (Esc)", 17,
                back.Contains(Event.current.mousePosition) ? Color.white : Cyan, true);
            if (GUI.Button(back, GUIContent.none, GUIStyle.none)) ShowHome();
        }
        // ---------------- 游戏 HUD ----------------
        private void DrawHud()
        {
            float w = Screen.width;
            float pad = 24f * _uiScale;

            GUI.Label(new Rect(pad, pad, 480 * _uiScale, 50 * _uiScale),
                $"生命: {Mathf.CeilToInt(_player != null ? _player.Hp : 0)} / {GameConfig.PlayerMaxHp}", _hud);
            GUI.Label(new Rect(pad, pad + 44 * _uiScale, 480 * _uiScale, 50 * _uiScale),
                $"得分: {Score}    击落: {Kills}", _hud);

            // 右上：生存型显示倒计时，波次型显示波次
            if (CurrentLevel != null && CurrentLevel.mode == LevelMode.Survival)
                GUI.Label(new Rect(w - 380 * _uiScale, pad, 360 * _uiScale, 50 * _uiScale),
                    $"剩余时间: {TimeLeft:0.0}s", _hud);
            else
                GUI.Label(new Rect(w - 480 * _uiScale, pad, 460 * _uiScale, 50 * _uiScale),
                    $"波次: {_spawner.CurrentWave}/{_spawner.TotalWaves}  {_spawner.CurrentWaveName}", _hud);

            float barW = 320f * _uiScale, barH = 24f * _uiScale;
            float barY = pad + 98 * _uiScale;
            GUI.color = new Color(0.2f, 0.2f, 0.2f, 0.85f);
            GUI.DrawTexture(new Rect(pad, barY, barW, barH), Texture2D.whiteTexture);
            float ratio = _player != null ? Mathf.Clamp01(_player.Hp / _player.MaxHp) : 0f;
            GUI.color = ratio > 0.5f ? Color.green : (ratio > 0.25f ? Color.yellow : Color.red);
            GUI.DrawTexture(new Rect(pad, barY, barW * ratio, barH), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        private void DrawPause()
        {
            float w = Screen.width, h = Screen.height;
            float s = Mathf.Min(w / 480f, h / 720f);
            Rect Center(float y, float width, float height) =>
                new Rect((w - width * s) / 2, h / 2 + y * s, width * s, height * s);
            _pauseText ??= new GUIStyle(_center) { fontStyle = FontStyle.Bold };
            void Text(Rect rect, string label, float size, Color color)
            {
                _pauseText.fontSize = Mathf.Max(1, Mathf.RoundToInt(size * s));
                _pauseText.normal.textColor = color;
                GUI.Label(rect, label, _pauseText);
            }

            bool counting = Flow == GameFlow.Countdown;
            Fill(new Rect(0, 0, w, h), new Color(.01f, .04f, .10f, counting ? .45f : .72f));
            if (counting)
            {
                float remaining = Mathf.Clamp((float)(_resumeAt - Time.unscaledTimeAsDouble), 0, 3);
                int digit = Mathf.Max(1, Mathf.CeilToInt(remaining));
                float pulse = Mathf.Clamp01(1 - (digit - remaining) * 4);
                Text(Center(-110, 300, 220), digit.ToString(), 124 + 32 * pulse,
                    Color.Lerp(Cyan, Color.white, pulse));
                Fill(Center(102, 180, 4), Ink);
                Fill(Center(102, 60 * remaining, 4), Cyan);
                return;
            }

            Fill(Center(-196, 408, 392), new Color32(62, 117, 151, 255), 16 * s);
            Fill(Center(-195, 406, 390), Ink, 15 * s);
            Text(Center(-177, 360, 60), "游戏暂停", 34, Color.white);

            bool Button(float y, string label, bool primary = false)
            {
                Rect rect = Center(y, 332, 62);
                bool hover = rect.Contains(Event.current.mousePosition);
                Color face = primary ? Cyan : new Color32(20, 53, 83, 255);
                if (hover) face = Color.Lerp(face, Color.white, .22f);
                Fill(rect, hover || primary ? Cyan : Muted, 8 * s);
                Fill(Center(y + 1, 330, 60), face, 7 * s);
                Text(rect, label, 23, primary ? Ink : Color.white);
                return GUI.Button(rect, GUIContent.none, GUIStyle.none);
            }

            Text(Center(137, 360, 40), "退出游戏将返回选关界面", 16, Muted);
            if (Button(-96, "继续游戏", true))
            {
                _resumeAt = Time.unscaledTimeAsDouble + 3.0;
                Flow = GameFlow.Countdown;
            }
            else if (Button(-18, "重新开始")) Restart();
            else if (Button(60, "退出游戏")) BackToMenu();
        }

        // ---------------- 结算界面 ----------------
        private void DrawResult()
        {
            float w = Screen.width, h = Screen.height;
            GUI.color = new Color(0f, 0f, 0f, 0.65f);
            GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture);
            GUI.color = Color.white;

            string result = State == GameState.Won ? "任务成功！" : "战机被击落";
            GUI.Label(new Rect(0, h * 0.22f, w, 100 * _uiScale), result, _title);
            GUI.Label(new Rect(0, h * 0.35f, w, 60 * _uiScale), $"最终得分: {Score}    击落: {Kills}", _center);

            float btnW = 320f * _uiScale, btnH = 60f * _uiScale;
            float y = h * 0.48f;
            if (GUI.Button(new Rect((w - btnW) / 2, y, btnW, btnH), "重玩本关 (R)", _button)) Restart();

            bool hasNext = _currentIndex + 1 < _levels.Length && ProgressManager.IsUnlocked(_currentIndex + 1);
            if (State == GameState.Won && hasNext)
            {
                if (GUI.Button(new Rect((w - btnW) / 2, y + (btnH + 14f * _uiScale), btnW, btnH), "下一关", _button))
                    StartLevel(_currentIndex + 1);
                y += btnH + 14f * _uiScale;
            }
            if (GUI.Button(new Rect((w - btnW) / 2, y + (btnH + 14f * _uiScale), btnW, btnH), "返回选关 (Esc)", _button))
                BackToMenu();
        }
    }
}
