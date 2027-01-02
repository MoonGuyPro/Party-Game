using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using UnityEngine;

namespace PartyGame
{
    /// <summary>
    /// LAN server for phone controllers: serves the controller page over HTTP and keeps
    /// a WebSocket per phone. Phones send commands, the game sends each team its state.
    /// </summary>
    public class PhoneServer : MonoBehaviour
    {
        [SerializeField] TurnManager turns;

        public bool Running { get; private set; }
        public string BaseUrl { get; private set; }
        public string Error { get; private set; }
        public bool ShowPanel { get; set; } = true;

        public string TeamUrl(int team) => $"{BaseUrl}/?t={team}";
        public int Connected(int team) { lock (clients) return clients.Count(c => c.team == team); }

        const string WsGuid = "258EAFA5-E914-47DA-95CA-C5AB0DC85B11";
        const float StateInterval = 0.15f;

        class Client
        {
            public TcpClient tcp;
            public NetworkStream stream;
            public int team;
            public string lastSent; // main thread only
            public volatile bool closed;
        }

        readonly List<Client> clients = new();
        readonly ConcurrentQueue<(int team, string msg)> inbox = new();
        TcpListener listener;
        Thread acceptThread;
        byte[] pageBytes;
        volatile byte[] boardBytes;
        readonly ConcurrentDictionary<string, byte[]> iconPngs = new();
        readonly ConcurrentDictionary<string, string> quizPhotos = new(); // token → file
        int boardVersion = -1;
        Texture2D[] qr;
        float nextState;

        void Awake()
        {
            if (turns == null) turns = FindAnyObjectByType<TurnManager>();
        }

        void Start()
        {
            var cfg = turns != null ? turns.Config : null;
            if (cfg == null || !cfg.phonesEnabled) { ShowPanel = false; return; }

            try
            {
                string pagePath = Path.Combine(Application.streamingAssetsPath, "Phone", "index.html");
                pageBytes = File.ReadAllBytes(pagePath);

                listener = new TcpListener(IPAddress.Any, cfg.phonePort);
                listener.Start();
                string host = string.IsNullOrWhiteSpace(cfg.phoneHostOverride) ? FindLanAddress() : cfg.phoneHostOverride.Trim();
                BaseUrl = $"http://{host}:{cfg.phonePort}";
                Running = true;

                acceptThread = new Thread(AcceptLoop) { IsBackground = true, Name = "PhoneServer" };
                acceptThread.Start();
                Debug.Log($"[PhoneServer] Kontrolery: {BaseUrl}");
            }
            catch (Exception e)
            {
                Error = e.Message;
                Debug.LogError("[PhoneServer] " + e);
            }
        }

        void OnDestroy()
        {
            Running = false;
            try { listener?.Stop(); } catch { }
            lock (clients)
            {
                foreach (var c in clients) Close(c);
                clients.Clear();
            }
            if (qr != null) foreach (var t in qr) if (t != null) Destroy(t);
        }

        void Update()
        {
            if (!Running || turns == null) return;
            // Phones draw the board that is actually built (it may follow the Settings menu)
            if (turns.Board != null && turns.Board.Data != null && turns.Board.Version != boardVersion)
            {
                boardVersion = turns.Board.Version;
                boardBytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(turns.Board.Data));
                foreach (var c in turns.Board.Data.categories)
                {
                    var tex = TileIcons.Get(c.id);
                    if (tex != null && !iconPngs.ContainsKey(c.id)) iconPngs[c.id] = tex.EncodeToPNG();
                }
            }
            if (turns.Teams.Count == 0) { inbox.Clear(); return; } // still choosing team count

            while (inbox.TryDequeue(out var m)) Handle(m.team, m.msg);
            if (turns.Quiz == null) quizPhotos.Clear();

            if (Time.unscaledTime < nextState) return;
            nextState = Time.unscaledTime + StateInterval;

            Client[] snapshot;
            lock (clients)
            {
                clients.RemoveAll(c => c.closed);
                snapshot = clients.ToArray();
            }
            if (snapshot.Length == 0) return;

            var cache = new Dictionary<int, string>();
            foreach (var c in snapshot)
            {
                if (c.team < 0 || c.team >= turns.Teams.Count) continue;
                if (!cache.TryGetValue(c.team, out var json)) cache[c.team] = json = BuildState(c.team);
                if (json == c.lastSent) continue;
                c.lastSent = json;
                Send(c, json);
            }
        }

        // Commands from phones (main thread)

