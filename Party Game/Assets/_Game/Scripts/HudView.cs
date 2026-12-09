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
            GUI.Label(new Rect(32 * s, 72 * s, 540 * s, 36 * s), $"Tura: <b><color=#{Hex(team.color)}>{team.name}</color></b>", label);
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
                if (t == active) Swatch(new Rect(px, y - 4 * s, 380 * s, rowH - 2 * s), new Color(1, 1, 1, 0.08f));
                Swatch(new Rect(px + 14 * s, y + 6 * s, 24 * s, 24 * s), td.color);
                string name = t == active ? $"<b>{td.name}</b>" : td.name;
                GUI.Label(new Rect(px + 48 * s, y, 330 * s, 34 * s), name, label);
                string gain = st.lastGain > 0 ? $"  <color=#7CFC7C>+{st.lastGain}</color>" : "";
                GUI.Label(new Rect(px + 48 * s, y + 30 * s, 330 * s, 30 * s),
                    $"<color=#9FD3FF>● {st.chips} żetonów</color>{gain}    <color=#FFD24A>♛ {st.crowns}</color>", small);
                y += rowH;
            }

            // Legend
            var cats = turns.Board.Data.categories;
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
            if ((turns.Phase == TurnPhase.Landed || turns.Phase == TurnPhase.Settled) && turns.LandedCategory != null)
            {
                var c = turns.LandedCategory;
                var r = CenterPanel(700, 240);
                Swatch(new Rect(r.x, r.y, r.width, 16 * s), c.UnityColor);
                GUI.Label(new Rect(r.x, r.y + 24 * s, r.width, 40 * s), $"<color=#{Hex(team.color)}>{team.name}</color> trafia na pole:", center);
                GUI.Label(new Rect(r.x, r.y + 62 * s, r.width, 100 * s), $"<color=#{Hex(c.UnityColor)}>{c.name.ToUpper()}</color>", new GUIStyle(big) { fontSize = Mathf.RoundToInt(64 * s) });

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

            // Notice
            if (!string.IsNullOrEmpty(turns.Notice))
            {
                var r = new Rect(Screen.width * 0.5f - 380 * s, 24 * s, 760 * s, 64 * s);
                Swatch(r, new Color(0.1f, 0.07f, 0f, 0.85f));
                GUI.Label(r, $"<b><color=#FFD24A>{turns.Notice}</color></b>", new GUIStyle(center) { fontSize = Mathf.RoundToInt(28 * s) });
            }

            GUI.Label(new Rect(Screen.width - 1000 * s, Screen.height - 40 * s, 990 * s, 32 * s),
                "<color=#FFFFFFAA>WASD — kamera (Shift szybciej)   ·   Scroll — zoom   ·   F — do pionka   ·   Tab — cała plansza / pionek   ·   +/− — korekta żetonów (MG)</color>", new GUIStyle(small) { alignment = TextAnchor.MiddleRight });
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
            TurnPhase.Landed => turns.LandedNeedsResult ? "Zagrajcie kategorię, potem MG wpisuje wynik 0–5" : "Spacja — dalej",
            TurnPhase.Settled => "Spacja / Enter — następna drużyna",
            _ => "",
        };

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
