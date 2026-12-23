using UnityEngine;

namespace PartyGame
{
    /// <summary>Full-screen Familiada: question, board with hidden answers, errors and the host's answer box.</summary>
    public class FamiliadaView : FullScreenView
    {
        static readonly Color Amber = new(1f, 0.79f, 0.2f);
        static readonly Color Green = new(0.18f, 0.58f, 0.28f);
        static readonly Color Grey = new(0.28f, 0.28f, 0.33f);

        TurnManager turns;
        FamiliadaGame shownGame;
        string typed = "";
        int typingSince; // frame when the answer box appeared

        void Awake() => turns = FindAnyObjectByType<TurnManager>();

        void OnGUI()
        {
            var g = turns != null ? turns.Familiada : null;
            if (g == null) { shownGame = null; return; }
            if (g != shownGame) { shownGame = g; typed = ""; }
            if (g.Stage != FamiliadaStage.Playing) typingSince = Time.frameCount;
            if (DebugConsole.TakesEvent) return;
            GUI.depth = -5; // over the HUD, under the QR code panel
            BeginLayout();

            float w = Width;
            Fill(new Rect(0, 0, w, 1080), new Color(0.05f, 0.06f, 0.16f));
            Fill(new Rect(0, 0, w, 96), new Color(0, 0, 0, 0.45f));
            Label(new Rect(40, 14, 600, 70), "<color=#FFD24A>FAMILIADA</color>", 52, TextAnchor.MiddleLeft, true);
            if (g.Stage != FamiliadaStage.Ready)
                Label(new Rect(w - 640, 14, 600, 70), $"Do wygrania: <color=#FFD24A>{turns.Config.familiadaPoints}</color> pkt", 40, TextAnchor.MiddleRight, true);

            if (g.Stage == FamiliadaStage.Ready)
            {
                Label(new Rect(0, 330, w, 80), "Pytanie jest już wylosowane", 44, TextAnchor.MiddleCenter, true);
                if (Button(new Rect(w * 0.5f - 230, 460, 460, 130), "START (Spacja)", Green, 48)) g.Start();
                return;
            }

            var q = new Rect(60, 116, w - 120, 96);
            Fill(q, Amber);
            Fill(new Rect(q.x + 4, q.y + 4, q.width - 8, q.height - 8), new Color(0.16f, 0.11f, 0.02f));
            FitLabel(new Rect(q.x + 30, q.y, q.width - 60, q.height), g.Question.question, 48, TextAnchor.MiddleCenter);

            DrawBoard(g, new Rect(60, 232, w - 120 - 260, 530));
            DrawErrors(g, new Rect(w - 290, 232, 230, 530));

            var area = new Rect(60, 785, w - 120, 280);
            if (g.Stage == FamiliadaStage.PickTeam)
            {
                Label(new Rect(area.x, area.y, area.width, 50), "Która drużyna zaczyna? (kliknij albo 1–2)", 32, TextAnchor.MiddleCenter, true);
                int t = TeamButtons(area, false);
                if (t >= 0) g.PickTeam(t);
            }
            else if (g.Stage == FamiliadaStage.Playing) DrawAnswerBox(g, area);
            else if (!turns.AwardDone)
            {
                Label(new Rect(area.x, area.y, area.width, 50), $"Koniec pytania! Kto dostaje {turns.Config.familiadaPoints} pkt? (kliknij albo 1–2, 0 = nikt)", 32, TextAnchor.MiddleCenter, true);
                int t = TeamButtons(area, true);
                if (t > -2) turns.AwardFamiliada(t);
            }
            else
            {
                string result = turns.AwardTeam < 0 ? "Nikt nie dostaje punktów" : $"{TeamName(turns.AwardTeam)}: +{turns.Teams[turns.AwardTeam].lastGain} pkt";
                Label(new Rect(area.x, area.y + 10, area.width, 80), result, 56, TextAnchor.MiddleCenter, true);
                if (Button(new Rect(area.center.x - 260, area.y + 120, 520, 84), "NASTĘPNA RUNDA (Spacja)", Green)) turns.FinishCommonRound();
            }
        }

        string TeamName(int team) => $"<color=#{ColorUtility.ToHtmlStringRGB(turns.Config.teams[team].color)}>{turns.Config.teams[team].name}</color>";

        void DrawBoard(FamiliadaGame g, Rect r)
        {
            int n = g.Rows;
            float h = Mathf.Min(104f, r.height / n);
            for (int i = 0; i < n; i++)
            {
                var row = new Rect(r.x, r.y + i * h, r.width, h - 8);
                bool shown = g.IsShown(i), reveal = shown || g.Stage == FamiliadaStage.Done;
                Fill(row, shown ? Amber : new Color(0.35f, 0.4f, 0.6f));
                Fill(new Rect(row.x + 3, row.y + 3, row.width - 6, row.height - 6), shown ? new Color(0.13f, 0.17f, 0.42f) : new Color(0.07f, 0.09f, 0.22f));
                float font = Mathf.Min(44f, h * 0.5f);
                Label(new Rect(row.x + 20, row.y, 70, row.height), $"<color=#FFD24A>{i + 1}.</color>", font, TextAnchor.MiddleLeft, true);
                var textRect = new Rect(row.x + 100, row.y, row.width - 125, row.height);
                string text = g.RowText(i);
                if (!reveal) Label(textRect, "<color=#5A6699>. . . . . . . . . . . . . . . . . . . .</color>", font, TextAnchor.MiddleLeft, true);
                else FitLabel(textRect, shown ? text : $"<color=#8F98BF>{text}</color>", font, TextAnchor.MiddleLeft);
                // The host may accept an answer the game did not recognise
                if (!shown && g.Stage == FamiliadaStage.Playing && GUI.Button(Px(row), GUIContent.none, GUIStyle.none)) g.AcceptRow(i);
            }
        }