        void Handle(int team, string msg)
        {
            if (team < 0 || team >= turns.Teams.Count) return;
            string[] parts = msg.Split(':');
            switch (parts[0])
            {
                case "wordSource":
                    if (parts.Length > 1) turns.ChooseWordSource(parts[1] == "1", team, parts.Length > 2 ? parts[2] : "");
                    break;
                case "filmRedraw":
                    turns.RedrawFilms(team);
                    break;
                case "wordsHere":
                    if (parts.Length > 1) turns.ShowWordsOn(parts[1], team);
                    break;
                case "wordsStart":
                    if (turns.Words == WordSource.Drawn) turns.StartTimer(team);
                    break;
                case "roll":
                    turns.RequestRoll(team);
                    break;
                case "path":
                    if (parts.Length > 1 && int.TryParse(parts[1], out int opt)) turns.ChoosePath(opt, team);
                    break;
                case "quizNext":
                    if (parts.Length > 1 && int.TryParse(parts[1], out int quizStep)) turns.QuizNext(quizStep, team);
                    break;
                case "quizPlace":
                    if (parts.Length > 2 && int.TryParse(parts[1], out int placeStep) && int.TryParse(parts[2], out int slot)) turns.QuizPlace(placeStep, slot, team);
                    break;
                case "floorOk":
                    if (parts.Length > 1 && int.TryParse(parts[1], out int okNumber)) turns.FloorCorrect(okNumber, team);
                    break;
                case "floorPass":
                    if (parts.Length > 1 && int.TryParse(parts[1], out int passNumber)) turns.FloorPass(passNumber, team);
                    break;
                case "floor":
                    if (parts.Length > 1 && int.TryParse(parts[1], out int floorIdx)) turns.ChooseFloorTopic(floorIdx, team);
                    break;
                case "casinoGame":
                    if (parts.Length > 1 && int.TryParse(parts[1], out int game)) turns.ChooseCasinoGame(game, team);
                    break;
                case "bet":
                    if (parts.Length > 2 && int.TryParse(parts[2], out int amount)) turns.RouletteBet(parts[1], amount, team);
                    break;
                case "betUndo":
                    turns.RouletteUndo(team);
                    break;
                case "betClear":
                    turns.RouletteClear(team);
                    break;
                case "betReady":
                    if (parts.Length > 1) turns.RouletteReady(parts[1] == "1", team);
                    break;
                case "mystery":
                    if (parts.Length > 1 && int.TryParse(parts[1], out int mysteryIdx)) turns.ChooseMysteryCategory(mysteryIdx, team);
                    break;
                case "common":
                    if (parts.Length > 1 && int.TryParse(parts[1], out int cat)) turns.ChooseCommonCategory(cat, team);
                    break;
                case "steal":
                    if (parts.Length > 1 && int.TryParse(parts[1], out int stealIdx)) turns.ChooseTheft(stealIdx, team);
                    break;
                case "shop":
                    if (parts.Length > 1) turns.EnterShop(parts[1] == "1", team);
                    break;
                case "buy":
                    if (parts.Length > 1 && int.TryParse(parts[1], out int buyIdx)) turns.BuyItem(buyIdx, team);
                    break;
                case "use":
                    if (parts.Length > 2 && int.TryParse(parts[1], out int useIdx) && int.TryParse(parts[2], out int target))
                        turns.UseItem(useIdx, target, team);
                    break;
                case "leaveShop":
                    turns.LeaveShop(team);
                    break;
                case "casino":
                    if (parts.Length > 1) turns.EnterCasino(parts[1] == "1", team);
                    break;
                case "crown":
                    if (parts.Length > 1) turns.BuyCrown(parts[1] == "1", team);
                    break;
            }
        }

