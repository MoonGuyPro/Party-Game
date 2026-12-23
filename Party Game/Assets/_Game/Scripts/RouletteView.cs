using UnityEngine;

namespace PartyGame
{
    /// <summary>Full-screen roulette on the main screen: spinning wheel, table with the teams' chips, bet lists.</summary>
    public class RouletteView : FullScreenView
    {
        const float WheelSpeed = 35f;   // degrees per second, clockwise
        const float BallTurns = 11f;    // laps against the wheel before it stops
        const float DropAt = 0.62f;     // part of the spin when the ball leaves the rim
        const float RimRadius = 0.9f, PocketRadius = 0.585f;
        const float PocketAngle = 360f / RouletteTable.Numbers;

        TurnManager turns;
        Texture2D wheel, disc;

        static readonly Color Gold = new(0.83f, 0.66f, 0.25f);

        void Awake() => turns = FindAnyObjectByType<TurnManager>();

        void OnDestroy()
        {
            if (wheel != null) Destroy(wheel);
            if (disc != null) Destroy(disc);
        }

        void OnGUI()
        {
            var g = turns != null ? turns.Roulette : null;
            if (g == null) return;
            GUI.depth = -5; // over the HUD, under the QR code panel
            Prepare();

            float w = Screen.width / s; // layout in units of 1/1080 of the screen height
            Fill(new Rect(0, 0, w, 1080), new Color(0.02f, 0.13f, 0.08f));
            Fill(new Rect(0, 0, w, 96), new Color(0, 0, 0, 0.45f));
            Label(new Rect(40, 14, 600, 70), "<color=#FFD24A>RULETKA</color>", 52, TextAnchor.MiddleLeft, true);
            Label(new Rect(w * 0.5f - 500, 14, 1000, 70), Status(g), 32, TextAnchor.MiddleCenter, true);
            if (g.Spins > 1) Label(new Rect(w - 440, 14, 400, 70), $"Losowanie {g.Spin}/{g.Spins}", 28, TextAnchor.MiddleRight);

            float r = Mathf.Min(330, w * 0.18f);
            var c = new Vector2(50 + r, 130 + r);
            DrawWheel(g, c, r);
            DrawResult(g, new Rect(50, c.y + r + 20, r * 2, 150));

            float tx = c.x + r + 60;
            DrawTable(g, new Rect(tx, 140, w - tx - 40, 440));
            DrawTeams(g, new Rect(tx, 620, w - tx - 40, 330));

            if (g.Stage != RouletteStage.Spinning)
            {
                string caption = g.Stage == RouletteStage.Betting ? "ZAKRĘĆ (Spacja)" : g.LastSpin ? "DALEJ (Spacja)" : "NASTĘPNE LOSOWANIE (Spacja)";
                var b = new Rect(tx, 975, w - tx - 40, 74);
                if (Button(b, caption, new Color(0.18f, 0.58f, 0.28f), 32)) turns.AdvanceRoulette();
            }
        }

        string Status(RouletteGame g)
        {
            if (g.Stage == RouletteStage.Spinning) return Progress(g) < DropAt ? "Nic więcej nie przyjmujemy!" : "Kulka spada…";
            if (g.Stage == RouletteStage.Result) return $"Wypada {g.Result} — {RouletteTable.ColorName(g.Result)}!";
            return "Obstawiajcie na telefonach";
        }

        float Progress(RouletteGame g) => Mathf.Clamp01((Time.time - g.SpinStart) / Mathf.Max(0.1f, turns.Config.rouletteSpinSeconds));

        // Wheel

