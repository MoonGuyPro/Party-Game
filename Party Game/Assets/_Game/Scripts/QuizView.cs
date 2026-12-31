using System.Collections.Generic;
using UnityEngine;

namespace PartyGame
{
    /// <summary>Full-screen Quiz 2026: the new photo at the top, the timeline with the placed ones at the bottom.</summary>
    public class QuizView : FullScreenView
    {
        static readonly Color Green = new(0.18f, 0.58f, 0.28f);
        static readonly Color Red = new(0.65f, 0.22f, 0.2f);
        static readonly Color SlotColor = new(0.2f, 0.36f, 0.62f);
        static readonly string[] Months = { "styczeń", "luty", "marzec", "kwiecień", "maj", "czerwiec", "lipiec", "sierpień", "wrzesień", "październik", "listopad", "grudzień" };

        TurnManager turns;
        readonly PhotoCache photos = new();

        public static string MonthName(int month) => month >= 1 && month <= 12 ? Months[month - 1] : "?";

        void Awake() => turns = FindAnyObjectByType<TurnManager>();

        void OnDestroy() => photos.Keep();

        void Update()
        {
            var q = turns != null ? turns.Quiz : null;
            if (q == null) { photos.Keep(); return; }
            var paths = new List<string> { q.Current?.Path };
            foreach (var c in q.Cards) paths.Add(c.Path);
            photos.Keep(paths.ToArray());
        }

        void OnGUI()
        {
            var q = turns != null ? turns.Quiz : null;
            if (q == null || DebugConsole.TakesEvent) return;
            GUI.depth = -5; // over the HUD, under the QR code panel
            BeginLayout();

            float w = Width;
            int points = turns.Config.quizPoints;
            var team = turns.Config.teams[turns.ActiveTeam];
            Fill(new Rect(0, 0, w, 1080), new Color(0.05f, 0.07f, 0.12f));
            Fill(new Rect(0, 0, w, 90), new Color(0, 0, 0, 0.45f));
            Label(new Rect(40, 12, 500, 66), $"<color=#FFD24A>{(turns.LandedCategory?.name ?? "").ToUpperInvariant()}</color>", 50, TextAnchor.MiddleLeft, true);
            FitLabel(new Rect(w / 2 - 300, 12, 600, 66), $"<color=#{ColorUtility.ToHtmlStringRGB(team.color)}>{team.name}</color>" + (turns.InEnglish ? "  <color=#FFD24A>PO ANGIELSKU!</color>" : ""), 46, TextAnchor.MiddleCenter);
            Label(new Rect(w - 640, 12, 600, 66), $"Zdjęcie {Mathf.Min(q.Placed + (q.Stage == QuizStage.Placing ? 1 : 0), q.Photos)}/{q.Photos}   ·   +{q.Correct * points} pkt", 38, TextAnchor.MiddleRight, true);

            // The photo to place
            var big = q.Stage == QuizStage.Intro ? q.Cards[0] : q.Current;
            float pw = Mathf.Min(920f, w - 880f);
            var photo = new Rect((w - pw) / 2, 104, pw, 440);
            if (big != null)
            {
                Photo(photo, big);
                FitLabel(new Rect(60, 550, w - 120, 56), big.Event.caption, 42, TextAnchor.MiddleCenter);
            }

            var status = new Rect(60, 612, w - 120, 56);
            bool answered = q.Stage is QuizStage.Result or QuizStage.Done && q.Current != null;
            if (q.Stage == QuizStage.Intro)
                FitLabel(status, "To jest pierwsze wydarzenie, od niego zaczyna się oś czasu", 34, TextAnchor.MiddleCenter);
            else if (q.Stage == QuizStage.Placing)
                FitLabel(status, q.Cards.Count == 1 ? "Wydarzyło się PRZED czy PO tym wydarzeniu na osi?" : "W którym miejscu na osi czasu? Kliknijcie na telefonie", 34, TextAnchor.MiddleCenter);
            else if (answered)
                FitLabel(status, q.LastCorrect ? $"<color=#7CFF7C>DOBRZE! +{points} pkt</color>" : $"<color=#FF7C7C>ŹLE</color> — to był {MonthName(q.Current.Event.month)}", 44, TextAnchor.MiddleCenter);

            DrawTimeline(q, w, answered);

            var button = new Rect(w - 420, 440, 380, 100);
            if (q.Stage == QuizStage.Intro && Button(button, "START (Spacja)", turns.EnglishLock > 0 ? new Color(0.3f, 0.3f, 0.33f) : Green, 36)) turns.QuizNext(q.Number);
            else if (q.Stage == QuizStage.Result && Button(button, "DALEJ (Spacja)", Green, 36)) turns.QuizNext(q.Number);
            else if (q.Stage == QuizStage.Done)
            {
                FitLabel(new Rect(w - 420, 330, 380, 50), $"Dobrze: {q.Correct}/{q.Photos}", 40, TextAnchor.MiddleCenter);
                FitLabel(new Rect(w - 420, 380, 380, 50), $"Razem +{q.Correct * points} pkt", 40, TextAnchor.MiddleCenter);
                if (Button(button, turns.TurnEndsIn > 0 ? $"DALEJ za {turns.TurnEndsIn} s" : "KONIEC TURY (Spacja)", Green, 34)) turns.EndTurn();
            }
            if (q.Stage == QuizStage.Intro && turns.UsableSwapItem >= 0
                && Button(new Rect(40, 440, 380, 100), $"{turns.Config.shopItems[turns.UsableSwapItem].name} (X)", SlotColor, 32))
                turns.UseItem(turns.UsableSwapItem, turns.ActiveTeam);
        }