        string BuildState(int team)
        {
            var cfg = turns.Config;
            var sb = new StringBuilder(512);
            int active = turns.ActiveTeam;
            bool common = turns.Phase is TurnPhase.CommonChoice or TurnPhase.CommonRound;
            bool floorChoice = turns.NeedsFloorTopic;
            bool choosing = turns.Phase == TurnPhase.CommonChoice || floorChoice;
            bool mine = choosing ? turns.CommonChooser == team : !common && active == team;
            bool mystery = turns.Phase == TurnPhase.MysteryChoice;
            if (mystery) mine = turns.MysteryChooser == team;
            var roulette = turns.Roulette;
            if (roulette != null) mine = roulette.Plays(team);
            var duel = turns.FloorDuel is { Stage: FloorStage.Running } running ? running : null;
            if (duel != null) mine = duel.Team == team;
            var ts = turns.Teams[team];

            string phase = turns.Phase switch
            {
                TurnPhase.GameOver => "gameOver",
                _ when roulette != null => "roulette",
                _ when duel != null => "floorDuel",
                _ when turns.Quiz != null => "quiz",
                TurnPhase.CasinoGame => "casinoGame",
                TurnPhase.Landed when turns.Words == WordSource.Choosing => "wordChoice",
                _ when turns.Words == WordSource.Drawn && turns.DrawnWords.Count > 0 => "words",
                TurnPhase.WaitingForRoll => "roll",
                TurnPhase.Rolling => "rolling",
                TurnPhase.Moving => "moving",
                TurnPhase.ChoosingPath => "path",
                TurnPhase.CrownOffer => "crown",
                TurnPhase.TheftOffer => "theft",
                TurnPhase.TheftJudge => "theftJudge",
                TurnPhase.CasinoOffer => "casino",
                TurnPhase.ShopOffer => "shopOffer",
                TurnPhase.Shop => "shop",
                TurnPhase.CommonChoice => "commonChoice",
                TurnPhase.MysteryChoice => "mysteryChoice",
                _ when floorChoice => "floorChoice",
                _ => common ? "common" : "other",
            };

            sb.Append('{');
            Prop(sb, "team", team); sb.Append(',');
            Prop(sb, "name", cfg.teams[team].name); sb.Append(',');
            Prop(sb, "color", "#" + ColorUtility.ToHtmlStringRGB(cfg.teams[team].color)); sb.Append(',');
            Prop(sb, "chips", ts.chips); sb.Append(',');
            Prop(sb, "crowns", ts.crowns); sb.Append(',');
            Prop(sb, "map", turns.Board.Version); sb.Append(',');
            Prop(sb, "round", turns.Round); sb.Append(',');
            Prop(sb, "mine", mine); sb.Append(',');
            Prop(sb, "activeName", cfg.teams[active].name); sb.Append(',');
            Prop(sb, "activeColor", "#" + ColorUtility.ToHtmlStringRGB(cfg.teams[active].color)); sb.Append(',');
            Prop(sb, "phase", phase); sb.Append(',');
            Prop(sb, "dice", turns.Phase is TurnPhase.Rolling ? 0 : turns.DiceValue); sb.Append(',');
            Prop(sb, "steps", turns.StepsLeft); sb.Append(',');
            Prop(sb, "crownPrice", turns.CrownPrice); sb.Append(',');
            Prop(sb, "crownsToWin", cfg.crownsToWin); sb.Append(',');
            if (turns.Winner >= 0)
            {
                Prop(sb, "won", turns.Winner == team); sb.Append(',');
                Prop(sb, "winner", cfg.teams[turns.Winner].name); sb.Append(',');
            }
            Prop(sb, "info", Info(common)); sb.Append(',');
            Prop(sb, "speech", turns.SpeechVisible ? $"{cfg.shopkeeperName}: {turns.SpeechText}" : ""); sb.Append(',');
            var crown = turns.Crown;
            Prop(sb, "crown", crown != null && crown.gameObject.activeSelf ? crown.TileId : -1); sb.Append(',');
            sb.Append("\"teams\":[");
            for (int i = 0; i < turns.Teams.Count; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append('{');
                Prop(sb, "name", cfg.teams[i].name); sb.Append(',');
                Prop(sb, "color", "#" + ColorUtility.ToHtmlStringRGB(cfg.teams[i].color)); sb.Append(',');
                Prop(sb, "tile", turns.Pawns[i].TileId); sb.Append(',');
                Prop(sb, "fx", turns.EffectsSummary(i));
                sb.Append('}');
            }
            sb.Append("],");
            Prop(sb, "canUse", mine && turns.Phase == TurnPhase.WaitingForRoll); sb.Append(',');
            Prop(sb, "guess", turns.FilmsRunning && mine); sb.Append(',');
            Prop(sb, "english", turns.InEnglish); sb.Append(',');
            Prop(sb, "lock", turns.EnglishLock); sb.Append(',');
            if (turns.FilmsRunning && turns.FilmHost == team)
            {
                Prop(sb, "platform", turns.FilmPlatform); sb.Append(',');
                sb.Append("\"films\":[");
                for (int i = 0; i < turns.DrawnFilms.Count; i++)
                {
                    if (i > 0) sb.Append(',');
                    sb.Append('{');
                    Prop(sb, "t", turns.DrawnFilms[i]);
                    sb.Append('}');
                }
                sb.Append("],");
            }
            Prop(sb, "swap", mine ? turns.UsableSwapItem : -1); sb.Append(',');
            sb.Append("\"items\":[");
            for (int i = 0; i < cfg.shopItems.Length; i++)
            {
                if (i > 0) sb.Append(',');
                var it = cfg.shopItems[i];
                sb.Append('{');
                Prop(sb, "name", it.name); sb.Append(',');
                Prop(sb, "desc", it.FullDescription); sb.Append(',');
                Prop(sb, "price", it.price); sb.Append(',');
                Prop(sb, "many", it.ManyUses); sb.Append(',');
                Prop(sb, "left", ts.items.Length > i ? ts.items[i] : 0); sb.Append(',');
                Prop(sb, "count", ts.items.Length > i ? turns.ItemCount(team, i) : 0); sb.Append(',');
                Prop(sb, "use", turns.CanUseItem(i, team)); sb.Append(',');
                Prop(sb, "later", it.effect switch
                {
                    ItemEffect.SwapCategory => "Użyjecie po wylądowaniu na polu",
                    ItemEffect.StealChips or ItemEffect.StealCrown => "Użyjecie, gdy miniecie przeciwnika",
                    _ => "",
                }); sb.Append(',');
                Prop(sb, "loot", mine && turns.Phase == TurnPhase.TheftOffer && turns.CanSteal(i) ? turns.TheftLoot(i) : ""); sb.Append(',');
                Prop(sb, "opp", it.targetsOpponent);
                sb.Append('}');
            }
            sb.Append("],");
            if (roulette != null && roulette.Plays(team)) AppendRoulette(sb, roulette, team);
            if (phase == "quiz") AppendQuiz(sb, turns.Quiz);

            if (duel != null)
            {
                Prop(sb, "timeLeft", Mathf.CeilToInt(duel.TimeLeft(team == duel.Players[0] ? 0 : 1))); sb.Append(',');
                Prop(sb, "photo", duel.Number); sb.Append(',');
                Prop(sb, "passing", duel.Passing); sb.Append(',');
                // The opponents check the answer, so only their phone gets it
                if (!mine) { Prop(sb, "answer", duel.Answer); sb.Append(','); }
            }
            if (mine && phase is "wordChoice" or "words")
            {
                Prop(sb, "wordCount", turns.ActiveRule.maxAnswers); sb.Append(',');
                Prop(sb, "drawnPoints", turns.Config.drawnWordsPoints); sb.Append(',');
                Prop(sb, "cardPoints", turns.ActiveRule.pointsPerAnswer); sb.Append(',');
                Prop(sb, "wordTime", turns.ActiveRule.timeSeconds); sb.Append(',');
                Prop(sb, "cardSource", turns.ActiveRule.cardSource); sb.Append(',');
            }
            if (mine && phase == "words")
            {
                Prop(sb, "timeLeft", turns.Phase == TurnPhase.Timing ? Mathf.CeilToInt(turns.TimeLeft) : -1); sb.Append(',');
                Prop(sb, "waiting", turns.Phase == TurnPhase.Landed); sb.Append(',');
                Prop(sb, "wordsDevice", turns.WordsDevice); sb.Append(',');
                sb.Append("\"words\":[");
                for (int i = 0; i < turns.DrawnWords.Count; i++)
                {
                    if (i > 0) sb.Append(',');
                    sb.Append('{');
                    Prop(sb, "w", turns.DrawnWords[i]);
                    sb.Append('}');
                }
                sb.Append("],");
            }

            sb.Append("\"options\":[");
            if (turns.Phase == TurnPhase.ChoosingPath && turns.PathOptions != null)
            {
                var arrows = Camera.main != null ? PathArrows.Assign(turns, Camera.main) : null;
                for (int i = 0; i < turns.PathOptions.Length; i++)
                {
                    if (i > 0) sb.Append(',');
                    // Where the pawn stops when it goes this way, not the first tile
                    var ends = new List<CategoryDef>();
                    foreach (int tile in turns.Board.Data.Landings(turns.Pawns[active].TileId, turns.PathOptions[i], turns.StepsLeft))
                        if (turns.Board.GetCategoryOf(tile) is { } end && !ends.Contains(end)) ends.Add(end);
                    sb.Append('{');
                    Prop(sb, "arrow", arrows != null && i < arrows.Length ? PathArrows.ToSymbol(arrows[i]) : (i + 1).ToString()); sb.Append(',');
                    Prop(sb, "name", string.Join(" albo ", ends.ConvertAll(c => c.name))); sb.Append(',');
                    Prop(sb, "color", ends.Count == 1 ? ends[0].color : $"linear-gradient(90deg, {string.Join(", ", ends.ConvertAll(c => c.color))})");
                    sb.Append('}');
                }
            }
            else if (floorChoice)
            {
                for (int i = 0; i < turns.FloorOptions.Count; i++)
                {
                    if (i > 0) sb.Append(',');
                    sb.Append('{');
                    Prop(sb, "arrow", (i + 1).ToString()); sb.Append(',');
                    Prop(sb, "name", turns.FloorOptions[i]); sb.Append(',');
                    Prop(sb, "color", turns.CommonCategory?.color ?? "#888888");
                    sb.Append('}');
                }
            }
            else if (choosing || mystery || turns.Phase == TurnPhase.CasinoGame)
            {
                var list = mystery ? turns.MysteryOptions : choosing ? turns.CommonOptions : turns.CasinoGames;
                for (int i = 0; i < list.Count; i++)
                {
                    if (i > 0) sb.Append(',');
                    var cat = list[i];
                    sb.Append('{');
                    Prop(sb, "arrow", (i + 1).ToString()); sb.Append(',');
                    Prop(sb, "name", cat.name); sb.Append(',');
                    Prop(sb, "color", cat.color ?? "#888888");
                    sb.Append('}');
                }
            }
            sb.Append("]}");
            return sb.ToString();
        }