        void DrawWheel(RouletteGame g, Vector2 c, float r)
        {
            float angle = Time.time * WheelSpeed % 360f;
            var saved = GUI.matrix;
            GUIUtility.RotateAroundPivot(angle, c * s);
            GUI.DrawTexture(Px(new Rect(c.x - r, c.y - r, r * 2, r * 2)), wheel);
            GUI.matrix = saved;

            for (int i = 0; i < RouletteTable.Wheel.Length; i++)
            {
                GUIUtility.RotateAroundPivot(angle + i * PocketAngle, c * s);
                Label(new Rect(c.x - 30, c.y - r * 0.745f - 16, 60, 32), RouletteTable.Wheel[i].ToString(), r * 0.068f, TextAnchor.MiddleCenter, true);
                GUI.matrix = saved;
            }

            if (g.Stage == RouletteStage.Betting) return;

            // The ball moves relative to the wheel, so it ends up exactly in the winning pocket
            float p = g.Stage == RouletteStage.Result ? 1f : Progress(g);
            float pocket = System.Array.IndexOf(RouletteTable.Wheel, g.Result) * PocketAngle;
            float a = (angle + pocket + 360f * BallTurns * Mathf.Pow(1f - p, 2.2f)) * Mathf.Deg2Rad;
            float dist = p < DropAt ? RimRadius : Mathf.Lerp(RimRadius, PocketRadius, Bounce((p - DropAt) / (1f - DropAt)));
            var ball = c + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * (r * dist);
            Disc(ball + new Vector2(3, 4), r * 0.034f, new Color(0, 0, 0, 0.5f));
            Disc(ball, r * 0.034f, Color.white);
        }

        static float Bounce(float x)
        {
            const float n = 7.5625f, d = 2.75f;
            if (x < 1f / d) return n * x * x;
            if (x < 2f / d) { x -= 1.5f / d; return n * x * x + 0.75f; }
            if (x < 2.5f / d) { x -= 2.25f / d; return n * x * x + 0.9375f; }
            x -= 2.625f / d;
            return n * x * x + 0.984375f;
        }

        void DrawResult(RouletteGame g, Rect r)
        {
            if (g.Stage != RouletteStage.Result) return;
            var box = new Rect(r.center.x - 90, r.y, 180, r.height);
            Fill(new Rect(box.x - 5, box.y - 5, box.width + 10, box.height + 10), Gold);
            Fill(box, RouletteTable.ColorOf(g.Result));
            Label(box, g.Result.ToString(), 100, TextAnchor.MiddleCenter, true);
        }

        // Table: zero on the left, twelve columns of three numbers, 2:1 on the right

        void DrawTable(RouletteGame g, Rect r)
        {
            float cw = r.width / 14f, ch = 88f, oh = 70f;
            int hit = g.Stage == RouletteStage.Result ? g.Result : -1;

            Cell(new Rect(r.x, r.y, cw, ch * 3), "0", RouletteTable.ColorOf(0), hit == 0, 40);
            for (int n = 1; n < RouletteTable.Numbers; n++)
                Cell(new Rect(r.x + cw * (1 + (n - 1) / 3), r.y + ch * (2 - (n - 1) % 3), cw, ch), n.ToString(), RouletteTable.ColorOf(n), hit == n, 34);

            foreach (var (id, caption) in outside)
                Cell(OutsideRect(id, r, cw, ch, oh), caption, id == "red" ? RouletteTable.ColorOf(1) : id == "black" ? RouletteTable.ColorOf(2) : new Color(0.03f, 0.24f, 0.13f),
                    hit > 0 && System.Array.IndexOf(RouletteTable.Covered(id), hit) >= 0, 26);

            // Chips, one colour per team; teams on the same spot are shifted
            for (int k = 0; k < g.Players.Count; k++)
            {
                int team = g.Players[k];
                float shift = (k - (g.Players.Count - 1) * 0.5f) * 22f;
                foreach (var b in g.Bets(team))
                {
                    Vector2 at;
                    if (b.id[0] == 'n')
                    {
                        var p = RouletteTable.Position(RouletteTable.Covered(b.id));
                        at = new Vector2(r.x + p.y * cw, r.y + (3f - p.x) * ch);
                        at += new Vector2(shift, shift * 0.35f);
                    }
                    else
                    {
                        var o = OutsideRect(b.id, r, cw, ch, oh);
                        at = new Vector2(o.center.x + shift, o.yMax - 20);
                    }
                    Chip(at, turns.Config.teams[team].color, b.amount);
                }
            }
        }

