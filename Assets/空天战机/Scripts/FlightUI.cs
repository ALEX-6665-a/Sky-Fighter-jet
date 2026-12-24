using UnityEngine;

namespace KongTian
{
    /// <summary>星图和战斗技能栏。星区使用原图坐标，和底图一起等比缩放。</summary>
    internal sealed class FlightUI
    {
        private readonly Texture2D _galaxy = Resources.Load<Texture2D>("GalaxyMap");
        private readonly GUIStyle _text = new GUIStyle(GUI.skin.label)
        {
            padding = new RectOffset(), wordWrap = false, clipping = TextClipping.Clip
        };
        private static readonly Color Ice = new Color32(99, 230, 255, 255);
        private static readonly Color Gold = new Color32(255, 184, 88, 255);
        private static readonly Color Dim = new Color32(167, 185, 212, 255);
        private static readonly Color Navy = new Color32(5, 17, 39, 238);
        private float _s;
        private float _reveal;
        private int _briefing = -1;

        // 每帧只推进一次，避免 IMGUI 的多次布局、鼠标和绘制事件重复推进动画。
        public void UpdateMap(GameFlow flow, int selected, float dt)
        {
            if (flow != GameFlow.LevelSelect)
            {
                _reveal = 0;
                _briefing = -1;
                return;
            }
            if (selected >= 0) _briefing = selected;
            _reveal = Mathf.MoveTowards(_reveal, selected >= 0 ? 1f : 0f, dt / .4f);
            if (_reveal == 0) _briefing = -1;
        }

        private void Panel(Rect r, Color color, float round = 0, float border = 0)
        {
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0,
                color, border * _s, round * _s);
        }

        private void Text(Rect r, string value, float size, Color color, bool bold = false,
                          TextAnchor align = TextAnchor.MiddleLeft)
        {
            _text.fontSize = Mathf.Max(1, Mathf.RoundToInt(size * _s));
            _text.normal.textColor = color;
            _text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            _text.alignment = align;
            GUI.Label(r, value, _text);
        }