        void AppendRoulette(StringBuilder sb, RouletteGame g, int team)
        {
            bool done = g.Stage == RouletteStage.Result;
            sb.Append("\"roulette\":{");
            Prop(sb, "stage", g.Stage.ToString().ToLowerInvariant()); sb.Append(',');
            Prop(sb, "spin", g.Spin); sb.Append(',');
            Prop(sb, "spins", g.Spins); sb.Append(',');
            Prop(sb, "ready", g.IsReady(team)); sb.Append(',');
            Prop(sb, "stake", g.Stake(team)); sb.Append(',');
            // The number stays secret until the ball has landed on the main screen
            Prop(sb, "result", done ? g.Result : -1); sb.Append(',');
            Prop(sb, "resultColor", done ? RouletteTable.ColorName(g.Result) : ""); sb.Append(',');
            Prop(sb, "net", done ? g.Net(team) : 0); sb.Append(',');
            sb.Append("\"bets\":[");
            var bets = g.Bets(team);
            for (int i = 0; i < bets.Count; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append('{');
                Prop(sb, "id", bets[i].id); sb.Append(',');
                Prop(sb, "name", RouletteTable.Name(bets[i].id)); sb.Append(',');
                Prop(sb, "odds", RouletteTable.Odds(bets[i].id)); sb.Append(',');
                Prop(sb, "amount", bets[i].amount); sb.Append(',');
                Prop(sb, "won", done ? RouletteGame.Payout(bets[i].id, bets[i].amount, g.Result) : 0);
                sb.Append('}');
            }
            sb.Append("]},");
        }