        static readonly (string, string)[] outside =
        {
            ("c1", "2:1"), ("c2", "2:1"), ("c3", "2:1"),
            ("d1", "1. TUZIN"), ("d2", "2. TUZIN"), ("d3", "3. TUZIN"),
            ("low", "1–18"), ("even", "PARZYSTE"), ("red", "CZERWONE"), ("black", "CZARNE"), ("odd", "NIEPARZYSTE"), ("high", "19–36"),
        };

        static Rect OutsideRect(string id, Rect r, float cw, float ch, float oh)
        {
            if (id[0] == 'c') return new Rect(r.x + cw * 13, r.y + ch * (3 - (id[1] - '0')), cw, ch);
            if (id[0] == 'd') return new Rect(r.x + cw * (1 + 4 * (id[1] - '1')), r.y + ch * 3, cw * 4, oh);
            int i = System.Array.IndexOf(new[] { "low", "even", "red", "black", "odd", "high" }, id);
            return new Rect(r.x + cw * (1 + 2 * i), r.y + ch * 3 + oh, cw * 2, oh);
        }

        void Cell(Rect r, string caption, Color color, bool lit, float size)
        {
            Fill(r, lit ? new Color(1f, 0.85f, 0.3f) : new Color(1, 1, 1, 0.75f));
            float b = lit ? 6 : 1.5f;
            Fill(new Rect(r.x + b, r.y + b, r.width - 2 * b, r.height - 2 * b), color);
            Label(r, caption, Mathf.Min(size, r.width * 1.35f / Mathf.Max(2, caption.Length)), TextAnchor.MiddleCenter, true);
        }

        void Chip(Vector2 at, Color color, int amount)
        {
            Disc(at + new Vector2(2, 3), 21, new Color(0, 0, 0, 0.5f));
            Disc(at, 21, Color.white);
            Disc(at, 17.5f, color * 0.75f + new Color(0, 0, 0, 0.25f));
            string t = amount.ToString();
            Label(new Rect(at.x - 30, at.y - 16, 60, 32), t, t.Length > 2 ? 15 : 19, TextAnchor.MiddleCenter, true);
        }

        // Teams

        void DrawTeams(RouletteGame g, Rect r)
        {
            int n = g.Players.Count;
            const float gap = 16f;
            float cw = Mathf.Min(420f, (r.width - (n - 1) * gap) / n);
            for (int i = 0; i < n; i++)
            {
                int team = g.Players[i];
                var td = turns.Config.teams[team];
                int chips = turns.Teams[team].chips, stake = g.Stake(team);
                var c = new Rect(r.x + i * (cw + gap), r.y, cw, r.height);
                Fill(c, new Color(0, 0, 0, 0.5f));
                Fill(new Rect(c.x, c.y, c.width, 8), td.color);
                Label(new Rect(c.x + 16, c.y + 16, c.width - 32, 38), $"<color=#{ColorUtility.ToHtmlStringRGB(td.color)}>{td.name}</color>", 30, TextAnchor.MiddleLeft, true);

                string state;
                if (g.Stage == RouletteStage.Result)
                {
                    int net = g.Net(team);
                    state = stake == 0 ? "<color=#AAAAAA>bez zakładu</color>" : net > 0 ? $"<color=#7CFF7C>+{net}</color>" : net < 0 ? $"<color=#FF7C7C>−{-net}</color>" : "0";
                }
                else if (g.Stage == RouletteStage.Spinning) state = "";
                else state = chips <= 0 ? "<color=#AAAAAA>brak żetonów</color>" : g.IsReady(team) ? "<color=#7CFF7C>GOTOWI</color>" : "<color=#FFD24A>obstawiają…</color>";
                Label(new Rect(c.x + 16, c.y + 52, c.width - 32, 36), state, g.Stage == RouletteStage.Result && stake > 0 ? 34 : 21, TextAnchor.MiddleLeft, true);

                Label(new Rect(c.x + 16, c.y + 88, c.width - 32, 28), $"Żetony: {chips}  ·  stawka: {stake}", 19, TextAnchor.MiddleLeft);

                var bets = g.Bets(team);
                int shown = bets.Count > 7 ? 6 : bets.Count; // seven lines fit
                for (int k = 0; k < shown; k++)
                {
                    var b = bets[k];
                    bool won = g.Stage == RouletteStage.Result && RouletteGame.Payout(b.id, b.amount, g.Result) > 0;
                    string line = $"{b.amount} → {RouletteTable.Name(b.id).Replace("Numery ", "")} ({RouletteTable.Odds(b.id)}:1)";
                    if (won) line = $"<color=#7CFF7C>{line}</color>";
                    Label(new Rect(c.x + 16, c.y + 120 + k * 29, c.width - 32, 28), line, 18, TextAnchor.MiddleLeft, won);
                }
                if (bets.Count > shown) Label(new Rect(c.x + 16, c.y + 120 + shown * 29, c.width - 32, 28), $"+ {bets.Count - shown} kolejnych zakładów", 18, TextAnchor.MiddleLeft);
            }
        }

