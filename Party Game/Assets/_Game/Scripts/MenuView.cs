using System.Collections.Generic;
using UnityEngine;

namespace PartyGame
{
    public enum MenuScreen { Main, Teams, Settings }

    /// <summary>Start menu: Start (team count), Settings (scoring and board tiles), Exit.</summary>
    public class MenuView : MonoBehaviour
    {
        [SerializeField] TurnManager turns;

        public MenuScreen Screen { get; private set; }

        List<SettingEntry> scoring, tiles;
        int tab; // 0 scoring, 1 board
        Vector2 scroll;
        string message;
        float messageUntil;

        GUIStyle label, small, title, huge, center;
        float scale;

        void Awake()
        {
            if (turns == null) turns = FindAnyObjectByType<TurnManager>();
        }

        public void Back()
        {
            if (Screen != MenuScreen.Main) Screen = MenuScreen.Main;
        }

        void EnsureStyles()
        {
            float s = UnityEngine.Screen.height / 1080f;
            if (label != null && Mathf.Approximately(s, scale)) return;
            scale = s;
            label = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(26 * s), richText = true, alignment = TextAnchor.MiddleLeft };
            small = new GUIStyle(label) { fontSize = Mathf.RoundToInt(20 * s) };
            center = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter };
            title = new GUIStyle(center) { fontSize = Mathf.RoundToInt(40 * s), fontStyle = FontStyle.Bold };
            huge = new GUIStyle(center) { fontSize = Mathf.RoundToInt(110 * s), fontStyle = FontStyle.Bold };
        }

        void OnGUI()
        {
            if (turns == null || turns.Phase != TurnPhase.Setup || turns.Board == null || turns.Board.Data == null) return;
            GUI.depth = -5;
            EnsureStyles();
            Swatch(new Rect(0, 0, UnityEngine.Screen.width, UnityEngine.Screen.height), new Color(0, 0, 0, 0.45f));

            switch (Screen)
            {
                case MenuScreen.Main: DrawMain(); break;
                case MenuScreen.Teams: DrawTeams(); break;
                case MenuScreen.Settings: DrawSettings(); break;
            }

            if (message != null && Time.unscaledTime < messageUntil)
                GUI.Label(new Rect(0, UnityEngine.Screen.height - 80 * scale, UnityEngine.Screen.width, 50 * scale), message, center);
        }

        // Main

        void DrawMain()
        {
            float s = scale;
            float w = 520 * s, h = 110 * s, gap = 28 * s;
            float x = (UnityEngine.Screen.width - w) / 2f;
            float y = UnityEngine.Screen.height / 2f - 230 * s;
            GUI.Label(new Rect(0, y - 190 * s, UnityEngine.Screen.width, 160 * s), "<color=#FFD24A>PARTY GAME</color>", huge);

            if (BigButton(new Rect(x, y, w, h), "START", new Color(0.2f, 0.62f, 0.3f), 48)) Screen = MenuScreen.Teams;
            y += h + gap;
            if (BigButton(new Rect(x, y, w, h), "USTAWIENIA", new Color(0.25f, 0.33f, 0.6f), 48)) OpenSettings();
            y += h + gap;
            if (BigButton(new Rect(x, y, w, h), "WYJŚCIE", new Color(0.55f, 0.18f, 0.2f), 48)) Quit();
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // Team count

        void DrawTeams()
        {
            float s = scale;
            var cfg = turns.Config;
            int max = turns.MaxTeams;
            float bw = 220 * s, gap = 30 * s;
            float w = (max - 1) * bw + max * gap;
            var r = new Rect((UnityEngine.Screen.width - w) / 2f, (UnityEngine.Screen.height - 440 * s) / 2f, w, 440 * s);
            Swatch(r, new Color(0, 0, 0, 0.75f));
            GUI.Label(new Rect(r.x, r.y + 24 * s, r.width, 50 * s), "Ile drużyn gra?", title);
            for (int n = 2; n <= max; n++)
            {
                var b = new Rect(r.x + gap + (n - 2) * (bw + gap), r.y + 100 * s, bw, 180 * s);
                if (BigButton(b, n.ToString(), new Color(0.25f, 0.25f, 0.32f), 90)) turns.StartGame(n);
                string names = "";
                for (int i = 0; i < n; i++) names += $"<color=#{ColorUtility.ToHtmlStringRGB(cfg.teams[i].color)}>■</color>";
                GUI.Label(new Rect(b.x, b.yMax + 6 * s, b.width, 34 * s), names, center);
            }
            GUI.Label(new Rect(r.x, r.y + 330 * s, r.width, 30 * s), "Kliknij albo wciśnij 2, 3 lub 4", new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });
            if (BigButton(new Rect(r.center.x - 110 * s, r.yMax - 64 * s, 220 * s, 50 * s), "← Wstecz", new Color(0.3f, 0.3f, 0.36f), 24)) Screen = MenuScreen.Main;
        }

        // Settings

        void OpenSettings()
        {
            var data = turns.Board.Data;
            var saved = GameSettings.Load();
            scoring = GameSettings.DescribeScoring(turns.Config, data);
            tiles = GameSettings.DescribeTiles(BoardData.LoadFromStreamingAssets());
            GameSettings.Fill(tiles, saved);
            scroll = Vector2.zero;
            Screen = MenuScreen.Settings;
        }

        void LoadDefaults()
        {
            scoring = GameSettings.DescribeScoring(turns.DefaultConfig, turns.Board.Data);
            tiles = GameSettings.DescribeTiles(BoardData.LoadFromStreamingAssets());
            ShowMessage("Przywrócono wartości domyślne — kliknij ZAPISZ, żeby je zachować");
        }

        int TileSum()
        {
            int sum = 0;
            foreach (var e in tiles) sum += e.value;
            return sum;
        }

        void DrawSettings()
        {
            float s = scale;
            float w = Mathf.Min(1200 * s, UnityEngine.Screen.width - 40 * s);
            float h = UnityEngine.Screen.height - 80 * s;
            var r = new Rect((UnityEngine.Screen.width - w) / 2f, 40 * s, w, h);
            Swatch(r, new Color(0.08f, 0.08f, 0.11f, 0.96f));
            GUI.Label(new Rect(r.x, r.y + 14 * s, r.width, 50 * s), "Ustawienia", title);

            // Tabs
            float tw = 300 * s;
            var t0 = new Rect(r.center.x - tw - 8 * s, r.y + 76 * s, tw, 56 * s);
            var t1 = new Rect(r.center.x + 8 * s, r.y + 76 * s, tw, 56 * s);
            if (BigButton(t0, "Punktacja", tab == 0 ? new Color(0.25f, 0.33f, 0.6f) : new Color(0.22f, 0.22f, 0.27f), 26)) { tab = 0; scroll = Vector2.zero; }
            if (BigButton(t1, "Plansza", tab == 1 ? new Color(0.25f, 0.33f, 0.6f) : new Color(0.22f, 0.22f, 0.27f), 26)) { tab = 1; scroll = Vector2.zero; }

            var area = new Rect(r.x + 30 * s, r.y + 150 * s, r.width - 60 * s, r.height - 260 * s);
            if (tab == 0) DrawScoring(area);
            else DrawTiles(area);

            // Bottom buttons
            float by = r.yMax - 90 * s, bw = 300 * s, bh = 64 * s;
            bool sumOk = TileSum() == 100;
            if (BigButton(new Rect(r.center.x - bw * 1.5f - 20 * s, by, bw, bh), "ZAPISZ", sumOk ? new Color(0.2f, 0.62f, 0.3f) : new Color(0.3f, 0.3f, 0.3f), 28))
            {
                if (!sumOk) { tab = 1; ShowMessage("<color=#FF7070>Suma procentów na planszy musi wynosić 100%</color>"); }
                else
                {
                    var all = new List<SettingEntry>(scoring);
                    all.AddRange(tiles);
                    GameSettings.Save(all);
                    turns.ReloadSettings();
                    ShowMessage("Zapisano ustawienia");
                    Screen = MenuScreen.Main;
                }
            }
            if (BigButton(new Rect(r.center.x - bw * 0.5f, by, bw, bh), "Domyślne", new Color(0.45f, 0.35f, 0.15f), 26)) LoadDefaults();
            if (BigButton(new Rect(r.center.x + bw * 0.5f + 20 * s, by, bw, bh), "Anuluj", new Color(0.3f, 0.3f, 0.36f), 26)) Screen = MenuScreen.Main;
        }

        void DrawScoring(Rect area)
        {
            float s = scale;
            float rowH = 54 * s, headH = 60 * s;
            string lastGroup = null;
            float contentH = 0;
            foreach (var e in scoring) { if (e.group != lastGroup) { contentH += headH; lastGroup = e.group; } contentH += rowH; }

            scroll = GUI.BeginScrollView(area, scroll, new Rect(0, 0, area.width - 30 * s, contentH));
            float y = 0, w = area.width - 30 * s;
            lastGroup = null;
            for (int i = 0; i < scoring.Count; i++)
            {
                var e = scoring[i];
                if (e.group != lastGroup)
                {
                    lastGroup = e.group;
                    var cat = FindCategory(e.group);
                    Swatch(new Rect(0, y + 18 * s, 10 * s, 34 * s), cat != null ? cat.UnityColor : Color.gray);
                    string max = GroupMax(e.group);
                    GUI.Label(new Rect(22 * s, y + 14 * s, w, 42 * s), $"<b>{e.group}</b>{max}", new GUIStyle(label) { fontSize = Mathf.RoundToInt(30 * s) });
                    y += headH;
                }
                GUI.Label(new Rect(40 * s, y, w * 0.6f, rowH), e.label, label);
                Stepper(new Rect(w - 300 * s, y + 4 * s, 290 * s, rowH - 8 * s), e, "");
                y += rowH;
            }
            GUI.EndScrollView();
        }

        string GroupMax(string group)
        {
            SettingEntry pts = null, cnt = null;
            foreach (var e in scoring)
            {
                if (e.group != group) continue;
                if (e.key.EndsWith(".points")) pts = e;
                else if (e.key.EndsWith(".count") || e.key.EndsWith(".songs")) cnt = e;
            }
            if (pts == null) return "";
            if (cnt == null) return $"   <color=#AAAAAA>{pts.value} pkt</color>";
            return $"   <color=#AAAAAA>max {pts.value * cnt.value} pkt</color>";
        }

        void DrawTiles(Rect area)
        {
            float s = scale;
            int total = GameSettings.PlacedTileCount(turns.Board.Data);
            int sum = TileSum();
            var counts = GameSettings.TileCounts(tiles, total);

            GUI.Label(new Rect(area.x, area.y, area.width, 34 * s),
                $"Jaki procent pól ma mieć każda kategoria. Pól z kategoriami: {total} (start się nie liczy, kasyna stoją obok pól).", small);

            float rowH = 62 * s, y = area.y + 50 * s;
            foreach (var e in tiles)
            {
                var cat = turns.Board.Data.GetCategory(e.key.Substring(GameSettings.TilePrefix.Length));
                Swatch(new Rect(area.x, y + 12 * s, 38 * s, 38 * s), cat != null ? cat.UnityColor : Color.gray);
                GUI.Label(new Rect(area.x + 56 * s, y, 360 * s, rowH), e.label, label);
                Stepper(new Rect(area.x + 420 * s, y + 6 * s, 290 * s, rowH - 12 * s), e, "%");
                counts.TryGetValue(e.key.Substring(GameSettings.TilePrefix.Length), out int n);
                GUI.Label(new Rect(area.x + 740 * s, y, 260 * s, rowH), sum == 100 ? $"= {n} pól" : "", label);
                y += rowH;
            }

            y += 16 * s;
            string sumText = sum == 100 ? $"Suma: <color=#60FF80>{sum}%</color>" : $"Suma: <color=#FF7070>{sum}%</color> — musi wynosić 100%";
            GUI.Label(new Rect(area.x, y, 640 * s, 44 * s), sumText, label);
            if (sum != 100 && sum > 0 && BigButton(new Rect(area.x + 660 * s, y, 320 * s, 50 * s), "Wyrównaj do 100%", new Color(0.25f, 0.33f, 0.6f), 22))
            {
                var fixedCounts = GameSettings.TileCounts(tiles, 100);
                foreach (var e in tiles) e.value = fixedCounts[e.key.Substring(GameSettings.TilePrefix.Length)];
            }
            GUI.Label(new Rect(area.x, y + 60 * s, area.width, 34 * s),
                "Po zapisaniu plansza ułoży się od nowa według tych proporcji (sąsiednie pola dostają różne kategorie, gdy to możliwe).", small);
        }

        CategoryDef FindCategory(string name)
        {
            foreach (var c in turns.Board.Data.categories) if (c.name == name) return c;
            return null;
        }

        void Stepper(Rect r, SettingEntry e, string unit)
        {
            float s = scale;
            float b = r.height;
            if (BigButton(new Rect(r.x, r.y, b * 1.3f, b), "−", new Color(0.3f, 0.3f, 0.36f), 30)) e.value = Mathf.Max(e.min, e.value - e.step);
            GUI.Label(new Rect(r.x + b * 1.3f, r.y, r.width - b * 2.6f, b), $"<b>{e.value}{unit}</b>", center);
            if (BigButton(new Rect(r.xMax - b * 1.3f, r.y, b * 1.3f, b), "+", new Color(0.3f, 0.3f, 0.36f), 30)) e.value = Mathf.Min(e.max, e.value + e.step);
        }

        void ShowMessage(string text)
        {
            message = text;
            messageUntil = Time.unscaledTime + 3f;
        }

        bool BigButton(Rect r, string text, Color color, int fontSize)
        {
            bool hover = r.Contains(Event.current.mousePosition);
            Swatch(r, hover ? Color.Lerp(color, Color.white, 0.2f) : color);
            GUI.Label(r, $"<b>{text}</b>", new GUIStyle(center) { fontSize = Mathf.RoundToInt(fontSize * scale) });
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        static void Swatch(Rect r, Color c)
        {
            var prev = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = prev;
        }
    }
}