        void AppendQuiz(StringBuilder sb, TimelineQuiz q)
        {
            void Card(QuizCard c, bool month)
            {
                quizPhotos[c.Token] = c.Path;
                sb.Append('{');
                Prop(sb, "img", c.Token); sb.Append(',');
                Prop(sb, "text", c.Event.caption); sb.Append(',');
                Prop(sb, "month", month ? QuizView.MonthName(c.Event.month) : "");
                sb.Append('}');
            }
            bool answered = q.Stage is QuizStage.Result or QuizStage.Done;
            sb.Append("\"quiz\":{");
            Prop(sb, "stage", q.Stage.ToString().ToLowerInvariant()); sb.Append(',');
            Prop(sb, "number", q.Number); sb.Append(',');
            Prop(sb, "correct", q.Correct); sb.Append(',');
            Prop(sb, "placed", q.Placed); sb.Append(',');
            Prop(sb, "photos", q.Photos); sb.Append(',');
            Prop(sb, "points", turns.Config.quizPoints); sb.Append(',');
            Prop(sb, "ok", answered && q.LastCorrect); sb.Append(',');
            if (q.Current != null)
            {
                sb.Append("\"current\":");
                Card(q.Current, answered && (turns.QuizMonthsVisible || !q.LastCorrect)); // the month is secret before the answer
                sb.Append(',');
            }
            sb.Append("\"cards\":[");
            for (int i = 0; i < q.Cards.Count; i++)
            {
                if (i > 0) sb.Append(',');
                Card(q.Cards[i], turns.QuizMonthsVisible);
            }
            sb.Append("]},");
        }