        void DrawErrors(FamiliadaGame g, Rect r)
        {
            if (g.Stage != FamiliadaStage.Playing) return;
            Label(new Rect(r.x, r.y, r.width, 40), "BŁĘDY", 28, TextAnchor.MiddleCenter, true);
            float h = Mathf.Min(150f, (r.height - 50) / g.ErrorLimit);
            for (int i = 0; i < g.ErrorLimit; i++)
            {
                var box = new Rect(r.center.x - h * 0.5f, r.y + 50 + i * h, h - 12, h - 12);
                bool on = i < g.Errors;
                Fill(box, on ? new Color(0.6f, 0.08f, 0.08f) : new Color(0, 0, 0, 0.35f));
                Label(box, on ? "X" : "<color=#444A66>X</color>", h * 0.7f, TextAnchor.MiddleCenter, true);
            }
        }

        void DrawAnswerBox(FamiliadaGame g, Rect r)
        {
            // Ignore the key that picked the team
            if (Event.current.type == EventType.KeyDown && Time.frameCount <= typingSince + 1) Event.current.Use();

            Label(new Rect(r.x, r.y, r.width * 0.5f, 50), $"Odpowiadają: {TeamName(g.Team)}", 36, TextAnchor.MiddleLeft, true);
            string feedback = g.Last switch
            {
                FamiliadaResult.Correct => $"<color=#7CFF7C>Dobrze! {g.LastText}</color>",
                FamiliadaResult.AlreadyShown => $"<color=#FFD24A>„{g.LastText}” już jest na tablicy</color>",
                FamiliadaResult.Wrong => $"<color=#FF7C7C>Błąd! „{g.LastText}”</color>",
                _ => "",
            };
            FitLabel(new Rect(r.x + r.width * 0.42f, r.y, r.width * 0.58f, 50), feedback, 32, TextAnchor.MiddleRight);

            bool enter = Event.current.type == EventType.KeyDown && Event.current.keyCode is KeyCode.Return or KeyCode.KeypadEnter;
            var field = new GUIStyle(GUI.skin.textField) { fontSize = Mathf.RoundToInt(40 * s), alignment = TextAnchor.MiddleLeft, richText = false };
            field.padding.left = Mathf.RoundToInt(20 * s);
            GUI.SetNextControlName("familiadaAnswer");
            typed = GUI.TextField(Px(new Rect(r.x, r.y + 66, r.width - 380, 84)), typed, 80, field);
            GUI.FocusControl("familiadaAnswer");
            bool any = !string.IsNullOrWhiteSpace(typed);
            if ((Button(new Rect(r.xMax - 360, r.y + 66, 360, 84), "SPRAWDŹ (Enter)", any ? Green : Grey) || enter) && any)
            {
                g.Answer(typed.Replace("<", "").Replace(">", ""));
                typed = "";
            }

            if (Button(new Rect(r.x, r.y + 172, 300, 60), "Cofnij błąd", Grey, 24)) g.UndoError();
            if (Button(new Rect(r.x + 320, r.y + 172, 300, 60), "Zakończ pytanie", Grey, 24)) g.Finish();
            Label(new Rect(r.x + 650, r.y + 172, r.width - 650, 60), g.IsOpen
                ? "<color=#99A0C0>MG: kliknij zakryte pole, żeby uznać ostatnią odrzuconą odpowiedź</color>"
                : "<color=#99A0C0>MG: kliknij zakrytą odpowiedź, żeby ją uznać</color>", 22, TextAnchor.MiddleLeft);
        }

        /// <summary>Clicked team, -1 for "nobody", -2 when nothing was clicked.</summary>
        int TeamButtons(Rect r, bool nobody)
        {
            int n = turns.TurnOrder.Count, slots = nobody ? n + 1 : n;
            const float gap = 20f;
            float bw = Mathf.Min(330f, (r.width - (slots - 1) * gap) / slots);
            float x = r.center.x - (slots * bw + (slots - 1) * gap) * 0.5f;
            for (int i = 0; i < n; i++)
            {
                var td = turns.Config.teams[turns.TurnOrder[i]];
                if (Button(new Rect(x + i * (bw + gap), r.y + 80, bw, 110), $"{i + 1}. {td.name}", td.color * 0.8f + new Color(0, 0, 0, 0.2f), 36)) return turns.TurnOrder[i];
            }
            return nobody && Button(new Rect(x + n * (bw + gap), r.y + 80, bw, 110), "0. NIKT", Grey, 36) ? -1 : -2;
        }
    }
}
