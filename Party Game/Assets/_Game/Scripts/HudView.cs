using UnityEngine;

namespace PartyGame
{
    public class HudView : MonoBehaviour
    {
        [SerializeField] TurnManager turns;

        GUIStyle label, big, title, small, center;
        float scale;

        void Awake()
        {
            if (turns == null) turns = FindAnyObjectByType<TurnManager>();
        }

        void EnsureStyles()
        {
            float s = Screen.height / 1080f;
            if (label != null && Mathf.Approximately(s, scale)) return;
            scale = s;
            label = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(24 * s), richText = true };
            small = new GUIStyle(label) { fontSize = Mathf.RoundToInt(19 * s) };
            title = new GUIStyle(label) { fontSize = Mathf.RoundToInt(34 * s), fontStyle = FontStyle.Bold };
            big = new GUIStyle(label) { fontSize = Mathf.RoundToInt(90 * s), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            center = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter };
        }

        static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);

        void OnGUI()
        {
            if (turns == null) return;
            EnsureStyles();
            float s = scale;

            if (!string.IsNullOrEmpty(turns.LastError))
            {
                GUI.Label(new Rect(20 * s, 20 * s, Screen.width - 40 * s, 200 * s), "<color=red>" + turns.LastError + "</color>", label);
                return;
            }
            if (turns.Board == null || turns.Board.Data == null || turns.Pawns.Count == 0) return;

            var cfg = turns.Config;
            int active = turns.ActiveTeam;
            var team = cfg.teams[active];

            // Turn panel
            Box(new Rect(16 * s, 16 * s, 560 * s, 200 * s));
            GUI.Label(new Rect(32 * s, 24 * s, 540 * s, 44 * s), $"Runda {turns.Round}", title);
            bool common = turns.Phase is TurnPhase.CommonChoice or TurnPhase.CommonRound;
            GUI.Label(new Rect(32 * s, 72 * s, 540 * s, 36 * s),
                common ? "<b>Kategoria wspólna</b>" : $"Tura: <b><color=#{Hex(team.color)}>{team.name}</color></b>", label);
            int d = CrownDistance(turns.Pawns[active].TileId);
            if (d >= 0)
            {
                GUI.Label(new Rect(32 * s, 108 * s, 540 * s, 32 * s), $"<color=#FFD24A>♛ Do korony: {d} pól</color>  (cena {cfg.crownPrice} żetonów)", small);
            }
            GUI.Label(new Rect(32 * s, 142 * s, 540 * s, 70 * s), Instruction(), small);

            // Dice
            if (turns.Phase is TurnPhase.Rolling or TurnPhase.Moving or TurnPhase.ChoosingPath or TurnPhase.CrownOffer)
            {
                var r = new Rect(Screen.width - 196 * s, 16 * s, 180 * s, 180 * s);
                Box(r);
                GUI.Label(new Rect(r.x, r.y, r.width, r.height - 30 * s), turns.DiceDisplay.ToString(), big);
                if (turns.Phase != TurnPhase.Rolling)
                    GUI.Label(new Rect(r.x, r.yMax - 40 * s, r.width, 34 * s), $"zostało: {turns.StepsLeft}", new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });
            }

            // Teams
            float rowH = 64 * s;
            float y = 212 * s;
            float px = Screen.width - 396 * s;
            Box(new Rect(px, y - 10 * s, 380 * s, turns.TurnOrder.Count * rowH + 20 * s));
            foreach (int t in turns.TurnOrder)
            {
                var td = cfg.teams[t];
                var st = turns.Teams[t];
                int highlighted = turns.Phase == TurnPhase.CommonChoice ? turns.CommonChooser : common ? -1 : active;
                if (t == highlighted) Swatch(new Rect(px, y - 4 * s, 380 * s, rowH - 2 * s), new Color(1, 1, 1, 0.08f));
                Swatch(new Rect(px + 14 * s, y + 6 * s, 24 * s, 24 * s), td.color);
                string name = t == highlighted ? $"<b>{td.name}</b>" : td.name;
                GUI.Label(new Rect(px + 48 * s, y, 330 * s, 34 * s), name, label);
                string gain = st.lastGain > 0 ? $"  <color=#7CFC7C>+{st.lastGain}</color>" : "";
                GUI.Label(new Rect(px + 48 * s, y + 30 * s, 330 * s, 30 * s),
                    $"<color=#9FD3FF>● {st.chips} żetonów</color>{gain}    <color=#FFD24A>♛ {st.crowns}</color>", small);
                y += rowH;
            }

            // Legend
            var cats = BoardCategories();
            float ly = Screen.height - (cats.Count * 28 + 58) * s;
            Box(new Rect(16 * s, ly - 8 * s, 250 * s, (cats.Count * 28 + 50) * s));
            foreach (var c in cats)
            {
                Swatch(new Rect(30 * s, ly + 5 * s, 20 * s, 20 * s), c.UnityColor);
                GUI.Label(new Rect(60 * s, ly, 200 * s, 30 * s), c.name, small);
                ly += 28 * s;
            }
            Swatch(new Rect(30 * s, ly + 5 * s, 20 * s, 20 * s), new Color(1f, 0.78f, 0.2f));
            GUI.Label(new Rect(60 * s, ly, 200 * s, 30 * s), "Cokół korony", small);

            // Fork path labels
            if (turns.Phase == TurnPhase.ChoosingPath && turns.PathOptions != null && Camera.main != null)
            {
                var arrows = PathArrows.Assign(turns, Camera.main);
                for (int i = 0; i < turns.PathOptions.Length; i++)
                {
                    Vector3 sp = Camera.main.WorldToScreenPoint(turns.Board.GetTileTop(turns.PathOptions[i]) + Vector3.up * 1.2f);
                    if (sp.z < 0) continue;
                    var r = new Rect(sp.x - 30 * s, Screen.height - sp.y - 30 * s, 60 * s, 60 * s);
                    Box(r);
                    GUI.Label(r, PathArrows.ToSymbol(arrows[i]), new GUIStyle(big) { fontSize = Mathf.RoundToInt(40 * s) });
                }
            }

            // Crown offer
            if (turns.Phase == TurnPhase.CrownOffer)
            {
                var r = CenterPanel(700, 230);
                Swatch(new Rect(r.x, r.y, r.width, 16 * s), new Color(1f, 0.78f, 0.2f));
                GUI.Label(new Rect(r.x, r.y + 26 * s, r.width, 90 * s), "<color=#FFD24A>♛ KORONA ♛</color>", new GUIStyle(big) { fontSize = Mathf.RoundToInt(60 * s) });
                GUI.Label(new Rect(r.x, r.y + 112 * s, r.width, 40 * s),
                    $"<color=#{Hex(team.color)}>{team.name}</color>: kupić za {cfg.crownPrice} żetonów? (masz {turns.Teams[active].chips})", center);
                GUI.Label(new Rect(r.x, r.yMax - 56 * s, r.width, 36 * s), "<b>T / Enter</b> — kupuję     <b>N / Esc</b> — nie teraz", center);
            }

            // Landed tile
            bool landedPhase = turns.Phase is TurnPhase.Landed or TurnPhase.Timing or TurnPhase.Scoring or TurnPhase.Settled;
            if (turns.Phase == TurnPhase.Hitster && turns.LandedCategory != null)
                DrawHitster(team, turns.LandedCategory);
            else if (landedPhase && turns.LandedCategory != null && turns.ActiveRule != null)
                DrawRuledCategory(team, turns.LandedCategory, turns.ActiveRule);
            else if (landedPhase && turns.LandedCategory != null)
            {
                var c = turns.LandedCategory;
                var r = CenterPanel(700, 240);
                Swatch(new Rect(r.x, r.y, r.width, 16 * s), c.UnityColor);
                GUI.Label(new Rect(r.x, r.y + 24 * s, r.width, 40 * s), LandedIntro(team), center);
                string headline = c.Kind == TileKind.Drink ? "PORA SIĘ NAPIĆ!" : c.name.ToUpper();
                GUI.Label(new Rect(r.x, r.y + 62 * s, r.width, 100 * s), $"<color=#{Hex(c.UnityColor)}>{headline}</color>", new GUIStyle(big) { fontSize = Mathf.RoundToInt(64 * s) });

                string footer;
                if (turns.Phase == TurnPhase.Settled)
                    footer = $"<color=#7CFC7C>+{turns.Teams[active].lastGain} żetonów</color>   ·   Spacja / Enter — następna drużyna";
                else if (turns.LandedNeedsResult)
                    footer = $"Mistrz gry: ile poprawnych odpowiedzi? <b>0–{cfg.maxCorrectAnswersPlaceholder}</b>  (×{cfg.chipsPerCorrectAnswer} żetonów)";
                else if (c.Kind == TileKind.Gambling)
                    footer = "Ruletka powstanie w Etapie 6   ·   Spacja — dalej";
                else
                    footer = "Spacja — dalej";
                GUI.Label(new Rect(r.x, r.yMax - 56 * s, r.width, 40 * s), footer, center);
            }

            // Common category choice
            if (turns.Phase == TurnPhase.CommonChoice && turns.CommonChooser >= 0)
            {
                var chooser = cfg.teams[turns.CommonChooser];
                var r = new Rect(Screen.width * 0.5f - 430 * s, Screen.height * 0.5f - 190 * s, 860 * s, 380 * s);
                Swatch(r, new Color(0, 0, 0, 0.85f));
                Swatch(new Rect(r.x, r.y, r.width, 16 * s), chooser.color);
                GUI.Label(new Rect(r.x, r.y + 28 * s, r.width, 50 * s), $"KONIEC RUNDY {turns.Round}", new GUIStyle(title) { alignment = TextAnchor.MiddleCenter });
                GUI.Label(new Rect(r.x, r.y + 82 * s, r.width, 40 * s),
                    $"Kategorię wspólną wybiera <b><color=#{Hex(chooser.color)}>{chooser.name}</color></b> (najmniej żetonów)", center);

                int n = turns.CommonOptions.Count;
                float bw = 360 * s, bh = 150 * s, gap = 40 * s;
                float bx = r.x + (r.width - (n * bw + (n - 1) * gap)) * 0.5f;
                for (int i = 0; i < n; i++)
                {
                    var c = turns.CommonOptions[i];
                    var br = new Rect(bx + i * (bw + gap), r.y + 160 * s, bw, bh);
                    bool hover = br.Contains(Event.current.mousePosition);
                    Swatch(br, hover ? Color.Lerp(c.UnityColor, Color.white, 0.25f) : c.UnityColor);
                    GUI.Label(br, $"<b>{c.name.ToUpper()}</b>", new GUIStyle(big) { fontSize = Mathf.RoundToInt(44 * s) });
                    if (GUI.Button(br, GUIContent.none, GUIStyle.none))
                        turns.ChooseCommonCategory(i);
                }
                GUI.Label(new Rect(r.x, r.yMax - 46 * s, r.width, 34 * s), "Kliknij kategorię", new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });
            }

            // Common round
            if (turns.Phase == TurnPhase.CommonRound && turns.CommonCategory != null)
            {
                var c = turns.CommonCategory;
                var r = new Rect(Screen.width * 0.5f - 400 * s, Screen.height * 0.5f - 140 * s, 800 * s, 280 * s);
                Swatch(r, new Color(0, 0, 0, 0.85f));
                Swatch(new Rect(r.x, r.y, r.width, 16 * s), c.UnityColor);
                GUI.Label(new Rect(r.x, r.y + 28 * s, r.width, 40 * s), "Kategoria wspólna — grają wszystkie drużyny", center);
                GUI.Label(new Rect(r.x, r.y + 70 * s, r.width, 110 * s), $"<color=#{Hex(c.UnityColor)}>{c.name.ToUpper()}</color>", new GUIStyle(big) { fontSize = Mathf.RoundToInt(72 * s) });
                GUI.Label(new Rect(r.x, r.yMax - 60 * s, r.width, 40 * s), "Moduł kategorii w przygotowaniu   ·   Spacja / Enter — następna runda", center);
            }

            // Notice
            if (!string.IsNullOrEmpty(turns.Notice))
            {
                var r = new Rect(Screen.width * 0.5f - 380 * s, 24 * s, 760 * s, 64 * s);
                Swatch(r, new Color(0.1f, 0.07f, 0f, 0.85f));
                GUI.Label(r, $"<b><color=#FFD24A>{turns.Notice}</color></b>", new GUIStyle(center) { fontSize = Mathf.RoundToInt(28 * s) });
            }

            GUI.Label(new Rect(280 * s, Screen.height - 40 * s, Screen.width - 290 * s, 32 * s),
                "<color=#FFFFFFAA>WASD — kamera (Shift szybciej)   ·   Scroll — zoom   ·   F — do pionka   ·   Tab — cała plansza / pionek   ·   +/− — korekta żetonów (MG)</color>", new GUIStyle(small) { alignment = TextAnchor.MiddleRight });
        }

        // Card + timer + scoring panel for categories with rules
        void DrawRuledCategory(TeamDef team, CategoryDef c, CategoryRule rule)
        {
            float s = scale;
            int topicCount = turns.NeedsTopic ? turns.Topics.Count : 0;
            int cols = Mathf.Min(3, Mathf.Max(1, topicCount)), rows = (topicCount + cols - 1) / cols;
            var r = CenterPanel(900, topicCount > 0 ? 206 + rows * 66 + 50 : 330);
            Swatch(new Rect(r.x, r.y, r.width, 16 * s), c.UnityColor);
            GUI.Label(new Rect(r.x, r.y + 22 * s, r.width, 36 * s), LandedIntro(team), center);
            GUI.Label(new Rect(r.x, r.y + 54 * s, r.width, 80 * s), $"<color=#{Hex(c.UnityColor)}>{c.name.ToUpper()}</color>", new GUIStyle(big) { fontSize = Mathf.RoundToInt(56 * s) });

            string info = !string.IsNullOrEmpty(rule.cardSource) ? $"Karta {rule.cardSource} – {c.name}"
                : turns.ChosenTopic != null ? $"Kategoria pytań: <b><color=#FFD24A>{turns.ChosenTopic}</color></b>" : "";
            GUI.Label(new Rect(r.x, r.y + 132 * s, r.width, 34 * s), info, center);
            string timeInfo = rule.timeSeconds > 0 ? $"   ·   {rule.timeSeconds} s" : "";
            string unit = string.IsNullOrEmpty(rule.cardSource) ? "odpowiedź" : "hasło";
            GUI.Label(new Rect(r.x, r.y + 166 * s, r.width, 30 * s),
                $"{rule.pointsPerAnswer} pkt za {unit}   ·   max {rule.MaxPoints} pkt ({rule.maxAnswers}){timeInfo}",
                new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });

            var area = new Rect(r.x, r.y + 206 * s, r.width, r.height - 206 * s);
            switch (turns.Phase)
            {
                case TurnPhase.Landed when topicCount > 0:
                    GUI.Label(new Rect(r.x, area.y - 6 * s, r.width, 30 * s), $"<color=#{Hex(team.color)}>{team.name}</color> wybiera kategorię pytań (kliknij albo cyfra)", center);
                    float tw = 270 * s, th = 56 * s, gap = 10 * s;
                    float tx = r.center.x - (cols * tw + (cols - 1) * gap) * 0.5f;
                    for (int i = 0; i < topicCount; i++)
                    {
                        var tr = new Rect(tx + (i % cols) * (tw + gap), area.y + 30 * s + (i / cols) * (th + gap), tw, th);
                        string num = i < 9 ? $"{i + 1}. " : "";
                        if (BigButton(tr, num + turns.Topics[i], new Color(0.22f, 0.3f, 0.45f), 22)) turns.ChooseTopic(i);
                    }
                    break;

                case TurnPhase.Landed:
                    var btn = new Rect(r.center.x - 130 * s, area.y + 4 * s, 260 * s, 70 * s);
                    if (BigButton(btn, "START", new Color(0.2f, 0.65f, 0.3f))) turns.StartTimer();
                    GUI.Label(new Rect(r.x, btn.yMax + 6 * s, r.width, 30 * s), "Kliknij lub Spacja / Enter, gdy drużyna jest gotowa", new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });
                    break;

                case TurnPhase.Timing:
                    float left = turns.TimeLeft;
                    int secs = Mathf.CeilToInt(left);
                    string col = left <= 10f ? "#FF5A5A" : "#FFFFFF";
                    GUI.Label(new Rect(r.x, area.y - 6 * s, r.width, 90 * s), $"<color={col}>{secs / 60}:{secs % 60:00}</color>", new GUIStyle(big) { fontSize = Mathf.RoundToInt(80 * s) });
                    Swatch(new Rect(r.x + 40 * s, area.y + 88 * s, (r.width - 80 * s), 8 * s), new Color(1, 1, 1, 0.15f));
                    Swatch(new Rect(r.x + 40 * s, area.y + 88 * s, (r.width - 80 * s) * left / rule.timeSeconds, 8 * s), c.UnityColor);
                    GUI.Label(new Rect(r.x, area.y + 98 * s, r.width, 26 * s), "Enter — zakończ wcześniej", new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });
                    break;

                case TurnPhase.Scoring:
                    GUI.Label(new Rect(r.x, area.y - 4 * s, r.width, 30 * s), rule.timeSeconds > 0 ? "<b>Czas minął!</b> Ile punktów dostaje drużyna? (kliknij albo cyfra = liczba haseł)" : "MG czyta pytania. Ile punktów dostaje drużyna? (kliknij albo cyfra = liczba poprawnych)", center);
                    int n = rule.maxAnswers + 1;
                    float bw = Mathf.Min(86 * s, (r.width - 40 * s) / n - 6 * s), bh = 70 * s;
                    float bx = r.center.x - (n * (bw + 6 * s) - 6 * s) * 0.5f;
                    for (int i = 0; i < n; i++)
                    {
                        var br = new Rect(bx + i * (bw + 6 * s), area.y + 34 * s, bw, bh);
                        if (BigButton(br, $"{i * rule.pointsPerAnswer}\n<size={Mathf.RoundToInt(16 * s)}>pkt ({i})</size>", new Color(0.25f, 0.25f, 0.3f), 30))
                            turns.SubmitCategoryResult(i);
                    }
                    break;

                case TurnPhase.Settled:
                    GUI.Label(new Rect(r.x, area.y + 10 * s, r.width, 50 * s), $"<color=#7CFC7C>+{turns.Teams[turns.ActiveTeam].lastGain} pkt</color>", new GUIStyle(big) { fontSize = Mathf.RoundToInt(44 * s) });
                    GUI.Label(new Rect(r.x, area.y + 66 * s, r.width, 30 * s), "Spacja / Enter — następna drużyna", center);
                    break;
            }
        }

        string hitsterInput = "";
        int hitsterInputSong = -1;

        // Year timeline: host types the song's year when placed correctly
        void DrawHitster(TeamDef team, CategoryDef c)
        {
            float s = scale;
            var cfg = turns.Config;
            if (hitsterInputSong != turns.HitsterSongsPlayed) { hitsterInput = ""; hitsterInputSong = turns.HitsterSongsPlayed; }

            var r = CenterPanel(1260, 400);
            Swatch(new Rect(r.x, r.y, r.width, 16 * s), c.UnityColor);
            GUI.Label(new Rect(r.x, r.y + 22 * s, r.width, 36 * s), LandedIntro(team), center);
            GUI.Label(new Rect(r.x, r.y + 52 * s, r.width, 70 * s), $"<color=#{Hex(c.UnityColor)}>{c.name.ToUpper()}</color>", new GUIStyle(big) { fontSize = Mathf.RoundToInt(52 * s) });
            GUI.Label(new Rect(r.x, r.y + 118 * s, r.width, 30 * s),
                $"Piosenka <b>{Mathf.Min(turns.HitsterSongsPlayed + 1, cfg.hitsterSongs)}/{cfg.hitsterSongs}</b>   ·   dobrze: <b>{turns.HitsterCorrect}</b> ({turns.HitsterCorrect * cfg.hitsterPointsPerSong} pkt)   ·   {cfg.hitsterPointsPerSong} pkt za piosenkę",
                new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });

            var years = turns.HitsterYears;
            float bw = 108 * s, gap = 12 * s;
            float bx = r.center.x - (years.Count * bw + (years.Count - 1) * gap) * 0.5f;
            for (int i = 0; i < years.Count; i++)
            {
                var br = new Rect(bx + i * (bw + gap), r.y + 160 * s, bw, bw);
                bool fresh = i == turns.HitsterLastAdded;
                Swatch(br, fresh ? new Color(0.95f, 0.75f, 0.15f) : c.UnityColor);
                GUI.Label(br, $"<b>{years[i]}</b>", new GUIStyle(big) { fontSize = Mathf.RoundToInt(32 * s), normal = { textColor = fresh ? Color.black : Color.white } });
            }

            float y = r.y + 160 * s + bw + 22 * s;
            GUI.Label(new Rect(r.x + 40 * s, y, 380 * s, 56 * s), "Dobrze? Wpisz rok piosenki:", label);
            bool enter = Event.current.type == EventType.KeyDown && (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter);
            GUI.SetNextControlName("hitsterYear");
            var field = new GUIStyle(GUI.skin.textField) { fontSize = Mathf.RoundToInt(32 * s), alignment = TextAnchor.MiddleCenter };
            string typed = GUI.TextField(new Rect(r.x + 420 * s, y, 170 * s, 56 * s), hitsterInput, 4, field);
            hitsterInput = new string(System.Array.FindAll(typed.ToCharArray(), char.IsDigit));
            GUI.FocusControl("hitsterYear");

            bool valid = int.TryParse(hitsterInput, out int year) && year >= 1000 && year <= 2100;
            var ok = new Rect(r.x + 610 * s, y, 280 * s, 56 * s);
            if ((BigButton(ok, "DOBRZE (Enter)", valid ? new Color(0.2f, 0.65f, 0.3f) : new Color(0.3f, 0.3f, 0.3f), 24) || enter) && valid)
                turns.HitsterAnswer(year);
            var bad = new Rect(r.x + 910 * s, y, 300 * s, 56 * s);
            if (BigButton(bad, "ŹLE", new Color(0.75f, 0.2f, 0.2f), 24))
                turns.HitsterAnswer(0);
        }

        string LandedIntro(TeamDef team) => turns.LandedViaMystery
            ? $"<color=#{Hex(team.color)}>{team.name}</color> trafia na pole <b>?</b> — wylosowano:"
            : $"<color=#{Hex(team.color)}>{team.name}</color> trafia na pole:";

        bool BigButton(Rect r, string text, Color color, int fontSize = 36)
        {
            bool hover = r.Contains(Event.current.mousePosition);
            Swatch(r, hover ? Color.Lerp(color, Color.white, 0.25f) : color);
            GUI.Label(r, $"<b>{text}</b>", new GUIStyle(big) { fontSize = Mathf.RoundToInt(fontSize * scale) });
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        int cachedFrom = -1, cachedCrown = -1, cachedDist = -1;

        int CrownDistance(int fromTile)
        {
            var crown = turns.Crown;
            int count = turns.Board.TileCount;
            if (crown == null || crown.TileId < 0 || fromTile < 0 || fromTile >= count) return -1;
            if (fromTile != cachedFrom || crown.TileId != cachedCrown)
            {
                cachedFrom = fromTile;
                cachedCrown = crown.TileId;
                int d = turns.Board.Data.ForwardDistances(fromTile)[crown.TileId];
                cachedDist = d == int.MaxValue ? -1 : d;
            }
            return cachedDist;
        }

        Rect CenterPanel(float w, float h)
        {
            float s = scale;
            var r = new Rect(Screen.width * 0.5f - w * 0.5f * s, Screen.height - (h + 70f) * s, w * s, h * s);
            Swatch(r, new Color(0, 0, 0, 0.8f));
            return r;
        }

        string Instruction() => turns.Phase switch
        {
            TurnPhase.WaitingForRoll => "Spacja — rzuć kostką",
            TurnPhase.Rolling => "Rzut...",
            TurnPhase.Moving => "Ruch pionka...",
            TurnPhase.ChoosingPath => "Rozwidlenie! Wybierz ścieżkę strzałką na klawiaturze",
            TurnPhase.CrownOffer => "Korona! T — kup, N — idź dalej",
            TurnPhase.Landed => turns.NeedsTopic ? "Wybierzcie kategorię pytań"
                : turns.ActiveRule != null ? "Weźcie kartę i kliknijcie START"
                : turns.LandedNeedsResult ? "Zagrajcie kategorię, potem MG wpisuje wynik 0–5" : "Spacja — dalej",
            TurnPhase.Timing => "Czas leci!",
            TurnPhase.Scoring => "MG wpisuje wynik",
            TurnPhase.Hitster => "MG puszcza piosenkę, drużyna wskazuje miejsce na osi lat",
            TurnPhase.Settled => "Spacja / Enter — następna drużyna",
            TurnPhase.CommonChoice => "Wybór kategorii wspólnej — kliknij przycisk",
            TurnPhase.CommonRound => "Grają wszystkie drużyny",
            _ => "",
        };

        System.Collections.Generic.List<CategoryDef> boardCategories;

        // Categories that actually appear on tiles (common-only ones are hidden)
        System.Collections.Generic.List<CategoryDef> BoardCategories()
        {
            if (boardCategories != null) return boardCategories;
            var used = new System.Collections.Generic.HashSet<string>();
            foreach (var t in turns.Board.Data.tiles) used.Add(t.type);
            boardCategories = turns.Board.Data.categories.FindAll(c => used.Contains(c.id) && c.Kind != TileKind.Mystery);
            return boardCategories;
        }

        static void Box(Rect r) => Swatch(r, new Color(0, 0, 0, 0.6f));

        static void Swatch(Rect r, Color c)
        {
            var prev = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = prev;
        }
    }
}