        string Info(bool common)
        {
            if (common)
            {
                if (turns.Phase == TurnPhase.CommonChoice)
                    return turns.CommonChooser >= 0 ? $"Kategorię wspólną wybiera: {turns.Config.teams[turns.CommonChooser].name}" : "Wybór kategorii wspólnej";
                if (turns.NeedsFloorTopic && turns.CommonChooser >= 0)
                    return $"The Floor — kategorię wybiera: {turns.Config.teams[turns.CommonChooser].name}";
                if (turns.Familiada is { Stage: FamiliadaStage.Playing } fam)
                    return $"Familiada — odpowiadają: {turns.Config.teams[fam.Team].name} (błędy {fam.Errors}/{fam.ErrorLimit})";
                if (turns.IsFloor && turns.FloorTopic != null) return $"The Floor: {turns.FloorTopic}";
                return turns.CommonCategory != null ? $"Kategoria wspólna: {turns.CommonCategory.name}" : "Kategoria wspólna";
            }
            if (turns.Phase == TurnPhase.MysteryChoice)
                return $"Pole ? — kategorię wybiera: {turns.Config.teams[turns.MysteryChooser].name}";
            if (turns.TheftVictim >= 0)
                return $"Kradzież! Ofiara: {turns.Config.teams[turns.TheftVictim].name}";
            if (turns.LandedCategory != null && turns.Phase is not (TurnPhase.WaitingForRoll or TurnPhase.Rolling or TurnPhase.Moving or TurnPhase.ChoosingPath or TurnPhase.CrownOffer or TurnPhase.CasinoOffer or TurnPhase.ShopOffer or TurnPhase.TheftOffer or TurnPhase.TheftJudge))
                return turns.LandedCategory.name;
            return "";
        }

        static void Prop(StringBuilder sb, string key, int v) => sb.Append('"').Append(key).Append("\":").Append(v);
        static void Prop(StringBuilder sb, string key, bool v) => sb.Append('"').Append(key).Append("\":").Append(v ? "true" : "false");

