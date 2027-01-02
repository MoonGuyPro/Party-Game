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

        /// <summary>Legend: points for one answer and the most a team can get. Empty when the category has no points.</summary>
        static (string per, string max) Scoring(GameConfig cfg, string id)
        {
            if (id == cfg.quizCategoryId) return ($"{cfg.quizPoints} za zdjęcie", $"max {cfg.quizPoints * cfg.quizPhotos}");
            var rule = cfg.GetRule(id);
            if (rule == null) return ("", "");
            if (id == cfg.drawnWordsCategoryId) // card / drawn by the game
                return ($"{rule.pointsPerAnswer} / {cfg.drawnWordsPoints} za hasło", $"max {rule.MaxPoints} / {cfg.drawnWordsPoints * rule.maxAnswers}");
            string unit = id == cfg.filmCategoryId ? "film" : id == cfg.hitsterCategoryId ? "piosenkę" : string.IsNullOrEmpty(rule.cardSource) ? "odpowiedź" : "hasło";
            return ($"{rule.pointsPerAnswer} za {unit}", $"max {rule.MaxPoints}");
        }

        static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);

        void OnGUI()
        {
            if (turns == null || DebugConsole.TakesEvent) return;
            EnsureStyles();
            float s = scale;

            if (!string.IsNullOrEmpty(turns.LastError))
            {
                GUI.Label(new Rect(20 * s, 20 * s, Screen.width - 40 * s, 200 * s), "<color=red>" + turns.LastError + "</color>", label);
                return;
            }
            if (turns.Phase is TurnPhase.Setup or TurnPhase.GameOver) return; // MenuView and SummaryView draw these
            if (turns.Board == null || turns.Board.Data == null || turns.Pawns.Count == 0) return;
            if (turns.Roulette != null || turns.Familiada != null || turns.FloorDuel != null || turns.Quiz != null) return; // their own views cover the whole screen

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
                GUI.Label(new Rect(32 * s, 108 * s, 540 * s, 32 * s), $"<color=#FFD24A>♛ Do korony: {d} pól</color>  (cena {turns.CrownPrice} żetonów)", small);
            }
            GUI.Label(new Rect(32 * s, 142 * s, 540 * s, 70 * s), Instruction(), small);

            // Dice
            if (turns.Phase is TurnPhase.Rolling or TurnPhase.Moving or TurnPhase.ChoosingPath or TurnPhase.CrownOffer or TurnPhase.CasinoOffer or TurnPhase.ShopOffer or TurnPhase.TheftOffer or TurnPhase.TheftJudge)
            {
                var r = new Rect(Screen.width - 196 * s, 16 * s, 180 * s, 180 * s);
                Box(r);
                GUI.Label(new Rect(r.x, r.y, r.width, r.height - 30 * s), turns.DiceDisplay.ToString(), big);
                if (turns.Phase != TurnPhase.Rolling)
                    GUI.Label(new Rect(r.x, r.yMax - 40 * s, r.width, 34 * s), $"zostało: {turns.StepsLeft}", new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });
            }

            // Teams
            float rowH = 90 * s;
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
                string gain = st.lastGain != 0 ? "  " + Gain(st.lastGain) : "";
                GUI.Label(new Rect(px + 48 * s, y + 30 * s, 330 * s, 30 * s),
                    $"<color=#9FD3FF>● {st.chips} żetonów</color>{gain}    <color=#FFD24A>♛ {st.crowns}/{cfg.crownsToWin}</color>", small);
                string fx = turns.EffectsSummary(t);
                int owned = turns.ItemCount(t);
                string line3 = (owned > 0 ? $"<color=#CCCCCC>Przedmioty: {owned}</color>" : "") + (fx.Length > 0 ? $"{(owned > 0 ? "   " : "")}<color=#FF9F43>{fx}</color>" : "");
                if (line3.Length > 0) GUI.Label(new Rect(px + 48 * s, y + 56 * s, 330 * s, 30 * s), line3, new GUIStyle(small) { fontSize = Mathf.RoundToInt(16 * s) });
                y += rowH;
            }

            // Legend
            var cats = BoardCategories();
            float ly = Screen.height - (cats.Count * 28 + 58) * s;
            Box(new Rect(16 * s, ly - 8 * s, 450 * s, (cats.Count * 28 + 50) * s));
            foreach (var c in cats)
            {
                Swatch(new Rect(30 * s, ly + 5 * s, 20 * s, 20 * s), c.UnityColor);
                GUI.Label(new Rect(60 * s, ly, 200 * s, 30 * s), c.name, small);
                var (per, max) = Scoring(cfg, c.id);
                GUI.Label(new Rect(186 * s, ly, 160 * s, 30 * s), $"<color=#C9CDE0>{per}</color>", small);
                GUI.Label(new Rect(346 * s, ly, 116 * s, 30 * s), $"<color=#FFD24A>{max}</color>", small);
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
                    $"<color=#{Hex(team.color)}>{team.name}</color>: kupić za {turns.CrownPrice} żetonów? (masz {turns.Teams[active].chips})", center);
                GUI.Label(new Rect(r.x, r.yMax - 56 * s, r.width, 36 * s), "<b>T / Enter</b> — kupuję     <b>N / Esc</b> — nie teraz", center);
            }

            if (turns.Phase is TurnPhase.TheftOffer or TurnPhase.TheftJudge) DrawTheft(team);

            // Shopkeeper speech bubble
            if (turns.SpeechVisible && Camera.main != null)
            {
                var head = turns.Board.GetShopkeeperHead(turns.SpeechTile);
                if (head.HasValue)
                {
                    Vector3 sp = Camera.main.WorldToScreenPoint(head.Value);
                    if (sp.z > 0)
                    {
                        var style = new GUIStyle(small) { wordWrap = true, alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(22 * s) };
                        string text = $"<b><color=#1E5A8C>{cfg.shopkeeperName}:</color></b> <color=#111111>{turns.SpeechText}</color>";
                        float bw = 460 * s;
                        float bh = style.CalcHeight(new GUIContent(text), bw - 24 * s) + 20 * s;
                        float bx = Mathf.Clamp(sp.x - bw / 2f, 8 * s, Screen.width - bw - 8 * s);
                        float by = Mathf.Clamp(Screen.height - sp.y - bh - 18 * s, 8 * s, Screen.height - bh - 8 * s);
                        Swatch(new Rect(bx, by, bw, bh), new Color(1f, 1f, 0.97f, 0.97f));
                        Swatch(new Rect(Mathf.Clamp(sp.x - 9 * s, bx + 6 * s, bx + bw - 24 * s), by + bh, 18 * s, 14 * s), new Color(1f, 1f, 0.97f, 0.97f));
                        GUI.Label(new Rect(bx + 12 * s, by + 10 * s, bw - 24 * s, bh - 20 * s), text, style);
                    }
                }
            }

            // Shop offer
            if (turns.Phase == TurnPhase.ShopOffer)
            {
                var r = CenterPanel(760, 250);
                Swatch(new Rect(r.x, r.y, r.width, 16 * s), new Color(0.18f, 0.45f, 0.75f));
                GUI.Label(new Rect(r.x, r.y + 26 * s, r.width, 90 * s), "<color=#6FB7FF>SKLEP</color>", new GUIStyle(big) { fontSize = Mathf.RoundToInt(60 * s) });
                GUI.Label(new Rect(r.x, r.y + 112 * s, r.width, 40 * s),
                    $"<color=#{Hex(team.color)}>{team.name}</color>: wchodzicie do sklepu? Ruch kończy się tutaj.", center);
                GUI.Label(new Rect(r.x, r.yMax - 56 * s, r.width, 36 * s), "<b>T / Enter</b> — wchodzimy     <b>N / Esc</b> — idziemy dalej", center);
            }

            // In the shop
            if (turns.Phase == TurnPhase.Shop)
            {
                var items = cfg.shopItems;
                var st = turns.Teams[active];
                const int cols = 2;
                int rows = (items.Length + cols - 1) / cols;
                float itemH = 116 * s, colW = 830 * s;
                var r = CenterPanel(1660, 180 + rows * 116);
                Swatch(new Rect(r.x, r.y, r.width, 16 * s), new Color(0.18f, 0.45f, 0.75f));
                GUI.Label(new Rect(r.x, r.y + 22 * s, r.width, 36 * s),
                    $"<b><color=#6FB7FF>{cfg.shopSignText.ToUpper()}</color></b>   ·   <color=#{Hex(team.color)}>{team.name}</color> ma <color=#9FD3FF>{st.chips} żetonów</color>", center);
                float itemsY = r.y + 74 * s;
                for (int i = 0; i < items.Length; i++)
                {
                    var it = items[i];
                    float ix = r.x + i / rows * colW, iy = itemsY + i % rows * itemH;
                    bool have = turns.AlreadyOwns(active, i), afford = !have && st.chips >= it.price;
                    string owned = st.items[i] > 0 ? $"  <color=#9FFF9F>({(it.ManyUses ? "zostało użyć" : "macie")}: {st.items[i]})</color>" : "";
                    GUI.Label(new Rect(ix + 30 * s, iy, colW - 230 * s, 36 * s), $"<b>{i + 1}. {it.name}</b>  <color=#FFD24A>{it.price} żetonów</color>{owned}", label);
                    GUI.Label(new Rect(ix + 30 * s, iy + 36 * s, colW - 230 * s, 72 * s), $"<color=#BBBBBB>{it.FullDescription}</color>", new GUIStyle(small) { wordWrap = true, fontSize = Mathf.RoundToInt(17 * s) });
                    if (BigButton(new Rect(ix + colW - 180 * s, iy + 16 * s, 160 * s, 60 * s), have ? "MACIE" : afford ? "KUP" : "ZA MAŁO", afford ? new Color(0.2f, 0.62f, 0.3f) : new Color(0.3f, 0.3f, 0.3f), 24) && afford)
                        turns.BuyItem(i);
                }
                if (BigButton(new Rect(r.center.x - 200 * s, r.yMax - 84 * s, 400 * s, 64 * s), "WYJDŹ ZE SKLEPU (Spacja)", new Color(0.3f, 0.3f, 0.36f), 24))
                    turns.LeaveShop();
            }

            // Casino offer
            if (turns.Phase == TurnPhase.CasinoOffer)
            {
                var r = CenterPanel(760, 250);
                var casinoColor = new Color(0.83f, 0.63f, 0.09f);
                Swatch(new Rect(r.x, r.y, r.width, 16 * s), casinoColor);
                GUI.Label(new Rect(r.x, r.y + 26 * s, r.width, 90 * s), "<color=#D4A017>KASYNO</color>", new GUIStyle(big) { fontSize = Mathf.RoundToInt(60 * s) });
                GUI.Label(new Rect(r.x, r.y + 112 * s, r.width, 40 * s),
                    $"<color=#{Hex(team.color)}>{team.name}</color>: wchodzicie? Ruch kończy się tutaj. (macie {turns.Teams[active].chips} żetonów)", center);
                GUI.Label(new Rect(r.x, r.yMax - 56 * s, r.width, 36 * s), "<b>T / Enter</b> — wchodzimy     <b>N / Esc</b> — idziemy dalej", center);
            }

            // Casino game choice
            if (turns.Phase == TurnPhase.CasinoGame)
            {
                var r = CenterPanel(1000, 300);
                Swatch(new Rect(r.x, r.y, r.width, 16 * s), new Color(0.83f, 0.63f, 0.09f));
                GUI.Label(new Rect(r.x, r.y + 24 * s, r.width, 70 * s), "<color=#D4A017>KASYNO</color>", new GUIStyle(big) { fontSize = Mathf.RoundToInt(52 * s) });
                GUI.Label(new Rect(r.x, r.y + 96 * s, r.width, 36 * s), $"<color=#{Hex(team.color)}>{team.name}</color>: w co gracie? (kliknij, cyfra albo telefon)", center);
                int k = turns.CasinoGames.Count;
                float bw = 290 * s, gap = 20 * s;
                float bx = r.center.x - (k * bw + (k - 1) * gap) * 0.5f;
                for (int i = 0; i < k; i++)
                    if (BigButton(new Rect(bx + i * (bw + gap), r.y + 150 * s, bw, 110 * s), $"{i + 1}. {turns.CasinoGames[i].name}", turns.CasinoGames[i].UnityColor, 32))
                    {
                        turns.ChooseCasinoGame(i);
                        break;
                    }
            }

            // "?" tile: the opposing team picks
            if (turns.Phase == TurnPhase.MysteryChoice)
            {
                var chooser = cfg.teams[turns.MysteryChooser];
                int n = turns.MysteryOptions.Count, cols = Mathf.Min(3, n), rows = (n + cols - 1) / cols;
                var r = CenterPanel(980, 150 + rows * 96);
                Swatch(new Rect(r.x, r.y, r.width, 16 * s), chooser.color);
                GUI.Label(new Rect(r.x, r.y + 24 * s, r.width, 40 * s), $"<color=#{Hex(team.color)}>{team.name}</color> trafia na pole <b>?</b>", center);
                GUI.Label(new Rect(r.x, r.y + 64 * s, r.width, 50 * s), $"<b>Kategorię wybiera <color=#{Hex(chooser.color)}>{chooser.name}</color></b> (na telefonie)", center);
                float gap = 16 * s, bw = (r.width - gap * (cols + 1)) / cols, bh = 80 * s;
                for (int i = 0; i < n; i++)
                {
                    var c = turns.MysteryOptions[i];
                    var br = new Rect(r.x + gap + i % cols * (bw + gap), r.y + 130 * s + i / cols * (bh + gap), bw, bh);
                    if (BigButton(br, $"{i + 1}. {c.name}", c.UnityColor, 28)) { turns.ChooseMysteryCategory(i); break; }
                }
            }

            // Landed tile
            bool landedPhase = turns.Phase is TurnPhase.Landed or TurnPhase.Timing or TurnPhase.Scoring or TurnPhase.Settled;
            if (turns.Phase == TurnPhase.Challenge && turns.LandedCategory != null)
                DrawChallenge(team, turns.LandedCategory);
            else if (turns.Phase == TurnPhase.PointsEntry && turns.LandedCategory != null)
                DrawPointsEntry(team, turns.LandedCategory);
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
                    footer = $"{Gain(turns.Teams[active].lastGain)} żetonów   ·   {NextTeamHint()}";
                else if (turns.LandedNeedsResult)
                    footer = $"Mistrz gry: ile poprawnych odpowiedzi? <b>0–{cfg.maxCorrectAnswersPlaceholder}</b>  (×{cfg.chipsPerCorrectAnswer} żetonów)";
                else if (c.Kind == TileKind.Gambling)
                    footer = "Ruletka powstanie w Etapie 6   ·   Spacja — dalej";
                else
                    footer = "Spacja — dalej";
                GUI.Label(new Rect(r.x, r.yMax - 56 * s, r.width, 40 * s), footer, center);
            }

            // Category swap item, above the panel of the landed category
            int swap = turns.UsableSwapItem;
            if (swap >= 0)
            {
                string key = turns.Phase == TurnPhase.PointsEntry ? "" : " (X)";
                var sr = new Rect(Screen.width * 0.5f - 330 * s, panelTop - 78 * s, 660 * s, 64 * s);
                if (BigButton(sr, $"{cfg.shopItems[swap].name.ToUpper()}{key} — inna losowa kategoria  ·  macie: {turns.Teams[active].items[swap]}", new Color(0.18f, 0.45f, 0.75f), 24))
                    turns.UseItem(swap, active);
            }

            // Common category choice
            if (turns.Phase == TurnPhase.CommonChoice && turns.CommonChooser >= 0)
            {
                var chooser = cfg.teams[turns.CommonChooser];
                int n = turns.CommonOptions.Count;
                float bw = 360 * s, bh = 150 * s, gap = 40 * s;
                float pw = Mathf.Max(860 * s, n * bw + (n + 1) * gap);
                var r = new Rect((Screen.width - pw) * 0.5f, Screen.height * 0.5f - 190 * s, pw, 380 * s);
                Swatch(r, new Color(0, 0, 0, 0.85f));
                Swatch(new Rect(r.x, r.y, r.width, 16 * s), chooser.color);
                GUI.Label(new Rect(r.x, r.y + 28 * s, r.width, 50 * s), $"KONIEC RUNDY {turns.Round}", new GUIStyle(title) { alignment = TextAnchor.MiddleCenter });
                GUI.Label(new Rect(r.x, r.y + 82 * s, r.width, 40 * s),
                    $"Kategorię wspólną wybiera <b><color=#{Hex(chooser.color)}>{chooser.name}</color></b> (najmniej żetonów)", center);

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
            if (turns.IsKtoWiecej)
                DrawKtoWiecej(turns.CommonCategory);
            else if (turns.CommonAward != null)
                DrawCommonAward(turns.CommonCategory, turns.CommonAward);
            else if (turns.IsCommonPoints)
                DrawCommonPoints(turns.CommonCategory);
            else if (turns.CommonItems != null)
                DrawCommonItems(turns.CommonCategory, turns.CommonItems);
            else if (turns.Phase == TurnPhase.CommonRound && turns.CommonCategory != null)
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
            var r = CenterPanel(900, topicCount > 0 ? 206 + rows * 66 + 50 : 370);
            Swatch(new Rect(r.x, r.y, r.width, 16 * s), c.UnityColor);
            GUI.Label(new Rect(r.x, r.y + 22 * s, r.width, 36 * s), LandedIntro(team), center);
            GUI.Label(new Rect(r.x, r.y + 54 * s, r.width, 80 * s), $"<color=#{Hex(c.UnityColor)}>{c.name.ToUpper()}</color>" + (turns.InEnglish ? $"  <color=#FFD24A><size={Mathf.RoundToInt(34 * s)}>PO ANGIELSKU!</size></color>" : ""), new GUIStyle(big) { fontSize = Mathf.RoundToInt(56 * s) });

            bool films = turns.DrawnFilms.Count > 0;
            bool hitster = c.id == turns.Config.hitsterCategoryId;
            string info = films && turns.Phase == TurnPhase.Settled ? $"Filmy: <b><color=#FFD24A>{string.Join("  ·  ", turns.DrawnFilms)}</color></b>"
                : films ? $"Filmy puszcza <color=#{Hex(turns.Config.teams[turns.FilmHost].color)}><b>{turns.Config.teams[turns.FilmHost].name}</b></color> — tytuły są na ich telefonie"
                : hitster ? $"Połóżcie {turns.Config.hitsterStartCards} kart Hitstera według dat, a potem dołóżcie piosenki: {rule.maxAnswers}"
                : turns.Words == WordSource.Drawn ? "Hasła losuje gra — widać je na telefonie drużyny"
                : turns.Words == WordSource.Choosing ? ""
                : !string.IsNullOrEmpty(rule.cardSource) ? $"Karta {rule.cardSource} – {c.name}"
                : turns.ChosenTopic != null ? $"Kategoria pytań: <b><color=#FFD24A>{turns.ChosenTopic}</color></b>" : "";
            GUI.Label(new Rect(r.x, r.y + 132 * s, r.width, 34 * s), info, center);
            string timeInfo = rule.timeSeconds > 0 ? $"   ·   {rule.timeSeconds} s" : "";
            string unit = films ? "film" : hitster ? "piosenkę" : string.IsNullOrEmpty(rule.cardSource) ? "odpowiedź" : "hasło";
            GUI.Label(new Rect(r.x, r.y + 166 * s, r.width, 30 * s),
                turns.Words == WordSource.Choosing ? $"Hasła: {rule.maxAnswers}{timeInfo}   ·   za hasła z karty jest więcej punktów"
                    : $"{turns.PointsPerAnswer} pkt za {unit}   ·   max {turns.PointsPerAnswer * rule.maxAnswers} pkt ({rule.maxAnswers}){timeInfo}",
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

                case TurnPhase.Landed when turns.Words == WordSource.Choosing:
                    GUI.Label(new Rect(r.x, area.y - 6 * s, r.width, 34 * s), $"<color=#{Hex(team.color)}>{team.name}</color> wybiera hasła (telefon, kliknij albo cyfra)", center);
                    if (BigButton(new Rect(r.center.x - 370 * s, area.y + 40 * s, 360 * s, 80 * s), $"1. Losowane hasła\n<size={Mathf.RoundToInt(20 * s)}>{turns.Config.drawnWordsPoints} pkt za hasło</size>", new Color(0.5f, 0.25f, 0.7f), 28)) turns.ChooseWordSource(true);
                    if (BigButton(new Rect(r.center.x + 10 * s, area.y + 40 * s, 360 * s, 80 * s), $"2. Karta {rule.cardSource}\n<size={Mathf.RoundToInt(20 * s)}>{rule.pointsPerAnswer} pkt za hasło</size>", new Color(0.22f, 0.3f, 0.45f), 28)) turns.ChooseWordSource(false);
                    break;

                case TurnPhase.Landed when turns.Words == WordSource.Drawn:
                    bool shown = turns.WordsDevice.Length > 0;
                    GUI.Label(new Rect(r.x, area.y - 6 * s, r.width, 36 * s), shown
                        ? "Hasła są już na telefonie. Czas ruszy po <b>START</b> (telefon albo Spacja)"
                        : "Osoba, która tłumaczy, klika na telefonie <b>Tłumaczę ja, pokaż tutaj</b>", center);
                    if (shown && BigButton(new Rect(r.center.x - 370 * s, area.y + 44 * s, 360 * s, 70 * s), "START", turns.EnglishLock > 0 ? new Color(0.3f, 0.3f, 0.33f) : new Color(0.2f, 0.65f, 0.3f), 32)) turns.StartTimer();
                    if (BigButton(new Rect(shown ? r.center.x + 10 * s : r.center.x - 180 * s, area.y + 44 * s, 360 * s, 70 * s), $"2. Jednak karta {rule.cardSource}", new Color(0.3f, 0.3f, 0.3f), 22)) turns.ChooseWordSource(false);
                    break;

                case TurnPhase.Landed:
                    var btn = new Rect(r.center.x - 130 * s, area.y + 4 * s, 260 * s, 70 * s);
                    if (BigButton(btn, "START", turns.EnglishLock > 0 ? new Color(0.3f, 0.3f, 0.33f) : new Color(0.2f, 0.65f, 0.3f))) turns.StartTimer();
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
                    GUI.Label(new Rect(r.x + 20 * s, area.y - 8 * s, r.width - 40 * s, 58 * s), rule.timeSeconds > 0
                        ? "<b>Czas minął!</b>\nIle punktów dostaje drużyna? (kliknij albo cyfra = liczba haseł)"
                        : films ? $"<b><color=#{Hex(team.color)}>{team.name}</color>: podajcie minutę i sekundę, a potem tytuł.</b>\nIle filmów zgadli? (kliknij albo cyfra)"
                        : hitster ? "<b>Karty i piosenki obsługujecie sami.</b>\nIle piosenek drużyna ułożyła dobrze? (kliknij albo cyfra)"
                        : "<b>MG czyta pytania.</b>\nIle punktów dostaje drużyna? (kliknij albo cyfra = liczba poprawnych)",
                        new GUIStyle(center) { wordWrap = true });
                    int n = rule.maxAnswers + 1;
                    float bw = Mathf.Min(86 * s, (r.width - 40 * s) / n - 6 * s), bh = 70 * s;
                    float bx = r.center.x - (n * (bw + 6 * s) - 6 * s) * 0.5f;
                    for (int i = 0; i < n; i++)
                    {
                        var br = new Rect(bx + i * (bw + 6 * s), area.y + 56 * s, bw, bh);
                        if (BigButton(br, $"{i * turns.PointsPerAnswer}\n<size={Mathf.RoundToInt(16 * s)}>pkt ({i})</size>", new Color(0.25f, 0.25f, 0.3f), 30))
                            turns.SubmitCategoryResult(i);
                    }
                    break;

                case TurnPhase.Settled:
                    GUI.Label(new Rect(r.x, area.y + 10 * s, r.width, 50 * s), $"{Gain(turns.Teams[turns.ActiveTeam].lastGain)} pkt", new GUIStyle(big) { fontSize = Mathf.RoundToInt(44 * s) });
                    GUI.Label(new Rect(r.x, area.y + 66 * s, r.width, 30 * s), NextTeamHint(), center);
                    break;
            }
        }

        string commonPointsInput = "";

        void DrawCommonPoints(CategoryDef c)
        {
            float s = scale;
            var cfg = turns.Config;
            var r = new Rect(Screen.width * 0.5f - 520 * s, Screen.height * 0.5f - 210 * s, 1040 * s, 420 * s);
            Swatch(r, new Color(0, 0, 0, 0.88f));
            Swatch(new Rect(r.x, r.y, r.width, 16 * s), c.UnityColor);
            GUI.Label(new Rect(r.x, r.y + 24 * s, r.width, 70 * s), $"<color=#FFFFFF>{c.name.ToUpper()}</color>", new GUIStyle(big) { fontSize = Mathf.RoundToInt(56 * s) });
            GUI.Label(new Rect(r.x, r.y + 96 * s, r.width, 30 * s), "1–3 rundy przy stole, obstawiając swoje punkty   ·   wybierz drużynę i wpisz zysk albo stratę (z minusem)",
                new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });

            float y = r.y + 140 * s;
            int n = turns.TurnOrder.Count;
            float bw = 220 * s, gap = 14 * s;
            float bx = r.center.x - (n * bw + (n - 1) * gap) * 0.5f;
            for (int i = 0; i < n; i++)
            {
                int t = turns.TurnOrder[i];
                var td = cfg.teams[t];
                var br = new Rect(bx + i * (bw + gap), y, bw, 56 * s);
                if (t == turns.CommonPointsTeam) Swatch(new Rect(br.x - 4 * s, br.y - 4 * s, br.width + 8 * s, br.height + 8 * s), Color.white);
                if (BigButton(br, td.name, td.color * 0.8f, 22)) turns.SelectCommonPointsTeam(t);
                int got = turns.Teams[t].lastGain;
                GUI.Label(new Rect(br.x, br.yMax + 4 * s, br.width, 26 * s), (got != 0 ? Gain(got) + "   ·   " : "") + $"ma {turns.Teams[t].chips}", new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });
            }

            float fy = y + 104 * s;
            if (turns.CommonPointsTeam >= 0)
            {
                bool enter = Event.current.type == EventType.KeyDown && (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter);
                GUI.SetNextControlName("commonPoints");
                var field = new GUIStyle(GUI.skin.textField) { fontSize = Mathf.RoundToInt(36 * s), alignment = TextAnchor.MiddleCenter };
                string typed = GUI.TextField(new Rect(r.center.x - 300 * s, fy, 240 * s, 64 * s), commonPointsInput, 6, field);
                var sb = new System.Text.StringBuilder();
                foreach (char ch in typed) if (char.IsDigit(ch) || (ch == '-' && sb.Length == 0)) sb.Append(ch);
                commonPointsInput = sb.ToString();
                GUI.FocusControl("commonPoints");
                bool valid = int.TryParse(commonPointsInput, out int delta);
                if ((BigButton(new Rect(r.center.x - 40 * s, fy, 340 * s, 64 * s), "ZATWIERDŹ (Enter)", valid ? new Color(0.2f, 0.65f, 0.3f) : new Color(0.3f, 0.3f, 0.3f), 24) || enter) && valid)
                {
                    turns.SubmitCommonPoints(delta);
                    commonPointsInput = "";
                }
            }
            else GUI.Label(new Rect(r.x, fy, r.width, 64 * s), "Kliknij drużynę, która grała", center);

            if (BigButton(new Rect(r.center.x - 170 * s, r.yMax - 84 * s, 340 * s, 60 * s), "ZAKOŃCZ RUNDĘ", new Color(0.35f, 0.35f, 0.45f), 22))
                turns.FinishCommonRound();
        }

        static string Gain(int v) => v >= 0 ? $"<color=#7CFC7C>+{v}</color>" : $"<color=#FF6B6B>{v}</color>";

        void DrawCommonItems(CategoryDef c, CommonItemsRule rule)
        {
            float s = scale;
            var cfg = turns.Config;
            var r = new Rect(Screen.width * 0.5f - 520 * s, Screen.height * 0.5f - 200 * s, 1040 * s, 400 * s);
            Swatch(r, new Color(0, 0, 0, 0.88f));
            Swatch(new Rect(r.x, r.y, r.width, 16 * s), c.UnityColor);
            GUI.Label(new Rect(r.x, r.y + 24 * s, r.width, 70 * s), $"<color=#{Hex(Color.Lerp(c.UnityColor, Color.white, 0.3f))}>{c.name.ToUpper()}</color>", new GUIStyle(big) { fontSize = Mathf.RoundToInt(56 * s) });
            GUI.Label(new Rect(r.x, r.y + 96 * s, r.width, 30 * s),
                $"Karty z Hitstera: {rule.items}   ·   {rule.pointsPerItem} pkt za piosenkę dla drużyny, która pierwsza zgadnie tytuł",
                new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });

            float y = r.y + 146 * s;
            int n = turns.TurnOrder.Count;
            if (turns.ItemsDone)
            {
                var sb = new System.Text.StringBuilder();
                foreach (int t in turns.TurnOrder)
                    if (turns.Teams[t].lastGain > 0) sb.Append($"<color=#{Hex(cfg.teams[t].color)}>{cfg.teams[t].name}</color> {Gain(turns.Teams[t].lastGain)}     ");
                GUI.Label(new Rect(r.x, y + 10 * s, r.width, 60 * s), sb.Length > 0 ? sb.ToString() : "Nikt nie zdobył punktów", new GUIStyle(title) { alignment = TextAnchor.MiddleCenter });
                GUI.Label(new Rect(r.x, y + 110 * s, r.width, 34 * s), "Spacja / Enter — następna runda", center);
                return;
            }

            GUI.Label(new Rect(r.x, y, r.width, 34 * s), $"<b>{rule.itemName} {turns.ItemIndex + 1}/{rule.items}</b> — zeskanuj kartę. Kto pierwszy zgadł tytuł? (kliknij albo 1–2, 0 = nikt)", center);
            float bw = 200 * s, gap = 12 * s;
            float bx = r.center.x - ((n + 1) * bw + n * gap) * 0.5f;
            for (int i = 0; i < n; i++)
            {
                int t = turns.TurnOrder[i];
                var td = cfg.teams[t];
                var br = new Rect(bx + i * (bw + gap), y + 44 * s, bw, 70 * s);
                if (BigButton(br, $"{i + 1}. {td.name}", td.color * 0.8f, 22)) turns.SubmitItemWinner(t);
                int got = turns.Teams[t].lastGain;
                if (got > 0) GUI.Label(new Rect(br.x, br.yMax + 4 * s, br.width, 28 * s), Gain(got), new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });
            }
            if (BigButton(new Rect(bx + n * (bw + gap), y + 44 * s, bw, 70 * s), "0. NIKT", new Color(0.3f, 0.3f, 0.3f), 22)) turns.SubmitItemWinner(-1);
        }

        void DrawCommonAward(CategoryDef c, CommonAwardRule rule)
        {
            float s = scale;
            var cfg = turns.Config;
            var r = new Rect(Screen.width * 0.5f - 520 * s, Screen.height * 0.5f - 200 * s, 1040 * s, 400 * s);
            Swatch(r, new Color(0, 0, 0, 0.88f));
            Swatch(new Rect(r.x, r.y, r.width, 16 * s), c.UnityColor);
            GUI.Label(new Rect(r.x, r.y + 24 * s, r.width, 70 * s), $"<color=#{Hex(Color.Lerp(c.UnityColor, Color.white, 0.3f))}>{c.name.ToUpper()}</color>", new GUIStyle(big) { fontSize = Mathf.RoundToInt(56 * s) });
            GUI.Label(new Rect(r.x, r.y + 96 * s, r.width, 30 * s),
                rule.SingleShot ? $"Prowadzi MG   ·   {rule.MaxPoints} pkt dla wybranej drużyny"
                    : $"Prowadzi MG   ·   {rule.pointsPerAnswer} pkt za odpowiedź   ·   max {rule.MaxPoints} pkt   ·   wygrana drużyna bierze wszystkie punkty rundy",
                new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });

            float y = r.y + 146 * s;
            int n = turns.TurnOrder.Count;
            if (turns.NeedsFloorTopic)
            {
                var chooser = cfg.teams[turns.CommonChooser];
                GUI.Label(new Rect(r.x, y, r.width, 30 * s), $"<color=#{Hex(chooser.color)}>{chooser.name}</color> wybiera kategorię (kliknij, cyfra albo telefon)", center);
                int k = turns.FloorOptions.Count;
                float fw = 300 * s, fg = 20 * s;
                float fx = r.center.x - (k * fw + (k - 1) * fg) * 0.5f;
                for (int i = 0; i < k; i++)
                    if (BigButton(new Rect(fx + i * (fw + fg), y + 44 * s, fw, 90 * s), $"{i + 1}. {turns.FloorOptions[i]}", c.UnityColor * 0.8f, 30))
                        turns.ChooseFloorTopic(i);
                return;
            }
            if (turns.IsFloor && turns.FloorTopic != null)
            {
                GUI.Label(new Rect(r.x, r.y + 118 * s, r.width, 30 * s), $"Kategoria: <b><color=#FFD24A>{turns.FloorTopic}</color></b>", center);
                y += 10 * s;
            }
            if (turns.AwardDone)
            {
                string result = turns.AwardTeam >= 0
                    ? $"<color=#{Hex(cfg.teams[turns.AwardTeam].color)}>{cfg.teams[turns.AwardTeam].name}</color> {Gain(turns.Teams[turns.AwardTeam].lastGain)}"
                    : "Nikt nie dostaje punktów";
                GUI.Label(new Rect(r.x, y + 20 * s, r.width, 70 * s), result, new GUIStyle(big) { fontSize = Mathf.RoundToInt(48 * s) });
                GUI.Label(new Rect(r.x, y + 110 * s, r.width, 34 * s), "Spacja / Enter — następna runda", center);
                return;
            }

            GUI.Label(new Rect(r.x, y, r.width, 30 * s), rule.SingleShot ? $"Która drużyna dostaje {rule.MaxPoints} pkt? (kliknij albo 1–2, 0 = nikt)" : "Która drużyna wygrała? (kliknij albo 1–2)", center);
            int slots = rule.SingleShot ? n + 1 : n;
            float bw = (slots > 4 ? 190 : 220) * s, gap = 14 * s;
            float bx = r.center.x - (slots * bw + (slots - 1) * gap) * 0.5f;
            for (int i = 0; i < n; i++)
            {
                int t = turns.TurnOrder[i];
                var td = cfg.teams[t];
                var br = new Rect(bx + i * (bw + gap), y + 36 * s, bw, 56 * s);
                if (t == turns.AwardTeam) Swatch(new Rect(br.x - 4 * s, br.y - 4 * s, br.width + 8 * s, br.height + 8 * s), Color.white);
                if (BigButton(br, $"{i + 1}. {td.name}", td.color * 0.8f, 22)) turns.SelectAwardTeam(t);
            }

            if (rule.SingleShot)
            {
                if (BigButton(new Rect(bx + n * (bw + gap), y + 36 * s, bw, 56 * s), "0. NIKT", new Color(0.3f, 0.3f, 0.3f), 22)) turns.SkipAward();
                return;
            }
            if (turns.AwardTeam < 0) return;
            GUI.Label(new Rect(r.x, y + 108 * s, r.width, 30 * s), "Ile punktów dostaje? (kliknij albo cyfra = liczba poprawnych odpowiedzi)", center);
            int m = rule.maxAnswers + 1;
            float pw = Mathf.Min(120 * s, (r.width - 60 * s) / m - 10 * s);
            float px = r.center.x - (m * (pw + 10 * s) - 10 * s) * 0.5f;
            for (int i = 0; i < m; i++)
            {
                var br = new Rect(px + i * (pw + 10 * s), y + 144 * s, pw, 64 * s);
                if (BigButton(br, $"{i * rule.pointsPerAnswer}\n<size={Mathf.RoundToInt(15 * s)}>pkt ({i})</size>", new Color(0.25f, 0.25f, 0.3f), 28))
                    turns.SubmitAward(i);
            }
        }

        void DrawKtoWiecej(CategoryDef c)
        {
            float s = scale;
            var cfg = turns.Config;
            var r = new Rect(Screen.width * 0.5f - 520 * s, Screen.height * 0.5f - 230 * s, 1040 * s, 460 * s);
            Swatch(r, new Color(0, 0, 0, 0.88f));
            Swatch(new Rect(r.x, r.y, r.width, 16 * s), c.UnityColor);
            GUI.Label(new Rect(r.x, r.y + 24 * s, r.width, 50 * s), $"<color=#{Hex(c.UnityColor)}>{c.name.ToUpper()}</color>", new GUIStyle(big) { fontSize = Mathf.RoundToInt(44 * s) });
            GUI.Label(new Rect(r.x, r.y + 78 * s, r.width, 30 * s), "Kategoria:", new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });
            GUI.Label(new Rect(r.x, r.y + 104 * s, r.width, 70 * s), $"<b>{turns.KwTopic}</b>", new GUIStyle(big) { fontSize = Mathf.RoundToInt(Mathf.Min(54f, 1650f / Mathf.Max(1, turns.KwTopic.Length)) * s) });
            GUI.Label(new Rect(r.x, r.y + 176 * s, r.width, 28 * s),
                $"Licytacja przy stole   ·   {cfg.ktoWiecejSeconds} s   ·   wykonane: +{cfg.ktoWiecejPoints}, niewykonane: −{cfg.ktoWiecejPoints}",
                new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });

            float y = r.y + 222 * s;
            var stage = turns.KwStage;
            var kwTeam = turns.KwTeam >= 0 ? cfg.teams[turns.KwTeam] : null;

            if (stage is KtoWiecejStage.PickTeam or KtoWiecejStage.Ready)
            {
                GUI.Label(new Rect(r.x, y, r.width, 30 * s), "Która drużyna wymienia? (kliknij albo 1–2)", center);
                int n = turns.TurnOrder.Count;
                float bw = 220 * s, gap = 14 * s;
                float bx = r.center.x - (n * bw + (n - 1) * gap) * 0.5f;
                for (int i = 0; i < n; i++)
                {
                    int t = turns.TurnOrder[i];
                    var td = cfg.teams[t];
                    var br = new Rect(bx + i * (bw + gap), y + 38 * s, bw, 60 * s);
                    if (t == turns.KwTeam) Swatch(new Rect(br.x - 4 * s, br.y - 4 * s, br.width + 8 * s, br.height + 8 * s), Color.white);
                    if (BigButton(br, $"{i + 1}. {td.name}", td.color * 0.8f, 22)) turns.SelectKtoWiecejTeam(t);
                }
                if (stage == KtoWiecejStage.Ready)
                {
                    var start = new Rect(r.center.x - 150 * s, y + 116 * s, 300 * s, 64 * s);
                    if (BigButton(start, "START (Spacja)", new Color(0.2f, 0.65f, 0.3f), 26)) turns.StartKtoWiecejTimer();
                }
            }
            else if (stage == KtoWiecejStage.Timing)
            {
                float left = turns.KwTimeLeft;
                int secs = Mathf.CeilToInt(left);
                GUI.Label(new Rect(r.x, y - 4 * s, r.width, 34 * s), $"Wymienia: <b><color=#{Hex(kwTeam.color)}>{kwTeam.name}</color></b>", center);
                GUI.Label(new Rect(r.x, y + 30 * s, r.width, 100 * s), $"<color={(left <= 10f ? "#FF5A5A" : "#FFFFFF")}>{secs / 60}:{secs % 60:00}</color>", new GUIStyle(big) { fontSize = Mathf.RoundToInt(84 * s) });
                Swatch(new Rect(r.x + 60 * s, y + 140 * s, r.width - 120 * s, 8 * s), new Color(1, 1, 1, 0.15f));
                Swatch(new Rect(r.x + 60 * s, y + 140 * s, (r.width - 120 * s) * left / Mathf.Max(1, cfg.ktoWiecejSeconds), 8 * s), c.UnityColor);
                GUI.Label(new Rect(r.x, y + 156 * s, r.width, 26 * s), "Enter — zakończ wcześniej", new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });
            }
            else if (stage == KtoWiecejStage.Result)
            {
                GUI.Label(new Rect(r.x, y, r.width, 34 * s), $"Czy <b><color=#{Hex(kwTeam.color)}>{kwTeam.name}</color></b> wykonali zadanie?", center);
                float bw = 320 * s, gap = 30 * s;
                if (BigButton(new Rect(r.center.x - bw - gap * 0.5f, y + 50 * s, bw, 70 * s), $"WYKONALI +{cfg.ktoWiecejPoints} (T)", new Color(0.2f, 0.65f, 0.3f), 24)) turns.ResolveKtoWiecej(true);
                if (BigButton(new Rect(r.center.x + gap * 0.5f, y + 50 * s, bw, 70 * s), $"NIE −{cfg.ktoWiecejPoints} (N)", new Color(0.75f, 0.2f, 0.2f), 24)) turns.ResolveKtoWiecej(false);
            }
            else
            {
                GUI.Label(new Rect(r.x, y + 10 * s, r.width, 70 * s), $"<color=#{Hex(kwTeam.color)}>{kwTeam.name}</color> {Gain(turns.Teams[turns.KwTeam].lastGain)}", new GUIStyle(big) { fontSize = Mathf.RoundToInt(48 * s) });
                GUI.Label(new Rect(r.x, y + 100 * s, r.width, 34 * s), "Spacja / Enter — następna runda", center);
            }
        }

        void DrawChallenge(TeamDef team, CategoryDef c)
        {
            float s = scale;
            int pts = turns.Config.challengePoints;
            var r = CenterPanel(1000, 340);
            Swatch(new Rect(r.x, r.y, r.width, 16 * s), c.UnityColor);
            GUI.Label(new Rect(r.x, r.y + 22 * s, r.width, 36 * s), LandedIntro(team), center);
            GUI.Label(new Rect(r.x, r.y + 52 * s, r.width, 70 * s), $"<color=#{Hex(Color.Lerp(c.UnityColor, Color.white, 0.35f))}>{c.name.ToUpper()}</color>", new GUIStyle(big) { fontSize = Mathf.RoundToInt(52 * s) });
            GUI.Label(new Rect(r.x + 30 * s, r.y + 124 * s, r.width - 60 * s, 70 * s), $"<b>{turns.CurrentChallenge}</b>",
                new GUIStyle(title) { alignment = TextAnchor.MiddleCenter, wordWrap = true });
            string swaps = turns.ChallengeSwaps > 0 ? $"   ·   wymiany: {turns.ChallengeSwaps}" : "";
            GUI.Label(new Rect(r.x, r.y + 196 * s, r.width, 28 * s), $"Podołali: +{pts}   ·   Nie podołali: −{pts}   ·   Wymiana = kieliszek{swaps}",
                new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });

            float y = r.y + 240 * s, bw = 290 * s, gap = 20 * s;
            float bx = r.center.x - (3 * bw + 2 * gap) * 0.5f;
            if (BigButton(new Rect(bx, y, bw, 64 * s), $"PODOŁALI +{pts} (T)", new Color(0.2f, 0.65f, 0.3f), 22)) turns.ResolveChallenge(true);
            if (BigButton(new Rect(bx + bw + gap, y, bw, 64 * s), $"NIE −{pts} (N)", new Color(0.75f, 0.2f, 0.2f), 22)) turns.ResolveChallenge(false);
            if (BigButton(new Rect(bx + 2 * (bw + gap), y, bw, 64 * s), "WYMIEŃ – KIELISZEK (R)", new Color(0.55f, 0.45f, 0.15f), 22)) turns.SwapChallenge();
        }

        string pointsInput = "";
        bool pointsInputFresh;

        // Host types points won or lost; minus subtracts
        void DrawPointsEntry(TeamDef team, CategoryDef c)
        {
            float s = scale;
            if (!pointsInputFresh) { pointsInput = ""; pointsInputFresh = true; }
            var r = CenterPanel(900, 320);
            Swatch(new Rect(r.x, r.y, r.width, 16 * s), c.UnityColor);
            GUI.Label(new Rect(r.x, r.y + 22 * s, r.width, 36 * s), LandedIntro(team), center);
            GUI.Label(new Rect(r.x, r.y + 54 * s, r.width, 80 * s), $"<color=#FFFFFF>{c.name.ToUpper()}</color>", new GUIStyle(big) { fontSize = Mathf.RoundToInt(56 * s) });
            GUI.Label(new Rect(r.x, r.y + 134 * s, r.width, 34 * s),
                $"Ile punktów zyskuje (lub traci, z minusem) <color=#{Hex(team.color)}>{team.name}</color>? Ma teraz {turns.Teams[turns.ActiveTeam].chips}.", center);

            bool enter = Event.current.type == EventType.KeyDown && (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter);
            float y = r.y + 190 * s;
            GUI.SetNextControlName("pointsDelta");
            var field = new GUIStyle(GUI.skin.textField) { fontSize = Mathf.RoundToInt(36 * s), alignment = TextAnchor.MiddleCenter };
            string typed = GUI.TextField(new Rect(r.center.x - 300 * s, y, 240 * s, 64 * s), pointsInput, 6, field);
            var sb = new System.Text.StringBuilder();
            foreach (char ch in typed) if (char.IsDigit(ch) || (ch == '-' && sb.Length == 0)) sb.Append(ch);
            pointsInput = sb.ToString();
            GUI.FocusControl("pointsDelta");

            bool valid = int.TryParse(pointsInput, out int delta);
            var ok = new Rect(r.center.x - 40 * s, y, 340 * s, 64 * s);
            if ((BigButton(ok, "ZATWIERDŹ (Enter)", valid ? new Color(0.2f, 0.65f, 0.3f) : new Color(0.3f, 0.3f, 0.3f), 24) || enter) && valid)
            {
                turns.SubmitPoints(delta);
                pointsInputFresh = false;
            }
            GUI.Label(new Rect(r.x, y + 74 * s, r.width, 28 * s), "np. 30 albo -20", new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });
        }

        string NextTeamHint() => turns.TurnEndsIn > 0 ? $"Następna drużyna za {turns.TurnEndsIn} s   ·   Spacja — od razu" : "Spacja / Enter — następna drużyna";

        string LandedIntro(TeamDef team) =>
            turns.LandedViaItem ? $"<color=#{Hex(team.color)}>{team.name}</color> trafia na pole, ale przez przedmiot gra:"
            : turns.InCasino ? $"<color=#{Hex(team.color)}>{team.name}</color> gra w kasynie o swoje żetony:"
            : turns.LandedViaMystery ? $"<color=#{Hex(team.color)}>{team.name}</color> trafia na pole <b>?</b> — przeciwnicy wybrali:"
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
                int d = turns.Board.Data.Distances(fromTile)[crown.TileId];
                cachedDist = d == int.MaxValue ? -1 : d;
            }
            return cachedDist;
        }

        float panelTop; // top of the last panel drawn

        void DrawTheft(TeamDef team)
        {
            float s = scale;
            var cfg = turns.Config;
            var victim = cfg.teams[turns.TheftVictim];
            string thief = $"<color=#{Hex(team.color)}>{team.name}</color>", robbed = $"<color=#{Hex(victim.color)}>{victim.name}</color>";
            var red = new Color(0.72f, 0.2f, 0.25f);
            var r = CenterPanel(960, 290);
            Swatch(new Rect(r.x, r.y, r.width, 16 * s), red);
            GUI.Label(new Rect(r.x, r.y + 24 * s, r.width, 80 * s), "<color=#FF7A7A>KRADZIEŻ</color>", new GUIStyle(big) { fontSize = Mathf.RoundToInt(54 * s) });
            var hint = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter };

            if (turns.Phase == TurnPhase.TheftJudge)
            {
                GUI.Label(new Rect(r.x, r.y + 104 * s, r.width, 40 * s), $"{thief} kradną: <b>{turns.TheftLoot(turns.TheftItem)}</b>   ·   ofiara: {robbed}", center);
                if (BigButton(new Rect(r.center.x - 370 * s, r.y + 158 * s, 360 * s, 74 * s), "UDANA (T)", new Color(0.2f, 0.62f, 0.3f), 30)) turns.JudgeTheft(true);
                else if (BigButton(new Rect(r.center.x + 10 * s, r.y + 158 * s, 360 * s, 74 * s), "NIEUDANA (N)", red, 30)) turns.JudgeTheft(false);
                GUI.Label(new Rect(r.x, r.y + 244 * s, r.width, 30 * s), "Obie drużyny rzucają kośćmi. Złodzieje muszą wygrać. Wynik klika mistrz gry.", hint);
                return;
            }

            GUI.Label(new Rect(r.x, r.y + 104 * s, r.width, 40 * s), $"{thief} mijają drużynę {robbed}. Kradniecie?", center);
            var usable = new System.Collections.Generic.List<int>();
            for (int i = 0; i < cfg.shopItems.Length; i++) if (turns.CanSteal(i)) usable.Add(i);
            float gap = 14 * s, bw = (r.width - gap * (usable.Count + 2)) / (usable.Count + 1), bx = r.x + gap;
            foreach (int i in usable)
            {
                if (BigButton(new Rect(bx, r.y + 158 * s, bw, 74 * s), $"{i + 1}. {cfg.shopItems[i].name}\n<size={Mathf.RoundToInt(18 * s)}>{turns.TheftLoot(i)}{(cfg.shopItems[i].ManyUses ? $"   ·   zostało użyć: {turns.Teams[turns.ActiveTeam].items[i]}" : "")}</size>", red, 26)) { turns.ChooseTheft(i); return; }
                bx += bw + gap;
            }
            if (BigButton(new Rect(bx, r.y + 158 * s, bw, 74 * s), "Idziemy dalej (N)", new Color(0.3f, 0.3f, 0.36f), 26)) turns.ChooseTheft(-1);
            GUI.Label(new Rect(r.x, r.y + 244 * s, r.width, 30 * s), "Drużyna wybiera na telefonie", hint);
        }

        Rect CenterPanel(float w, float h)
        {
            float s = scale;
            var r = new Rect(Screen.width * 0.5f - w * 0.5f * s, Screen.height - (h + 70f) * s, w * s, h * s);
            Swatch(r, new Color(0, 0, 0, 0.8f));
            panelTop = r.y;
            return r;
        }

        string Instruction() => turns.Phase switch
        {
            TurnPhase.WaitingForRoll => "Spacja — rzuć kostką",
            TurnPhase.Rolling => "Rzut...",
            TurnPhase.Moving => "Ruch pionka...",
            TurnPhase.ChoosingPath => "Rozwidlenie! Wybierz ścieżkę strzałką na klawiaturze",
            TurnPhase.CrownOffer => "Korona! T — kup, N — idź dalej",
            TurnPhase.TheftOffer => "Mijacie przeciwnika! Kradniecie? (telefon)",
            TurnPhase.TheftJudge => "Kradzież! MG decyduje: T — udana, N — nieudana",
            TurnPhase.CasinoOffer => "Kasyno! T — wejdź, N — idź dalej",
            TurnPhase.CasinoGame => "Kasyno! Wybierzcie grę",
            TurnPhase.ShopOffer => "Sklep! T — wejdź, N — idź dalej",
            TurnPhase.Shop => $"W sklepie: 1–{turns.Config.shopItems.Length} lub KUP — zakup, Spacja — wyjście",
            TurnPhase.Landed => turns.NeedsTopic ? "Wybierzcie kategorię pytań"
                : turns.Words == WordSource.Choosing ? "Wybierzcie: losowane hasła czy karta"
                : turns.Words == WordSource.Drawn ? "Przeczytajcie hasła na telefonie i kliknijcie START"
                : turns.ActiveRule != null ? "Weźcie kartę i kliknijcie START"
                : turns.LandedNeedsResult ? "Zagrajcie kategorię, potem MG wpisuje wynik 0–5" : "Spacja — dalej",
            TurnPhase.Timing => "Czas leci!",
            TurnPhase.Scoring => "MG wpisuje wynik",
            TurnPhase.Challenge => "Wyzwanie! T — podołali, N — nie, R — wymiana za kieliszek",
            TurnPhase.MysteryChoice => "Pole ? — kategorię wybiera drużyna przeciwna",
            TurnPhase.PointsEntry => "MG wpisuje, ile punktów drużyna zyskała lub straciła",
            TurnPhase.Settled => NextTeamHint(),
            TurnPhase.CommonChoice => "Wybór kategorii wspólnej — kliknij przycisk albo wybierz na telefonie",
            TurnPhase.CommonRound => "Grają wszystkie drużyny",
            _ => "",
        };

        System.Collections.Generic.List<CategoryDef> boardCategories;
        BoardData boardCategoriesOf; // the settings menu builds a new board

        // Categories that actually appear on tiles (common-only ones are hidden)
        System.Collections.Generic.List<CategoryDef> BoardCategories()
        {
            if (boardCategories != null && boardCategoriesOf == turns.Board.Data) return boardCategories;
            boardCategoriesOf = turns.Board.Data;
            var used = new System.Collections.Generic.HashSet<string>();
            foreach (var t in turns.Board.Data.tiles) used.Add(t.OwnType);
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
