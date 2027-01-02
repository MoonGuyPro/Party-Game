using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PartyGame
{
    /// <summary>Full-screen summary at the end of the game: who won and everything that was counted.</summary>
    public class SummaryView : FullScreenView
    {
        static readonly Color Panel = new(0.1f, 0.1f, 0.15f);
        static readonly Color Stripe = new(1f, 1f, 1f, 0.035f);
        const string Grey = "#A4AAC8";

        TurnManager turns;

        void Awake() => turns = FindAnyObjectByType<TurnManager>();

        void OnGUI()
        {
            var g = turns != null ? turns.Summary : null;
            if (g == null || DebugConsole.TakesEvent) return;
            GUI.depth = -8; // over every other screen, under the QR code panel
            BeginLayout();

            float w = Width;
            bool final = turns.Phase == TurnPhase.GameOver && !g.Example;
            Fill(new Rect(0, 0, w, 1080), new Color(0.05f, 0.05f, 0.09f));
            DrawHeader(g, w, final || g.Example);

            const float top = 176, bottom = 972;
            float left = (w - 110) * 0.48f, right = w - 110 - left;
            const float gambling = 206;
            DrawTable(g, new Rect(40, top, left, bottom - top - gambling - 20));
            DrawGambling(g, new Rect(40, bottom - gambling, left, gambling));
            DrawCategories(g, new Rect(70 + left, top, right, 500));
            DrawHistory(g, new Rect(70 + left, top + 520, right, bottom - top - 520));

            if (final)
            {
                if (Button(new Rect(w / 2 - 220, 990, 440, 74), "NOWA GRA", new Color(0.18f, 0.58f, 0.28f), 36))
                    SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
            else if (Button(new Rect(w / 2 - 220, 990, 440, 74), "ZAMKNIJ (Esc)", new Color(0.28f, 0.28f, 0.33f), 32)) turns.CloseSummary();

            // Nothing below may react to clicks and keys
            if (Event.current.isMouse || Event.current.isKey) Event.current.Use();
        }

        void DrawHeader(GameStats g, float w, bool over)
        {
            int leader = g.Leader();
            int winner = !over ? -1 : turns.Winner >= 0 && !g.Example ? turns.Winner : leader;
            Color c = winner >= 0 ? turns.Config.teams[winner].color : new Color(0.3f, 0.3f, 0.4f);
            Fill(new Rect(0, 0, w, 150), c * 0.45f + new Color(0, 0, 0, 0.55f));
            Fill(new Rect(0, 150, w, 6), c);
            string head = winner >= 0 ? $"<color=#FFD24A>♛</color>  WYGRYWAJĄ {turns.Config.teams[winner].name.ToUpper()}!  <color=#FFD24A>♛</color>" : "STATYSTYKI GRY";
            FitLabel(new Rect(40, 12, w - 80, 86), head, 66, TextAnchor.MiddleCenter);
            string info = $"{g.Rounds} {Plural(g.Rounds, "runda", "rundy", "rund")}   ·   czas gry: {Duration(g.Seconds)}";
            if (g.Example) info += "   ·   <color=#FFD24A>PRZYKŁADOWE DANE</color>";
            Label(new Rect(40, 98, w - 80, 42), info, 27, TextAnchor.MiddleCenter);
        }

        // better: 1 = the higher number is highlighted, 0 = none
        void DrawTable(GameStats g, Rect r)
        {
            Fill(r, Panel);
            TeamStats a = g.Teams[0], b = g.Teams[1];
            int top = turns.Config.diceMax;
            var rows = new List<(string name, string a, string b, float va, float vb, int better)>();
            void Row(string name, int va, int vb, int better = 1) => rows.Add((name, va.ToString(), vb.ToString(), va, vb, better));

            Row("Korony", a.crowns, b.crowns);
            Row("Korony kupione", a.crownsBought, b.crownsBought);
            Row("Korony ukradzione", a.crownsStolen, b.crownsStolen);
            Row("Żetony na koniec", a.chips, b.chips);
            Row("Najwięcej żetonów naraz", a.maxChips, b.maxChips);
            Row("Zarobione w kategoriach", a.Earned, b.Earned);
            Row("Wydane na korony", a.spentOnCrowns, b.spentOnCrowns, 0);
            Row("Wydane w sklepie", a.spentInShop, b.spentInShop, 0);
            rows.Add(("Najlepszy wynik", Best(a), Best(b), a.bestGain, b.bestGain, 1));
            Row("Wygrane rundy wspólne", a.commonWins, b.commonWins);
            rows.Add(("Średni rzut kostką", a.AverageRoll.ToString("0.0"), b.AverageRoll.ToString("0.0"), a.AverageRoll, b.AverageRoll, 1));
            Row($"Wyrzucone {top}", a.topRolls, b.topRolls);
            Row("Przebyte pola", a.tiles, b.tiles);
            rows.Add(("Przedmioty: kupione / użyte", $"{a.itemsBought} / {a.itemsUsed}", $"{b.itemsBought} / {b.itemsUsed}", 0, 0, 0));
            rows.Add(("Udane kradzieże", $"{a.theftsDone} z {a.theftsTried}", $"{b.theftsDone} z {b.theftsTried}", a.theftsDone, b.theftsDone, 1));
            Row("Ukradzione żetony", a.chipsStolen, b.chipsStolen);
            rows.Add(("Wizyty: sklep / kasyno", $"{a.shopVisits} / {a.casinoVisits}", $"{b.shopVisits} / {b.casinoVisits}", 0, 0, 0));
            if (a.corrections != 0 || b.corrections != 0) rows.Add(("Korekty mistrza gry", Signed(a.corrections), Signed(b.corrections), 0, 0, 0));

            float mid = r.width * 0.4f, side = (r.width - mid) / 2f;
            TeamHeader(0, new Rect(r.x, r.y, side, 56));
            TeamHeader(1, new Rect(r.x + side + mid, r.y, side, 56));
            float h = (r.height - 64) / rows.Count, y = r.y + 60;
            for (int i = 0; i < rows.Count; i++, y += h)
            {
                var row = rows[i];
                if (i % 2 == 0) Fill(new Rect(r.x, y, r.width, h), Stripe);
                FitLabel(new Rect(r.x + side, y, mid, h), $"<color={Grey}>{row.name}</color>", 23, TextAnchor.MiddleCenter);
                Value(new Rect(r.x + 12, y, side - 24, h), row.a, 0, row.better > 0 && row.va > row.vb);
                Value(new Rect(r.x + side + mid + 12, y, side - 24, h), row.b, 1, row.better > 0 && row.vb > row.va);
            }
        }

        void TeamHeader(int team, Rect r, float size = 32)
        {
            Fill(r, turns.Config.teams[team].color * 0.75f + new Color(0, 0, 0, 0.25f));
            FitLabel(new Rect(r.x + 10, r.y, r.width - 20, r.height), turns.Config.teams[team].name, size, TextAnchor.MiddleCenter);
        }

        // Black Jack, poker and roulette: balance, won-drawn-lost games, the best and the worst one
        void DrawGambling(GameStats g, Rect r)
        {
            Fill(r, Panel);
            var names = turns.GamblingNames();
            float first = r.width * 0.2f, side = (r.width - first) / 2f, sub = side / 4f;
            Label(new Rect(r.x + 16, r.y, first - 16, 38), "Hazard", 28, TextAnchor.MiddleLeft, true);
            string[] captions = { "bilans", "W–R–P", "najlepiej", "najgorzej" };
            float h = (r.height - 70) / (names.Count + 1);
            for (int t = 0; t < 2; t++)
            {
                float x = r.x + first + t * side;
                TeamHeader(t, new Rect(x + 3, r.y, side - 3, 38), 26);
                for (int k = 0; k < 4; k++) Label(new Rect(x + k * sub, r.y + 40, sub, 26), $"<color={Grey}>{captions[k]}</color>", 18, TextAnchor.MiddleCenter);
            }
            var sum = new[] { new CategoryStats(), new CategoryStats() };
            for (int i = 0; i <= names.Count; i++)
            {
                bool total = i == names.Count;
                float y = r.y + 68 + i * h;
                if (total) Fill(new Rect(r.x, y, r.width, h), new Color(1f, 0.82f, 0.29f, 0.16f));
                else if (i % 2 == 0) Fill(new Rect(r.x, y, r.width, h), Stripe);
                FitLabel(new Rect(r.x + 16, y, first - 20, h), total ? "RAZEM" : $"<color={Grey}>{names[i]}</color>", 24, TextAnchor.MiddleLeft);
                for (int t = 0; t < 2; t++)
                {
                    CategoryStats c = sum[t];
                    if (!total && g.Teams[t].categories.TryGetValue(names[i], out c))
                    {
                        sum[t].chips += c.chips;
                        sum[t].won += c.won; sum[t].even += c.even; sum[t].lost += c.lost;
                        sum[t].best = Mathf.Max(sum[t].best, c.best);
                        sum[t].worst = Mathf.Min(sum[t].worst, c.worst);
                    }
                    bool played = c != null && (c.chips != 0 || c.won + c.even + c.lost > 0);
                    float x = r.x + first + t * side;
                    void Cell(int k, string text, float size) => FitLabel(new Rect(x + k * sub + 4, y, sub - 8, h), text, size, TextAnchor.MiddleCenter);
                    if (!played) { Cell(0, $"<color={Grey}>—</color>", 24); continue; }
                    Cell(0, $"<color={(c.chips > 0 ? "#6BE38A" : c.chips < 0 ? "#FF7B7B" : "#C9CDE0")}>{Signed(c.chips)}</color>", total ? 29 : 25);
                    Cell(1, $"<color=#C9CDE0>{c.won}–{c.even}–{c.lost}</color>", 22);
                    Cell(2, $"<color=#C9CDE0>{(c.best > 0 ? Signed(c.best) : "—")}</color>", 22);
                    Cell(3, $"<color=#C9CDE0>{(c.worst < 0 ? Signed(c.worst) : "—")}</color>", 22);
                }
            }
        }

        // The better one stands on its team's colour
        void Value(Rect r, string text, int team, bool better)
        {
            if (better)
            {
                var c = turns.Config.teams[team].color;
                c.a = 0.38f;
                Fill(new Rect(r.x, r.y + 3, r.width, r.height - 6), c);
            }
            FitLabel(new Rect(r.x + 6, r.y, r.width - 12, r.height), better ? text : $"<color=#C9CDE0>{text}</color>", 26, TextAnchor.MiddleCenter);
        }

        void DrawCategories(GameStats g, Rect r)
        {
            Fill(r, Panel);
            var names = new List<string>();
            foreach (var t in g.Teams) foreach (var n in t.categories.Keys) if (!names.Contains(n)) names.Add(n);
            int Sum(string n) { int v = 0; foreach (var t in g.Teams) if (t.categories.TryGetValue(n, out var c)) v += c.chips; return v; }
            names.Sort((x, y) => Sum(y).CompareTo(Sum(x)));

            float col = r.width * 0.31f, first = r.width - 2 * col;
            Label(new Rect(r.x + 20, r.y, first - 20, 56), "Żetony z kategorii", 28, TextAnchor.MiddleLeft, true);
            TeamHeader(0, new Rect(r.x + first, r.y, col, 56));
            TeamHeader(1, new Rect(r.x + first + col, r.y, col, 56));
            if (names.Count == 0)
            {
                Label(new Rect(r.x, r.y + 56, r.width, r.height - 56), $"<color={Grey}>Jeszcze nic nie zagrano</color>", 28, TextAnchor.MiddleCenter);
                return;
            }
            float h = Mathf.Min(44f, (r.height - 64) / names.Count), y = r.y + 60;
            for (int i = 0; i < names.Count; i++, y += h)
            {
                if (i % 2 == 0) Fill(new Rect(r.x, y, r.width, h), Stripe);
                FitLabel(new Rect(r.x + 20, y, first - 30, h), $"<color={Grey}>{names[i]}</color>", 24, TextAnchor.MiddleLeft);
                g.Teams[0].categories.TryGetValue(names[i], out var a);
                g.Teams[1].categories.TryGetValue(names[i], out var b);
                int va = a?.chips ?? 0, vb = b?.chips ?? 0;
                Value(new Rect(r.x + first + 12, y, col - 24, h), Played(a), 0, va > vb);
                Value(new Rect(r.x + first + col + 12, y, col - 24, h), Played(b), 1, vb > va);
            }
        }

        static string Played(CategoryStats c) => c == null || c.plays == 0 && c.chips == 0 ? "—" : $"{Signed(c.chips)}   <color={Grey}>({c.plays}×)</color>";

        // Two bars for every round
        void DrawHistory(GameStats g, Rect r)
        {
            Fill(r, Panel);
            Label(new Rect(r.x + 20, r.y + 4, r.width - 40, 40), "Żetony po każdej rundzie", 26, TextAnchor.MiddleLeft, true);
            int max = 1, n = 0;
            foreach (var t in g.Teams) { n = Mathf.Max(n, t.history.Count); foreach (int v in t.history) max = Mathf.Max(max, v); }
            var area = new Rect(r.x + 74, r.y + 58, r.width - 94, r.height - 98);
            foreach (float part in new[] { 0f, 0.5f, 1f })
            {
                float y = area.yMax - area.height * part;
                Fill(new Rect(area.x, y - 1, area.width, 2), new Color(1, 1, 1, 0.12f));
                Label(new Rect(r.x + 6, y - 14, 58, 28), $"<color={Grey}>{Mathf.RoundToInt(max * part)}</color>", 18, TextAnchor.MiddleRight);
            }
            float slot = area.width / Mathf.Max(n, 8), bar = Mathf.Min(slot * 0.38f, 26f);
            int every = Mathf.Max(1, Mathf.CeilToInt(44f / slot)); // labels must not run into each other
            for (int i = 0; i < n; i++)
            {
                float cx = area.x + slot * (i + 0.5f);
                for (int t = 0; t < g.Teams.Length; t++)
                {
                    if (i >= g.Teams[t].history.Count) continue;
                    float h = area.height * g.Teams[t].history[i] / max;
                    Fill(new Rect(cx + (t == 0 ? -bar - 1 : 1), area.yMax - h, bar, h), turns.Config.teams[t].color);
                }
                if (i % every == 0) Label(new Rect(cx - 40, area.yMax + 4, 80, 28), $"<color={Grey}>{(i == 0 ? "start" : i.ToString())}</color>", 18, TextAnchor.MiddleCenter);
            }
        }

        static string Best(TeamStats t) => t.bestGain > 0 ? $"{t.bestCategory} +{t.bestGain}" : "—";

        static string Signed(int v) => v > 0 ? "+" + v : v < 0 ? "−" + -v : "0";

        static string Duration(float seconds)
        {
            int min = Mathf.FloorToInt(seconds / 60f);
            return min >= 60 ? $"{min / 60} h {min % 60} min" : $"{min} min";
        }

        static string Plural(int n, string one, string few, string many) =>
            n == 1 ? one : n % 10 is >= 2 and <= 4 && (n % 100 < 12 || n % 100 > 14) ? few : many;
    }
}