        void DrawTimeline(TimelineQuiz q, float w, bool answered)
        {
            int n = q.Cards.Count;
            const float top = 690f, margin = 30f;
            bool placing = q.Stage == QuizStage.Placing;
            float slot = n == 1 ? 220f : 90f;
            float card = Mathf.Min(360f, (w - 2 * margin - (n + 1) * slot) / n);
            float x = (w - n * card - (n + 1) * slot) / 2f;

            Fill(new Rect(margin, 1036, w - 2 * margin, 6), new Color(1f, 0.82f, 0.29f));
            Label(new Rect(margin, 1042, 300, 34), "wcześniej", 26, TextAnchor.MiddleLeft);
            Label(new Rect(w - margin - 300, 1042, 300, 34), "później", 26, TextAnchor.MiddleRight);

            for (int i = 0; i <= n; i++)
            {
                if (placing)
                {
                    string caption = n == 1 ? (i == 0 ? "PRZED (1)" : "PO (2)") : (i + 1).ToString();
                    if (Button(new Rect(x + 8, top + 50, slot - 16, 160), caption, SlotColor, 40)) { turns.QuizPlace(q.Number, i); return; }
                }
                x += slot;
                if (i == n) break;

                var c = q.Cards[i];
                bool fresh = answered && q.LastCorrect && c == q.Current;
                Fill(new Rect(x, top, card, 338), fresh ? Green : new Color(0.16f, 0.18f, 0.26f));
                Photo(new Rect(x + 8, top + 8, card - 16, 200), c);
                bool month = turns.QuizMonthsVisible;
                Wrapped(new Rect(x + 10, top + 212, card - 20, month ? 88 : 122), c.Event.caption, 26, 3);
                if (month) FitLabel(new Rect(x + 10, top + 300, card - 20, 34), $"<color=#FFD24A>{MonthName(c.Event.month)}</color>", 28, TextAnchor.MiddleCenter);
                x += card;
            }
        }

        void Photo(Rect r, QuizCard card)
        {
            Fill(r, new Color(0, 0, 0, 0.5f));
            var tex = photos.Get(card.Path);
            if (tex != null) GUI.DrawTexture(Px(r), tex, ScaleMode.ScaleToFit);
            else FitLabel(r, "Brak zdjęcia", 30, TextAnchor.MiddleCenter);
        }

        // Splits the text into at most maxLines lines of similar length; each one still shrinks when needed
        void Wrapped(Rect r, string text, float size, int maxLines)
        {
            int perLine = Mathf.Max(Mathf.FloorToInt(r.width / (size * 0.56f)), Mathf.CeilToInt(text.Length / (float)maxLines) + 4);
            var lines = new List<string> { "" };
            foreach (var word in text.Split(' '))
            {
                if (lines[^1].Length > 0 && lines[^1].Length + 1 + word.Length > perLine && lines.Count < maxLines) lines.Add("");
                lines[^1] += (lines[^1].Length > 0 ? " " : "") + word;
            }
            float h = Mathf.Min(r.height / lines.Count, size * 1.25f);
            float y = r.y + (r.height - h * lines.Count) / 2f;
            foreach (var line in lines)
            {
                FitLabel(new Rect(r.x, y, r.width, h), line, size, TextAnchor.MiddleCenter);
                y += h;
            }
        }
    }
}