        static void Prop(StringBuilder sb, string key, string v)
        {
            sb.Append('"').Append(key).Append("\":\"");
            foreach (char ch in v ?? "")
            {
                switch (ch)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': break;
                    default:
                        if (ch < 0x20) sb.Append("\\u").Append(((int)ch).ToString("x4"));
                        else sb.Append(ch);
                        break;
                }
            }
            sb.Append('"');
        }

        // On-screen QR panel

        void OnGUI()
        {
            if (!ShowPanel || turns == null || turns.Teams.Count == 0) return;
            GUI.depth = -10;
            float s = Screen.height / 1080f;
            var cfg = turns.Config;

            var label = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(22 * s), richText = true, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            var title = new GUIStyle(label) { fontSize = Mathf.RoundToInt(34 * s), fontStyle = FontStyle.Bold };

            int n = turns.Teams.Count;
            float cell = 300 * s, gap = 24 * s;
            float w = n * cell + (n + 1) * gap;
            float h = 520 * s;
            var r = new Rect((Screen.width - w) / 2f, (Screen.height - h) / 2f, w, h);
            GUI.color = new Color(0, 0, 0, 0.9f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = Color.white;

            GUI.Label(new Rect(r.x, r.y + 12 * s, r.width, 44 * s), "Podłącz telefony", title);

            if (!Running)
            {
                GUI.Label(new Rect(r.x + 20 * s, r.y + 80 * s, r.width - 40 * s, 300 * s),
                    $"<color=#FF6060>Serwer telefonów nie wystartował:</color>\n{Error}", label);
            }
            else
            {
                EnsureQr();
                for (int i = 0; i < n; i++)
                {
                    float x = r.x + gap + i * (cell + gap);
                    float y = r.y + 70 * s;
                    var team = cfg.teams[i];
                    GUI.Label(new Rect(x, y, cell, 36 * s), $"<b><color=#{ColorUtility.ToHtmlStringRGB(team.color)}>{team.name}</color></b>", label);
                    float q = cell - 20 * s;
                    GUI.DrawTexture(new Rect(x + 10 * s, y + 42 * s, q, q), qr[i]);
                    int conn = Connected(i);
                    GUI.Label(new Rect(x, y + 50 * s + q, cell, 34 * s),
                        conn > 0 ? $"<color=#60FF80>Połączono ({conn})</color>" : "<color=#AAAAAA>Brak telefonu</color>", label);
                }
                GUI.Label(new Rect(r.x, r.yMax - 64 * s, r.width, 30 * s),
                    $"Ta sama sieć Wi-Fi • {BaseUrl}", new GUIStyle(label) { fontSize = Mathf.RoundToInt(18 * s) });
            }
            GUI.Label(new Rect(r.x, r.yMax - 36 * s, r.width, 30 * s), "Q — schowaj / pokaż", new GUIStyle(label) { fontSize = Mathf.RoundToInt(18 * s) });
        }

        void EnsureQr()
        {
            if (qr != null && qr.Length == turns.Teams.Count) return;
            qr = new Texture2D[turns.Teams.Count];
            for (int i = 0; i < qr.Length; i++) qr[i] = QrCode.ToTexture(TeamUrl(i));
        }

        // Networking (background threads)

        void AcceptLoop()
        {
            while (Running)
            {
                TcpClient tcp;
                try { tcp = listener.AcceptTcpClient(); }
                catch { break; }
                new Thread(() => Serve(tcp)) { IsBackground = true, Name = "PhoneClient" }.Start();
            }
        }

        void Serve(TcpClient tcp)
        {
            Client client = null;
            try
            {
                tcp.NoDelay = true;
                tcp.ReceiveTimeout = 15000;
                tcp.SendTimeout = 3000;
                var stream = tcp.GetStream();
                string head = ReadHead(stream);
                if (head == null) { tcp.Close(); return; }

                var lines = head.Split(new[] { "\r\n" }, StringSplitOptions.None);
                string[] request = lines[0].Split(' ');
                string path = request.Length > 1 ? request[1] : "/";
                var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                for (int i = 1; i < lines.Length; i++)
                {
                    int colon = lines[i].IndexOf(':');
                    if (colon > 0) headers[lines[i].Substring(0, colon).Trim()] = lines[i].Substring(colon + 1).Trim();
                }

                if (headers.TryGetValue("Upgrade", out var up) && up.Equals("websocket", StringComparison.OrdinalIgnoreCase)
                    && headers.TryGetValue("Sec-WebSocket-Key", out var key))
                {
                    string accept;
                    using (var sha = SHA1.Create())
                        accept = Convert.ToBase64String(sha.ComputeHash(Encoding.ASCII.GetBytes(key + WsGuid)));
                    WriteAscii(stream, "HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\n" +
                                       $"Sec-WebSocket-Accept: {accept}\r\n\r\n");

                    client = new Client { tcp = tcp, stream = stream, team = QueryTeam(path) };
                    lock (clients) clients.Add(client);
                    ReadFrames(client);
                }
                else if (path.StartsWith("/icon/") && iconPngs.TryGetValue(path.Substring(6).Replace(".png", ""), out var png))
                {
                    WriteAscii(stream, "HTTP/1.1 200 OK\r\nContent-Type: image/png\r\nCache-Control: max-age=3600\r\n" +
                                       $"Content-Length: {png.Length}\r\nConnection: close\r\n\r\n");
                    stream.Write(png, 0, png.Length);
                    tcp.Close();
                }
                else if (path.StartsWith("/quiz/") && quizPhotos.TryGetValue(path.Substring(6), out var photoFile))
                {
                    var photo = File.ReadAllBytes(photoFile);
                    WriteAscii(stream, $"HTTP/1.1 200 OK\r\nContent-Type: image/{(photo[0] == 0x89 ? "png" : "jpeg")}\r\nCache-Control: max-age=3600\r\n" +
                                       $"Content-Length: {photo.Length}\r\nConnection: close\r\n\r\n");
                    stream.Write(photo, 0, photo.Length);
                    tcp.Close();
                }
                else if (path.StartsWith("/board.json") && boardBytes != null)
                {
                    var boardBytes = this.boardBytes;
                    WriteAscii(stream, "HTTP/1.1 200 OK\r\nContent-Type: application/json; charset=utf-8\r\nCache-Control: no-store\r\n" +
                                       $"Content-Length: {boardBytes.Length}\r\nConnection: close\r\n\r\n");
                    stream.Write(boardBytes, 0, boardBytes.Length);
                    tcp.Close();
                }
                else if (path == "/" || path.StartsWith("/?") || path.StartsWith("/index.html"))
                {
                    WriteAscii(stream, "HTTP/1.1 200 OK\r\nContent-Type: text/html; charset=utf-8\r\nCache-Control: no-store\r\n" +
                                       $"Content-Length: {pageBytes.Length}\r\nConnection: close\r\n\r\n");
                    stream.Write(pageBytes, 0, pageBytes.Length);
                    tcp.Close();
                }
                else
                {
                    WriteAscii(stream, "HTTP/1.1 404 Not Found\r\nContent-Length: 0\r\nConnection: close\r\n\r\n");
                    tcp.Close();
                }
            }
            catch
            {
                // phone went away
            }
            finally
            {
                if (client != null) Close(client);
                else try { tcp.Close(); } catch { }
            }
        }

        static int QueryTeam(string path)
        {
            int q = path.IndexOf("t=", StringComparison.Ordinal);
            if (q < 0) return -1;
            int end = q + 2;
            while (end < path.Length && char.IsDigit(path[end])) end++;
            return int.TryParse(path.Substring(q + 2, end - q - 2), out int t) ? t : -1;
        }

        static string ReadHead(NetworkStream stream)
        {
            var buf = new List<byte>(1024);
            while (buf.Count < 16384)
            {
                int b = stream.ReadByte();
                if (b < 0) return null;
                buf.Add((byte)b);
                int n = buf.Count;
                if (n >= 4 && buf[n - 4] == '\r' && buf[n - 3] == '\n' && buf[n - 2] == '\r' && buf[n - 1] == '\n')
                    return Encoding.ASCII.GetString(buf.ToArray(), 0, n - 4);
            }
            return null;
        }

        void ReadFrames(Client c)
        {
            var s = c.stream;
            while (Running && !c.closed)
            {
                int b0 = s.ReadByte(), b1 = s.ReadByte();
                if (b0 < 0 || b1 < 0) return;
                int opcode = b0 & 0x0F;
                bool masked = (b1 & 0x80) != 0;
                long len = b1 & 0x7F;
                if (len == 126)
                {
                    byte[] ext = ReadExact(s, 2);
                    len = (ext[0] << 8) | ext[1];
                }
                if (len == 127) return; // phones never send that much
                byte[] mask = masked ? ReadExact(s, 4) : null;
                byte[] payload = ReadExact(s, (int)len);
                if (mask != null) for (int i = 0; i < payload.Length; i++) payload[i] ^= mask[i & 3];

                switch (opcode)
                {
                    case 0x1:
                        string msg = Encoding.UTF8.GetString(payload);
                        if (msg != "hb") inbox.Enqueue((c.team, msg));
                        break;
                    case 0x8:
                        return;
                    case 0x9:
                        SendFrame(c, 0xA, payload);
                        break;
                }
            }
        }

        static byte[] ReadExact(NetworkStream s, int count)
        {
            var buf = new byte[count];
            int read = 0;
            while (read < count)
            {
                int n = s.Read(buf, read, count - read);
                if (n <= 0) throw new IOException("closed");
                read += n;
            }
            return buf;
        }

        void Send(Client c, string text) => SendFrame(c, 0x1, Encoding.UTF8.GetBytes(text));

        void SendFrame(Client c, int opcode, byte[] payload)
        {
            if (c.closed) return;
            try
            {
                byte[] header;
                if (payload.Length < 126) header = new[] { (byte)(0x80 | opcode), (byte)payload.Length };
                else header = new[] { (byte)(0x80 | opcode), (byte)126, (byte)(payload.Length >> 8), (byte)payload.Length };
                lock (c)
                {
                    c.stream.Write(header, 0, header.Length);
                    c.stream.Write(payload, 0, payload.Length);
                }
            }
            catch
            {
                Close(c);
            }
        }

        static void WriteAscii(NetworkStream s, string text)
        {
            var bytes = Encoding.ASCII.GetBytes(text);
            s.Write(bytes, 0, bytes.Length);
        }

        static void Close(Client c)
        {
            c.closed = true;
            try { c.tcp.Close(); } catch { }
        }

        static string FindLanAddress()
        {
            try
            {
                foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up) continue;
                    if (ni.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel) continue;
                    var props = ni.GetIPProperties();
                    bool hasGateway = props.GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork && !g.Address.Equals(IPAddress.Any));
                    if (!hasGateway) continue;
                    foreach (var ua in props.UnicastAddresses)
                        if (ua.Address.AddressFamily == AddressFamily.InterNetwork) return ua.Address.ToString();
                }
                foreach (var ip in Dns.GetHostAddresses(Dns.GetHostName()))
                    if (ip.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(ip)) return ip.ToString();
            }
            catch { }
            return "127.0.0.1";
        }
    }
}