        public void DrawMap(GameManager game, LevelConfig[] levels, PlayerController player)
        {
            float w = Screen.width, h = Screen.height;
            if (w <= 0 || h <= 0) return;
            var evt = Event.current;
            if (evt.isMouse && evt.button != 0) return;
            _s = Mathf.Min(w / 1280f, h / 720f);
            int selected = game.SelectedSector;
            float pan = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, .72f, _reveal));
            float slide = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.55f, 1, _reveal));
            float panelLeft = w - 464 * _s;
            Rect details = new Rect(Mathf.Lerp(w, panelLeft, slide), h * .5f - 234 * _s, 424 * _s, 468 * _s);

            // 原图以宽 1280 为基准，银心约在 (400, 354)。以银心为锚点缩放，始终覆盖视口。
            const float coreX = 400, coreY = 354;
            float artHeight = _galaxy != null ? 1280f * _galaxy.height / _galaxy.width : 720f;
            float coverY = h / (2 * Mathf.Min(coreY, artHeight - coreY));
            float fullScale = Mathf.Max(w / (2 * coreX), coverY);
            float compactScale = Mathf.Max(panelLeft / (2 * coreX), coverY);
            float orbit = Mathf.Min(312, (panelLeft * .7f - 78 * _s) / compactScale);
            float compactX = Mathf.Min(panelLeft * .5f, panelLeft - 78 * _s - orbit * compactScale);
            float centerX = Mathf.Lerp(w * .5f, compactX, pan);
            float artScale = Mathf.Lerp(fullScale, compactScale, pan);
            Rect art = new Rect(centerX - coreX * artScale, h * .5f - coreY * artScale,
                                1280 * artScale, artHeight * artScale);
            Rect screen = new Rect(0, 0, w, h);
            Panel(screen, Navy);
            if (_galaxy != null) GUI.DrawTexture(art, _galaxy);
            Panel(screen, new Color(.01f, .03f, .09f, .17f));

            Color accent = game.HardMode ? Gold : Ice;
            float spacing = Mathf.Min(145, h * .315f / fullScale);
            int latest = Mathf.Min(ProgressManager.UnlockedIndex, levels.Length - 1);
            for (int i = 0; i < levels.Length; i++)
            {
                float t = levels.Length == 1 ? 0 : 2f * i / (levels.Length - 1) - 1;
                // 星区使用和背景同一套坐标，只有点击区域的大小保持不变。
                float y = h * .5f + t * spacing * artScale;
                float x = centerX + orbit * (1 - .16f * t * t) * artScale;
                Rect sector = new Rect(x - 55 * _s, y - 55 * _s, 110 * _s, 110 * _s);
                bool hover = Vector2.Distance(evt.mousePosition, sector.center) <= sector.width * .5f;
                bool open = i <= latest;
                bool highlight = hover || selected == i || (selected < 0 && i == latest);
                Color tint = open ? accent : Dim;
                if (slide > 0 && _briefing == i)
                    Panel(new Rect(sector.xMax, y, details.x - sector.xMax, 2 * _s), tint);
                Panel(sector, new Color(tint.r, tint.g, tint.b, hover ? .34f : .13f), 55);
                Panel(sector, tint, 55, highlight ? 3 : 1.5f);
                var number = new Rect(x - 24 * _s, y - 24 * _s, 48 * _s, 48 * _s);
                Panel(number, highlight ? tint : Navy, 24);
                Text(number, (i + 1).ToString("00"), 19, highlight ? Navy : tint, true, TextAnchor.MiddleCenter);
                if (!open)
                {
                    // 锁形标记仍可点开任务预览。
                    Panel(new Rect(x + 15 * _s, y + 10 * _s, 12 * _s, 14 * _s), Dim, 6, 2);
                    Panel(new Rect(x + 12 * _s, y + 17 * _s, 18 * _s, 13 * _s), Dim, 3);
                    Panel(new Rect(x + 19 * _s, y + 20 * _s, 4 * _s, 7 * _s), Navy, 2);
                }
                if (GUI.Button(sector, GUIContent.none, GUIStyle.none) && hover)
                {
                    game.SelectSector(i);
                    return;
                }
            }

            if (selected >= 0 && evt.type == EventType.MouseDown && evt.button == 0 && !details.Contains(evt.mousePosition))
            {
                game.BackFromMap();
                evt.Use();
                return;
            }
            if (slide > 0 && _briefing >= 0)
                DrawBriefing(details, game, levels[_briefing], player, accent);
        }

        private void DrawBriefing(Rect panel, GameManager game, LevelConfig level,
                                  PlayerController player, Color accent)
        {
            Rect Box(float x, float y, float width, float height) =>
                new Rect(panel.x + x * _s, panel.y + y * _s, width * _s, height * _s);
            bool open = ProgressManager.IsUnlocked(_briefing);
            bool interactive = _reveal >= 1f && game.SelectedSector == _briefing;
            Vector2 mouse = Event.current.mousePosition;
            Panel(panel, Navy, 16);
            Panel(panel, new Color32(59, 92, 125, 255), 16, 1);
            Panel(Box(26, 34, 26, 3), accent);
            Text(Box(62, 18, 242, 34), game.HardMode ? "困难模式" : "普通模式", 16, accent, true);
            Rect close = Box(310, 14, 92, 42);
            Text(close, "收起  Esc", 15, close.Contains(mouse) ? Color.white : Dim, false, TextAnchor.MiddleRight);
            if (interactive && GUI.Button(close, GUIContent.none, GUIStyle.none)) { game.BackFromMap(); return; }

            Text(Box(25, 59, 374, 51), level.levelName, 32, Color.white, true);
            string goal = level.mode == LevelMode.Survival
                ? $"生存 {level.duration:0} 秒" : $"消灭全部 {level.waves?.Length ?? 0} 波敌机";
            Text(Box(26, 114, 372, 32), $"任务目标    {goal}", 18, Dim);
            Panel(Box(26, 165, 372, 1), new Color32(54, 85, 116, 255));

            var weapon = player.Weapon;
            Text(Box(26, 186, 210, 25), "当前武器", 15, Dim);
            Text(Box(26, 213, 130, 39), weapon.Name, 23, Color.white, true);
            Text(Box(140, 215, 115, 36), weapon.Description, 15, Dim);
            Rect swap = Box(277, 199, 121, 44);
            Panel(swap, swap.Contains(mouse) ? Color.white : accent, 7);
            Text(swap, "切换武器", 16, Navy, true, TextAnchor.MiddleCenter);
            if (interactive && GUI.Button(swap, GUIContent.none, GUIStyle.none)) player.NextWeapon();

            void Describe(float y, string key, SkillBase skill)
            {
                Panel(Box(26, y, 30, 30), new Color32(27, 51, 77, 255), 6);
                Text(Box(26, y, 30, 30), key, 16, accent, true, TextAnchor.MiddleCenter);
                Text(Box(67, y, 243, 30), skill.Description, 15, Color.white);
                Text(Box(310, y, 88, 30), $"冷却 {skill.Cooldown:0.#}s", 14, Dim, false, TextAnchor.MiddleRight);
            }
            Describe(270, "Q", weapon.Q);
            Describe(316, "E", weapon.E);

            Rect launch = Box(26, 383, 372, 59);
            Color face = open ? (launch.Contains(mouse) ? Color.white : accent) : new Color32(30, 49, 71, 255);
            Panel(launch, face, 9);
            Text(launch, open ? "出  击   >" : "通关上一关后解锁", open ? 22 : 17,
                open ? Navy : Dim, true, TextAnchor.MiddleCenter);
            if (interactive && open && GUI.Button(launch, GUIContent.none, GUIStyle.none))
                game.StartLevel(game.SelectedSector);
        }

        public void DrawSkills(WeaponBase weapon)
        {
            _s = Mathf.Min(Screen.width / 1080f, Screen.height / 720f);
            float center = Screen.width * .5f;
            void Skill(float x, string key, SkillBase skill)
            {
                float y = Screen.height - 65 * _s;
                Rect Slot(float dx, float dy, float width, float height) =>
                    new Rect(center + (x + dx) * _s, y + dy * _s, width * _s, height * _s);
                Color tint = skill.Active ? Gold : skill.Ready ? Ice : Dim;
                Panel(Slot(0, 0, 226, 51), Navy, 8);
                Panel(Slot(8, 8, 32, 32), tint, 5);
                Text(Slot(8, 8, 32, 32), key, 19, Navy, true, TextAnchor.MiddleCenter);
                Text(Slot(49, 0, 87, 46), skill.Name, 17, Color.white, true);
                string status = skill.Active ? $"剩 {skill.ActiveLeft:0.0}s" :
                    skill.Ready ? "就绪" : $"{skill.CooldownLeft:0.0}s";
                Text(Slot(133, 0, 81, 46), status, 16, tint, true, TextAnchor.MiddleRight);
                float fill = skill.Active ? skill.ActiveLeft / skill.Duration :
                    skill.Ready ? 1 : 1 - skill.CooldownLeft / skill.Cooldown;
                Panel(Slot(8, 45, 210 * Mathf.Clamp01(fill), 3), tint);
            }
            Skill(-232, "Q", weapon.Q);
            Skill(6, "E", weapon.E);
        }
    }
}