        // Drawing helpers (coordinates in 1/1080 of the screen height)

        void Prepare()
        {
            BeginLayout();
            if (wheel == null) wheel = BuildWheel(1024);
            if (disc == null) disc = BuildDisc(96);
        }

        void Disc(Vector2 c, float radius, Color color)
        {
            var prev = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(Px(new Rect(c.x - radius, c.y - radius, radius * 2, radius * 2)), disc);
            GUI.color = prev;
        }

        static Texture2D BuildDisc(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = new Vector2(x + 0.5f - size * 0.5f, y + 0.5f - size * 0.5f).magnitude;
                px[y * size + x] = new Color(1, 1, 1, Mathf.Clamp01(size * 0.5f - d));
            }
            tex.SetPixels32(px);
            tex.Apply(true);
            return tex;
        }

        /// <summary>Wheel picture without the numbers; pocket 0 is at the top.</summary>
        public static Texture2D BuildWheel(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            var px = new Color32[size * size];
            float pixel = 2f / size;
            var wood = new Color(0.32f, 0.16f, 0.07f);
            float[] rings = { 0.945f, 0.84f, 0.66f, 0.5f };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var p = new Vector2((x + 0.5f) * pixel - 1f, (y + 0.5f) * pixel - 1f);
                float r = p.magnitude;
                float a = Mathf.Atan2(p.x, p.y) * Mathf.Rad2Deg;
                if (a < 0f) a += 360f;
                float slot = a / PocketAngle;
                int i = Mathf.RoundToInt(slot) % RouletteTable.Numbers;
                float edge = (0.5f - Mathf.Abs(slot - Mathf.Round(slot))) * PocketAngle * Mathf.Deg2Rad * r; // distance to the pocket wall

                Color c;
                if (r > 0.95f) c = wood * 1.25f;
                else if (r > 0.84f) c = Color.Lerp(wood * 0.55f, wood * 0.95f, Mathf.Abs(r - 0.9f) / 0.06f); // ball track
                else if (r > 0.5f)
                {
                    c = RouletteTable.ColorOf(RouletteTable.Wheel[i]);
                    if (r < 0.66f) c *= 0.62f; // pockets
                    c = Color.Lerp(Gold, c, Mathf.Clamp01((edge - 0.004f) / pixel + 0.5f));
                }
                else
                {
                    c = Color.Lerp(wood * 1.7f, wood * 0.9f, r / 0.5f);
                    // Four golden arms and the hub
                    float arm = Mathf.Min(Mathf.Abs(p.x), Mathf.Abs(p.y));
                    if (r < 0.34f) c = Color.Lerp(Gold, c, Mathf.Clamp01((arm - 0.022f) / pixel + 0.5f));
                    c = Color.Lerp(Gold * 1.1f, c, Mathf.Clamp01((r - 0.1f) / pixel + 0.5f));
                }
                foreach (float ring in rings)
                    c = Color.Lerp(Gold, c, Mathf.Clamp01((Mathf.Abs(r - ring) - 0.005f) / pixel + 0.5f));
                c.a = Mathf.Clamp01((0.995f - r) / pixel + 0.5f);
                px[y * size + x] = c;
            }
            tex.SetPixels32(px);
            tex.Apply(true);
            return tex;
        }
    }
}
