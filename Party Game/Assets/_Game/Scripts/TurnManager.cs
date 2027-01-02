using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PartyGame
{
    public enum TurnPhase { WaitingForRoll, Rolling, Moving, ChoosingPath, CrownOffer, TheftOffer, TheftJudge, Landed, Timing, Scoring, PointsEntry, Challenge, Settled, CommonChoice, CommonRound, Setup, CasinoOffer, ShopOffer, Shop, CasinoGame, Roulette, Quiz, MysteryChoice, GameOver }

    /// <summary>Where the words to guess come from: not a choice here, to be chosen, physical card, drawn by the game.</summary>
    public enum WordSource { None, Choosing, Card, Drawn }

    public enum KtoWiecejStage { PickTeam, Ready, Timing, Result, Done }

    [Serializable]
    public class TeamState
    {
        public int chips;
        public int crowns;
        public int lastGain;
        public int[] items = Array.Empty<int>(); // count per GameConfig.shopItems index

        // Active item effects, counted in the team's own turns
        public int slowTurns, slowAmount;
        public int speedTurns, speedAmount;
        public int oneStepTurns;
        public bool forcedCategory;
        public int english; // categories still to be played in English
    }

    public class TurnManager : MonoBehaviour
    {
        public const int HostTeam = -1;

        [SerializeField] GameConfig config;
        [SerializeField] Board board;
        [SerializeField] CameraRig cameraRig;
        GameConfig defaultConfig;
        int boardSeed; // other tiles in every game

        public event Action StateChanged;
        public event Action<int, int, CategoryDef> Landed;
        public event Action<int> CrownBought;

        public GameConfig Config => config;
        /// <summary>Values from the GameConfig asset, before the Settings menu changes them.</summary>
        public GameConfig DefaultConfig => defaultConfig;
        public Board Board => board;
        public Crown Crown { get; private set; }
        public TurnPhase Phase { get; private set; }
        public int Round { get; private set; } = 1;
        public int ActiveTeam => turnOrder[turnPos];
        public IReadOnlyList<int> TurnOrder => turnOrder;
        public IReadOnlyList<Pawn> Pawns => pawns;
        public IReadOnlyList<TeamState> Teams => teams;
        public int DiceValue { get; private set; }
        public int DiceDisplay { get; private set; }
        public int StepsLeft { get; private set; }
        public int[] PathOptions { get; private set; }
        public CategoryDef LandedCategory { get; private set; }
        public IReadOnlyList<CategoryDef> CommonOptions => commonOptions;
        public int CommonChooser { get; private set; } = -1;
        public CategoryDef CommonCategory { get; private set; }
        public string Notice { get; private set; }
        public string LastError { get; private set; }

        public bool LandedNeedsResult => LandedCategory != null && LandedCategory.Kind == TileKind.Category;
        public CategoryRule ActiveRule { get; private set; }
        public bool LandedViaMystery { get; private set; }
        /// <summary>Landed category was forced by an item (e.g. Brzezin).</summary>
        public bool LandedViaItem { get; private set; }
        public float TimeLeft => Phase == TurnPhase.Timing ? Mathf.Max(0f, timerEnd - Time.time) : 0f;

        public IReadOnlyList<string> Topics => topics;
        public string ChosenTopic { get; private set; }
        public bool NeedsTopic => topics != null && topics.Length > 0 && ChosenTopic == null;

        float timerEnd;
        string[] topics;

        readonly List<Pawn> pawns = new();
        readonly List<TeamState> teams = new();
        readonly List<int> turnOrder = new();
        readonly List<int> cameFrom = new(); // per team, -1 = can go any way
        readonly List<CategoryDef> commonOptions = new();
        string lastCommonId;
        int turnPos;
        int chosenPath = -1;
        int crownDecision = -1; // -1 pending, 0 no, 1 yes
        int casinoDecision = -1;
        float noticeUntil;

        void Awake()
        {
            if (config == null)
            {
                Debug.LogError("[TurnManager] Brak GameConfig w scenie, gra używa wartości z kodu");
                config = GameConfig.CreateDefault();
            }
            Application.runInBackground = true; // phones have to work also when the window is not focused
            // Work on a copy so menu settings never overwrite the asset
            boardSeed = Environment.TickCount;
            used.Load(UsedContent.DefaultPath);
            defaultConfig = config;
            config = Instantiate(defaultConfig);
            if (board == null) board = FindAnyObjectByType<Board>();
            if (FindAnyObjectByType<PhoneServer>() == null) gameObject.AddComponent<PhoneServer>();
            if (FindAnyObjectByType<RouletteView>() == null) gameObject.AddComponent<RouletteView>();
            if (FindAnyObjectByType<FamiliadaView>() == null) gameObject.AddComponent<FamiliadaView>();
            if (FindAnyObjectByType<FloorView>() == null) gameObject.AddComponent<FloorView>();
            if (FindAnyObjectByType<QuizView>() == null) gameObject.AddComponent<QuizView>();
            if (FindAnyObjectByType<EnglishView>() == null) gameObject.AddComponent<EnglishView>();
            if (FindAnyObjectByType<SummaryView>() == null) gameObject.AddComponent<SummaryView>();
            if (FindAnyObjectByType<DebugConsole>() == null) gameObject.AddComponent<DebugConsole>();
            if (FindAnyObjectByType<MenuView>() == null) gameObject.AddComponent<MenuView>();
            if (cameraRig == null && Camera.main != null)
            {
                cameraRig = Camera.main.GetComponent<CameraRig>();
                if (cameraRig == null) cameraRig = Camera.main.gameObject.AddComponent<CameraRig>();
            }
        }

        void Start()
        {
            try
            {
                BuildBoardWithSettings();
            }
            catch (Exception e)
            {
                LastError = e.Message;
                Debug.LogError("[TurnManager] " + e);
                enabled = false;
                return;
            }

            Phase = TurnPhase.Setup;
            if (cameraRig != null)
            {
                cameraRig.SetOverviewBounds(board.Bounds);
                cameraRig.Overview = true;
                cameraRig.SnapNow();
            }
            Notify();
        }

        /// <summary>Applies the saved Settings menu values and rebuilds the board (only before the game starts).</summary>
        public void ReloadSettings()
        {
            if (Phase != TurnPhase.Setup) return;
            config = Instantiate(defaultConfig);
            BuildBoardWithSettings();
            cameraRig?.SetOverviewBounds(board.Bounds);
            Notify();
        }

        void BuildBoardWithSettings()
        {
            var data = BoardData.LoadFromStreamingAssets();
            var saved = GameSettings.Load();

            var scoring = GameSettings.DescribeScoring(config, data);
            GameSettings.Fill(scoring, saved);
            GameSettings.ApplyScoring(config, scoring);

            var categories = GameSettings.DescribeCategories(config, data);
            GameSettings.Fill(categories, saved);
            GameSettings.ApplyCategories(config, categories);

            // Categories are always laid out here, spread evenly (board.json only gives the default share)
            var tiles = GameSettings.DescribeTiles(data);
            int total = GameSettings.PlacedTileCount(data);
            GameSettings.Fill(tiles, saved);
            GameSettings.AssignTileTypes(data, GameSettings.TileCounts(GameSettings.OnlyOn(tiles, categories), total), boardSeed, config.diceMax + 1);

            board.ShopSign = config.shopSignText;
            board.Build(data);
            UpdateMystery(-1);
        }

        void UpdateMystery(int crownTile) =>
            board.UpdateMystery(crownTile, config.crownMysteryDistance, config.crownMysteryGap, config.mysteryTiles, config.diceMax + 1);

        /// <summary>Always this many teams play: the first ones from GameConfig.</summary>
        public const int TeamCount = 2;

        /// <summary>Starts the game.</summary>
        public bool StartGame()
        {
            if (Phase != TurnPhase.Setup || config.teams.Length < TeamCount) return false;
            for (int i = 0; i < TeamCount; i++)
            {
                var go = new GameObject($"Pawn_{config.teams[i].name}");
                var pawn = go.AddComponent<Pawn>();
                pawn.Init(i, config.teams[i].color);
                pawn.TileId = 0;
                pawns.Add(pawn);
                teams.Add(new TeamState { chips = config.startChips, items = new int[config.shopItems.Length] });
                cameFrom.Add(-1);
                turnOrder.Add(i);
            }
            stats = new GameStats(TeamCount, config.startChips, Time.realtimeSinceStartup);
            if (config.randomizeTurnOrder) Shuffle(turnOrder);
            LayoutPawns(snap: true);

            Crown = Crown.Create();
            int spot = PickCrownSpot(fromTile: 0, exclude: -1);
            if (spot >= 0) Crown.PlaceAt(spot, board.GetTileTop(spot));
            else Crown.gameObject.SetActive(false);
            UpdateMystery(spot);

            if (cameraRig != null)
            {
                cameraRig.Overview = false;
                cameraRig.ResetZoom();
                cameraRig.SetFollow(pawns[ActiveTeam].transform);
                cameraRig.SnapNow();
                if (spot >= 0) cameraRig.Focus(board.GetTileTop(spot), 2.5f);
            }

            Phase = TurnPhase.WaitingForRoll;
            Debug.Log($"[TurnManager] Start gry: {TeamCount} drużyny, {board.TileCount} pól, korona na polu {spot}. Kolejność: " +
                      string.Join(", ", turnOrder.ConvertAll(t => config.teams[t].name)));
            Notify();
            return true;
        }

        void Update()
        {
            used.SaveIfChanged(UsedContent.DefaultPath);
            if (Notice != null && Time.time > noticeUntil) { Notice = null; Notify(); }
            if (Phase == TurnPhase.Timing && Time.time >= timerEnd) StopTimer();
            if (Phase != TurnPhase.Settled || config.turnEndSeconds <= 0f) turnEndAt = -1f;
            else if (turnEndAt < 0f) turnEndAt = Time.time + config.turnEndSeconds;
            else if (Time.time >= turnEndAt) { turnEndAt = -1f; EndTurn(); }
            if (FloorDuel != null && FloorDuel.Tick(Time.deltaTime))
            {
                if (FloorDuel.Stage == FloorStage.Done) SelectAwardTeam(FloorDuel.Winner);
                Notify();
            }
            if (KwStage == KtoWiecejStage.Timing && Time.time >= kwTimerEnd) StopKtoWiecejTimer();
            if (Roulette != null && Roulette.Stage == RouletteStage.Spinning && Time.time >= Roulette.SpinStart + config.rouletteSpinSeconds)
            {
                Roulette.Settle(teams);
                foreach (int t in Roulette.Players)
                {
                    if (Roulette.Stake(t) > 0) stats.Score(t, (CommonCategory ?? LandedCategory).name, teams[t].lastGain);
                    stats.Teams[t].maxChips = Mathf.Max(stats.Teams[t].maxChips, teams[t].chips);
                }
                Debug.Log($"[TurnManager] Ruletka: {Roulette.Result} ({RouletteTable.ColorName(Roulette.Result)})");
                Notify();
            }
        }

        float turnEndAt = -1f; // when the shown result gives way to the next team, -1 = not counting
        /// <summary>Whole seconds until the next team plays, or 0 when the host has to go on.</summary>
        public int TurnEndsIn => turnEndAt < 0f ? 0 : Mathf.Max(1, Mathf.CeilToInt(turnEndAt - Time.time));

        // Questions, words and photos that were already drawn, also in earlier games

        readonly UsedContent used = new();

        /// <summary>How much of each list is still left before it starts again.</summary>
        string ContentLeft()
        {
            string Left(string name, UsedPool pool, IEnumerable<string> keys)
            {
                int all = 0, left = 0;
                foreach (var k in new HashSet<string>(keys)) { all++; if (!pool.Contains(k)) left++; }
                return $"{name} {left}/{all}";
            }
            var parts = new List<string>
            {
                Left("Familiada", used.Familiada, Array.ConvertAll(config.familiadaQuestions, q => q.question)),
                Left("Quiz", used.Quiz, Array.ConvertAll(config.quizEvents, e => e.image)),
                Left("Znane osoby", used.Words, Array.ConvertAll(config.drawnWords, w => w.Trim())),
                Left("Film", used.Films, Array.ConvertAll(config.films, f => f.title)),
                Left("Kto więcej", used.KtoWiecej, Array.ConvertAll(config.ktoWiecejTopics, t => t.Trim())),
            };
            foreach (var topic in config.floorTopics)
                if (FloorDuel.FindPhotos(topic) is { Count: > 0 } photos) parts.Add(Left(topic, used.Photos, photos.ConvertAll(PhotoKey)));
            return "Zostało: " + string.Join(", ", parts);
        }

        void OnDestroy()
        {
            if (Application.isPlaying) used.SaveIfChanged(UsedContent.DefaultPath);
        }

        // Statistics and the end of the game

        GameStats stats = new(TeamCount, 0, 0f);
        GameStats shownStats; // opened from the console during the game
        /// <summary>The team that got the last crown, or -1 while the game goes on.</summary>
        public int Winner { get; private set; } = -1;
        /// <summary>Statistics to show over the whole screen, or null.</summary>
        public GameStats Summary => shownStats ?? (Phase == TurnPhase.GameOver ? stats : null);

        /// <summary>Price of the next crown, the same for every team. Theft only moves crowns, so it does not change it.</summary>
        public int CrownPrice
        {
            get
            {
                int bought = 0;
                foreach (var t in teams) bought += t.crowns;
                return config.CrownPrice(bought);
            }
        }

        public bool CloseSummary()
        {
            if (shownStats == null) return false;
            shownStats = null;
            Notify();
            return true;
        }

        // Ends the game when the active team has all the crowns
        bool FinishIfWon()
        {
            if (teams[ActiveTeam].crowns < config.crownsToWin) return false;
            Winner = ActiveTeam;
            StepsLeft = 0;
            stats.EndRound(teams);
            stats.Snapshot(teams, Round, Time.realtimeSinceStartup);
            Phase = TurnPhase.GameOver;
            Debug.Log($"[TurnManager] Koniec gry, runda {Round}: wygrywa {config.teams[Winner].name}");
            Notify();
            return true;
        }

        // Commands (keyboard and phones)

        public bool RequestRoll(int team = HostTeam)
        {
            if (Phase != TurnPhase.WaitingForRoll || !IsAllowed(team)) return false;
            StartCoroutine(RollAndMove(-1));
            return true;
        }

        /// <summary>Debug: moves exactly this many tiles, skipping the dice and item effects.</summary>
        public bool DebugMove(int steps)
        {
            if (Phase != TurnPhase.WaitingForRoll || steps <= 0) return false;
            StartCoroutine(RollAndMove(steps));
            return true;
        }

        // Debug console: starts any category at once; afterwards the active team still has its turn

        bool debugCategory;

        public List<string> DebugCommonNames()
        {
            var names = new List<string>();
            foreach (var id in config.commonCategoryIds) if (board.Data.GetCategory(id) is { } c) names.Add(c.name.ToLowerInvariant());
            return names;
        }

        public List<string> DebugTeamNames()
        {
            var names = new List<string>();
            foreach (var c in board.Data.categories)
                if (c.Kind is not (TileKind.Start or TileKind.Mystery) && Array.IndexOf(config.commonCategoryIds, c.id) < 0) names.Add(c.name.ToLowerInvariant());
            names.Add("?");
            names.Add("kasyno");
            return names;
        }

        /// <summary>Category for a typed name: its id or name, without accents and spaces, or an unambiguous beginning.</summary>
        CategoryDef FindDebugCategory(string typed)
        {
            string t = AnswerMatcher.Plain(typed);
            var starting = new List<CategoryDef>();
            foreach (var c in new List<CategoryDef>(board.Data.categories) { CasinoCategory })
            {
                if (c.Kind == TileKind.Start) continue;
                if (typed == c.name) return c; // "?"
                if (t.Length == 0) continue;
                string id = AnswerMatcher.Plain(c.id), name = AnswerMatcher.Plain(c.name);
                if (id == t || name == t) return c;
                if (id.StartsWith(t, StringComparison.Ordinal) || name.StartsWith(t, StringComparison.Ordinal)) starting.Add(c);
            }
            return starting.Count == 1 ? starting[0] : null;
        }

        /// <summary>Runs a console command. Returns what went wrong, or null when it worked.</summary>
        public string DebugCommand(string command)
        {
            command = command.Trim();
            string plain = AnswerMatcher.Plain(command);
            if (plain == "podsumowanie")
            {
                shownStats = GameStats.CreateExample(id => board.Data.GetCategory(id)?.name ?? id);
                Notify();
                return null;
            }
            if (plain == "pytania") return ContentLeft();
            if (plain == "nowepytania")
            {
                used.Clear();
                return "Wszystkie pytania wróciły do puli. " + ContentLeft();
            }
            if (plain == "statystyki")
            {
                if (teams.Count == 0) return "Statystyki będą po starcie gry (przykład: podsumowanie)";
                if (Phase != TurnPhase.GameOver) stats.Snapshot(teams, Round, Time.realtimeSinceStartup);
                shownStats = Phase == TurnPhase.GameOver ? null : stats;
                Notify();
                return null;
            }
            if (int.TryParse(command, out int steps))
                return DebugMove(steps) ? null : "Ruch działa tylko przed rzutem kostką (liczba większa od 0)";

            int number = 0;
            int space = command.LastIndexOf(' ');
            // "quiz 2026" is a whole name, "familiada 5" is a name and a number
            if (space > 0 && FindDebugCategory(command) == null && int.TryParse(command.Substring(space + 1), out number)) command = command.Substring(0, space).Trim();
            var category = FindDebugCategory(command);
            // A topic of The Floor, e.g. "aktorzy"
            string floorTopic = category != null ? null : Array.Find(config.floorTopics, t => AnswerMatcher.Plain(t) == AnswerMatcher.Plain(command));
            if (floorTopic != null) category = board.Data.GetCategory(config.floorCategoryId);
            if (category == null) return $"Nie znam kategorii: {command.Replace("<", "").Replace(">", "")}";
            if (number != 0)
            {
                if (category.id != config.familiadaCategoryId) return "Numer pytania działa tylko w familiadzie";
                if (number < 1 || number > config.familiadaQuestions.Length) return $"Familiada ma pytania 1–{config.familiadaQuestions.Length}";
            }
            if (Phase is TurnPhase.Rolling or TurnPhase.Moving) return "Poczekaj, aż pionek skończy ruch";
            if (Phase == TurnPhase.Setup && !StartGame()) return "Nie udało się zacząć gry";

            bool common = Array.IndexOf(config.commonCategoryIds, category.id) >= 0;
            // Replacing the real round between turns: the game then goes on to the next round as usual
            bool replacesCommon = common && !debugCategory && Phase is (TurnPhase.CommonChoice or TurnPhase.CommonRound);
            AbortCurrentStage();
            debugCategory = !replacesCommon;
            if (common)
            {
                CommonChooser = PickCommonChooser();
                StartCommonCategory(category, number);
                if (floorTopic != null) { SetFloorTopic(floorTopic); Notify(); }
            }
            else if (category == CasinoCategory)
            {
                InCasino = true;
                StartCasino();
            }
            else
            {
                LandedViaMystery = category.Kind == TileKind.Mystery;
                LandedCategory = category;
                if (LandedViaMystery) StartMysteryChoice();
                else StartLandedCategory();
            }
            ShowNotice($"DEBUG: {category.name}", 1.5f);
            return null;
        }

        void AbortCurrentStage()
        {
            stats.DropCategory();
            shownStats = null;
            Winner = -1;
            StopAllCoroutines(); // a move waiting for a decision (path, shop, casino, crown)
            board.SetHighlighted(null);
            PathOptions = null;
            StepsLeft = 0;
            LayoutPawns(snap: true);
            ClearTheft();
            GiveBackEnglish();
            InCasino = false;
            InShop = false;
            LandedCategory = null;
            LandedViaMystery = false;
            mysteryOptions.Clear();
            LandedViaItem = false;
            ActiveRule = null;
            ChosenTopic = null;
            topics = null;
            ResetWords(false);
            ClearFilms();
            Quiz = null;
            Roulette = null;
            Familiada = null;
            FloorDuel = null;
            FloorTopic = null;
            floorOptions.Clear();
            KwStage = KtoWiecejStage.PickTeam;
            CommonCategory = null;
            commonOptions.Clear();
            CommonChooser = -1;
            foreach (var t in teams) t.lastGain = 0;
            cameraRig?.SetFollow(pawns[ActiveTeam].transform);
        }

        public bool ChoosePath(int option, int team = HostTeam)
        {
            if (Phase != TurnPhase.ChoosingPath || !IsAllowed(team)) return false;
            if (PathOptions == null || option < 0 || option >= PathOptions.Length) return false;
            chosenPath = option;
            return true;
        }

        // Shop

        public bool InShop { get; private set; }
        public int ShopTile { get; private set; } = -1;
        static readonly CategoryDef ShopCategory = new() { id = "shop", name = "Sklep", color = "#2E86C1", kind = "shop" };

        /// <summary>Last shopkeeper line and where it was said (tile id).</summary>
        public string SpeechText { get; private set; }
        public int SpeechTile { get; private set; } = -1;
        public bool SpeechVisible => SpeechText != null && Time.time < speechUntil;
        float speechUntil;
        int shopDecision = -1;

        public bool EnterShop(bool enter, int team = HostTeam)
        {
            if (Phase != TurnPhase.ShopOffer || !IsAllowed(team)) return false;
            shopDecision = enter ? 1 : 0;
            return true;
        }

        public bool LeaveShop(int team = HostTeam)
        {
            if (Phase != TurnPhase.Shop || !IsAllowed(team)) return false;
            Say(config.shopLinesExit, ShopTile);
            Phase = TurnPhase.Settled;
            EndTurn(team);
            return true;
        }

        /// <summary>An item with many uses can be bought again only when it is used up.</summary>
        public bool AlreadyOwns(int team, int index) => config.shopItems[index].ManyUses && teams[team].items[index] > 0;

        // Takes one use away. An item with many uses counts as used the first time.
        void SpendItem(int team, int index)
        {
            var item = config.shopItems[index];
            if (!item.ManyUses || teams[team].items[index] == item.uses) stats.Teams[team].itemsUsed++;
            teams[team].items[index]--;
        }

        public bool BuyItem(int index, int team = HostTeam)
        {
            if (Phase != TurnPhase.Shop || !IsAllowed(team)) return false;
            if (index < 0 || index >= config.shopItems.Length) return false;
            var item = config.shopItems[index];
            var st = teams[ActiveTeam];
            if (AlreadyOwns(ActiveTeam, index))
            {
                ShowNotice($"{item.name}: już to macie (zostało użyć: {st.items[index]})", 2.5f);
                return false;
            }
            if (st.chips < item.price)
            {
                ShowNotice($"Za mało żetonów na: {item.name} ({st.chips}/{item.price})", 2.5f);
                return false;
            }
            st.chips -= item.price;
            st.items[index] += Mathf.Max(1, item.uses);
            stats.Teams[ActiveTeam].itemsBought++;
            stats.Teams[ActiveTeam].spentInShop += item.price;
            Say(config.shopLinesBuy, ShopTile);
            Debug.Log($"[TurnManager] {config.teams[ActiveTeam].name} kupuje {item.name} za {item.price} (zostało {st.chips})");
            Notify();
            return true;
        }

        /// <summary>The active team owns the item and this is the moment to use it.</summary>
        public bool CanUseItem(int index) => CanUseItem(index, ActiveTeam);

        /// <summary>This team owns the item and this is the moment to use it. Only SpeakEnglish works in the other team's turn.</summary>
        public bool CanUseItem(int index, int team)
        {
            if (index < 0 || index >= config.shopItems.Length || teams[team].items[index] <= 0) return false;
            if (config.shopItems[index].effect == ItemEffect.SpeakEnglish)
            {
                for (int i = 0; i < teams.Count; i++) if (i != team && CanSendEnglish(i)) return true;
                return false;
            }
            if (team != ActiveTeam) return false;
            return config.shopItems[index].effect switch
            {
                ItemEffect.SwapCategory => CanSwapCategory,
                ItemEffect.StealChips or ItemEffect.StealCrown => false, // offered while passing an opponent
                ItemEffect.SwapPlaces => Phase == TurnPhase.WaitingForRoll && pawns.Exists(p => p.TileId != pawns[ActiveTeam].TileId),
                _ => Phase == TurnPhase.WaitingForRoll,
            };
        }

        /// <summary>The active team landed on a category and has not started playing it yet.</summary>
        public bool CanSwapCategory
        {
            get
            {
                if (LandedCategory == null || LandedCategory.Kind == TileKind.Start || InCasino || InShop) return false;
                return Phase switch
                {
                    TurnPhase.Landed => drawnWords.Count == 0, // not after seeing the words
                    TurnPhase.Challenge => true,
                    TurnPhase.PointsEntry => true,
                    TurnPhase.Quiz => Quiz.Stage == QuizStage.Intro,
                    // Categories without a timer wait for the score right after landing
                    TurnPhase.Scoring => ActiveRule != null && ActiveRule.timeSeconds <= 0 && drawnWords.Count == 0,
                    _ => false,
                };
            }
        }

        /// <summary>Index of an owned category swap item that can be used right now, or -1.</summary>
        public int UsableSwapItem => teams.Count == 0 ? -1
            : Array.FindIndex(config.shopItems, i => i.effect == ItemEffect.SwapCategory && CanUseItem(Array.IndexOf(config.shopItems, i)));

        bool SwapCategory(int index)
        {
            // Every category that can be met on the board, except the current one
            var pool = BoardCategories().FindAll(c => c.id != LandedCategory.id);
            if (pool.Count == 0) return false;

            string from = LandedCategory.name;
            SpendItem(ActiveTeam, index);
            LandedCategory = pool[UnityEngine.Random.Range(0, pool.Count)];
            LandedViaMystery = false;
            LandedViaItem = true;
            ShowNotice($"{config.shopItems[index].name}: {from} → {LandedCategory.name}", 3.5f);
            StartLandedCategory();
            return true;
        }

        /// <summary>Uses an owned item: before rolling, or after landing for a category swap. Target is ignored for items used on yourself.</summary>
        public bool UseItem(int index, int target, int team = HostTeam)
        {
            int user = team == HostTeam ? ActiveTeam : team;
            if (!CanUseItem(index, user)) return false;
            var item = config.shopItems[index];
            if (item.effect == ItemEffect.SwapCategory) return SwapCategory(index);
            if (!item.targetsOpponent) target = user;
            else if (target < 0 || target >= teams.Count || target == user) return false;

            var t = teams[target];
            switch (item.effect)
            {
                case ItemEffect.SlowDown: t.slowTurns += item.turns; t.slowAmount = item.amount; break;
                case ItemEffect.SpeedUp: t.speedTurns += item.turns; t.speedAmount = item.amount; break;
                case ItemEffect.OnlyOneStep: t.oneStepTurns += item.turns; break;
                case ItemEffect.ForceCategory: t.forcedCategory = true; break;
                case ItemEffect.SpeakEnglish:
                    if (!CanSendEnglish(target)) return false;
                    if (target == ActiveTeam && CategoryNotStarted) BeginEnglish();
                    else t.english++; // waits for the next category
                    break;
                case ItemEffect.SwapPlaces:
                    if (pawns[user].TileId == pawns[target].TileId) return false; // nothing to trade
                    SwapPlaces(user, target);
                    break;
            }
            SpendItem(user, index);
            string who = config.teams[user].name;
            ShowNotice(target == user ? $"{who} używa: {item.name}!" : $"{who} {(item.effect == ItemEffect.SwapPlaces ? "używa" : "rzuca")}: {item.name} → {config.teams[target].name}!", 3.5f);
            Debug.Log($"[TurnManager] {who} używa {item.name} na {config.teams[target].name}");
            Notify();
            return true;
        }

        /// <summary>Short list of what is affecting a team, e.g. "Gówno −1 (2 tury)".</summary>
        public string EffectsSummary(int team)
        {
            var t = teams[team];
            var parts = new List<string>();
            string Name(ItemEffect e) { var it = Array.Find(config.shopItems, i => i.effect == e); return it?.name ?? e.ToString(); }
            if (t.oneStepTurns > 0) parts.Add($"{Name(ItemEffect.OnlyOneStep)} ({t.oneStepTurns} {Tury(t.oneStepTurns)})");
            if (t.slowTurns > 0) parts.Add($"{Name(ItemEffect.SlowDown)} −{t.slowAmount} ({t.slowTurns} {Tury(t.slowTurns)})");
            if (t.speedTurns > 0) parts.Add($"{Name(ItemEffect.SpeedUp)} +{t.speedAmount} ({t.speedTurns} {Tury(t.speedTurns)})");
            if (t.forcedCategory) parts.Add(Name(ItemEffect.ForceCategory));
            if (t.english > 0) parts.Add(Name(ItemEffect.SpeakEnglish) + (t.english > 1 ? $" ×{t.english}" : ""));
            return string.Join(", ", parts);
        }

        // Each pawn also takes over the direction the other one was going in
        void SwapPlaces(int a, int b)
        {
            (pawns[a].TileId, pawns[b].TileId) = (pawns[b].TileId, pawns[a].TileId);
            (pawns[a].Offset, pawns[b].Offset) = (pawns[b].Offset, pawns[a].Offset);
            (cameFrom[a], cameFrom[b]) = (cameFrom[b], cameFrom[a]);
            foreach (int i in new[] { a, b })
                StartCoroutine(pawns[i].HopTo(board.GetTileTop(pawns[i].TileId) + pawns[i].Offset, 0.8f, 3f));
        }

        // Theft while passing an opponent: the team decides on its phone, the host says whether it worked

        /// <summary>The team being robbed, or -1.</summary>
        public int TheftVictim { get; private set; } = -1;
        /// <summary>Shop item picked for the theft, -1 = still choosing.</summary>
        public int TheftItem { get; private set; } = -1;
        const int NoTheft = -2;
        int theftChoice = -1, theftVerdict = -1;

        /// <summary>The active team owns this theft item and the victim has something to take.</summary>
        public bool CanSteal(int index)
        {
            if (TheftVictim < 0 || index < 0 || index >= config.shopItems.Length || teams[ActiveTeam].items[index] <= 0) return false;
            return config.shopItems[index].effect switch
            {
                ItemEffect.StealChips => teams[TheftVictim].chips > 0,
                ItemEffect.StealCrown => teams[TheftVictim].crowns > 0,
                _ => false,
            };
        }

        /// <summary>What a theft with this item takes, e.g. "50 żetonów".</summary>
        public string TheftLoot(int index) => config.shopItems[index].effect == ItemEffect.StealCrown
            ? "koronę" : $"żetony: {Mathf.Min(config.shopItems[index].amount, teams[TheftVictim].chips)}";

        /// <summary>index: shop item to use, or a negative number to go on without stealing.</summary>
        public bool ChooseTheft(int index, int team = HostTeam)
        {
            if (Phase != TurnPhase.TheftOffer || !IsAllowed(team) || theftChoice != -1) return false;
            if (index >= 0 && !CanSteal(index)) return false;
            theftChoice = index < 0 ? NoTheft : index;
            return true;
        }

        public bool JudgeTheft(bool success, int team = HostTeam)
        {
            if (Phase != TurnPhase.TheftJudge || team != HostTeam || theftVerdict >= 0) return false;
            theftVerdict = success ? 1 : 0;
            return true;
        }

        void ClearTheft()
        {
            TheftVictim = -1;
            TheftItem = -1;
            theftChoice = -1;
            theftVerdict = -1;
        }

        IEnumerator TheftRoutine(int victim)
        {
            ClearTheft();
            TheftVictim = victim;
            bool any = false;
            for (int i = 0; i < config.shopItems.Length; i++) any |= CanSteal(i);
            if (!any) { ClearTheft(); yield break; }

            LayoutPawns(snap: false); // side by side
            Phase = TurnPhase.TheftOffer;
            Notify();
            while (theftChoice == -1) yield return null;
            if (theftChoice >= 0)
            {
                TheftItem = theftChoice;
                Phase = TurnPhase.TheftJudge;
                Notify();
                while (theftVerdict < 0) yield return null;
                ApplyTheft(theftVerdict == 1);
                Phase = TurnPhase.Moving;
                ClearTheft();
                Notify();
                yield return new WaitForSeconds(1.5f);
            }
            Phase = TurnPhase.Moving;
            ClearTheft();
            Notify();
        }

        // A failed theft takes a use away too
        void ApplyTheft(bool success)
        {
            var item = config.shopItems[TheftItem];
            var thief = teams[ActiveTeam];
            var victim = teams[TheftVictim];
            string who = config.teams[ActiveTeam].name, whom = config.teams[TheftVictim].name;
            var counted = stats.Teams[ActiveTeam];
            counted.theftsTried++;
            if (success) counted.theftsDone++;
            SpendItem(ActiveTeam, TheftItem);
            string left = item.ManyUses ? $"   ·   {item.name}: zostało użyć {thief.items[TheftItem]}" : "";
            if (!success) ShowNotice($"{item.name}: kradzież się nie udała!{(item.ManyUses ? $" Zostało użyć: {thief.items[TheftItem]}" : "")}", 3f);
            else if (item.effect == ItemEffect.StealCrown)
            {
                victim.crowns--;
                thief.crowns++;
                counted.crownsStolen++;
                ShowNotice($"{who} kradną KORONĘ! ({whom} mają teraz: {victim.crowns})", 3.5f);
            }
            else
            {
                int loot = Mathf.Min(item.amount, victim.chips);
                AddChips(TheftVictim, -loot);
                AddChips(ActiveTeam, loot);
                counted.chipsStolen += loot;
                ShowNotice($"{who} kradną żetony: {loot} ({whom} mają teraz: {victim.chips}){left}", 3.5f);
            }
            Debug.Log($"[TurnManager] {who} → {whom}, {item.name}: {(success ? "udane" : "nieudane")}");
        }

        static string Tury(int n) => n == 1 ? "tura" : n % 10 is >= 2 and <= 4 && (n % 100 < 12 || n % 100 > 14) ? "tury" : "tur";

        /// <summary>How many of this item the team has; the uses left do not matter.</summary>
        public int ItemCount(int team, int index) => config.shopItems[index].ManyUses ? Mathf.Min(1, teams[team].items[index]) : teams[team].items[index];

        public int ItemCount(int team)
        {
            int n = 0;
            for (int i = 0; i < config.shopItems.Length; i++) n += ItemCount(team, i);
            return n;
        }

        // Applies item effects to a roll; each active effect uses up one turn
        int ModifiedSteps(int team, int roll, out string why)
        {
            var t = teams[team];
            var notes = new List<string>();
            int steps = roll;
            if (t.slowTurns > 0) { steps -= t.slowAmount; t.slowTurns--; notes.Add($"{ItemName(ItemEffect.SlowDown)} −{t.slowAmount}"); }
            if (t.speedTurns > 0) { steps += t.speedAmount; t.speedTurns--; notes.Add($"{ItemName(ItemEffect.SpeedUp)} +{t.speedAmount}"); }
            if (t.oneStepTurns > 0) { steps = 1; t.oneStepTurns--; notes.Clear(); notes.Add($"{ItemName(ItemEffect.OnlyOneStep)}: tylko 1 pole"); }
            steps = Mathf.Max(0, steps);
            why = notes.Count > 0 ? $"Wyrzucone {roll} → {steps} pól ({string.Join(", ", notes)})" : null;
            return steps;
        }

        string ItemName(ItemEffect e) => Array.Find(config.shopItems, i => i.effect == e)?.name ?? e.ToString();

        void Say(string[] pool, int tile)
        {
            if (pool == null || pool.Length == 0) return;
            string line = pool[UnityEngine.Random.Range(0, pool.Length)];
            if (pool.Length > 1 && line == SpeechText) line = pool[(Array.IndexOf(pool, line) + 1) % pool.Length];
            SpeechText = line;
            SpeechTile = tile;
            speechUntil = Time.time + config.shopkeeperLineSeconds;
            Notify();
        }

        public bool EnterCasino(bool enter, int team = HostTeam)
        {
            if (Phase != TurnPhase.CasinoOffer || !IsAllowed(team)) return false;
            casinoDecision = enter ? 1 : 0;
            return true;
        }

        /// <summary>True while the active team plays in a casino this turn.</summary>
        public bool InCasino { get; private set; }

        static readonly CategoryDef CasinoCategory = new() { id = "casino", name = "Kasyno", color = "#D4A017", kind = "casino" };

        readonly List<CategoryDef> casinoGames = new();
        /// <summary>Games the active team can pick after entering a casino.</summary>
        public IReadOnlyList<CategoryDef> CasinoGames => casinoGames;

        public bool ChooseCasinoGame(int option, int team = HostTeam)
        {
            if (Phase != TurnPhase.CasinoGame || !IsAllowed(team)) return false;
            if (option < 0 || option >= casinoGames.Count) return false;
            LandedCategory = casinoGames[option];
            if (LandedCategory.id == config.rouletteCategoryId)
            {
                Roulette = new RouletteGame(new[] { ActiveTeam }, config.rouletteSpins);
                Phase = TurnPhase.Roulette;
            }
            else Phase = TurnPhase.PointsEntry; // played at the table
            Debug.Log($"[TurnManager] Kasyno: {config.teams[ActiveTeam].name} gra w {LandedCategory.name}");
            Notify();
            return true;
        }

        // Roulette: everyone in the common round, only the active team in a casino

        /// <summary>Names of the gambling games, for the summary: Black Jack, poker, roulette.</summary>
        public List<string> GamblingNames()
        {
            var names = new List<string>();
            var ids = new List<string>(config.pointsEntryCategoryIds) { config.rouletteCategoryId };
            foreach (string id in ids)
            {
                string name = board.Data.GetCategory(id)?.name;
                if (name != null && !names.Contains(name)) names.Add(name);
            }
            return names;
        }

        /// <summary>The running roulette game, or null.</summary>
        public RouletteGame Roulette { get; private set; }

        public bool RouletteBet(string id, int amount, int team)
        {
            if (Roulette == null || team < 0 || team >= teams.Count || !Roulette.Place(team, id, amount, teams[team].chips)) return false;
            Notify();
            return true;
        }

        public bool RouletteUndo(int team)
        {
            if (Roulette == null || !Roulette.Undo(team)) return false;
            Notify();
            return true;
        }

        public bool RouletteClear(int team)
        {
            if (Roulette == null || !Roulette.Clear(team)) return false;
            Notify();
            return true;
        }

        /// <summary>A team confirms its bets; the ball starts when every team that has chips is ready.</summary>
        public bool RouletteReady(bool ready, int team)
        {
            if (Roulette == null || !Roulette.SetReady(team, ready)) return false;
            bool all = true;
            foreach (int t in Roulette.Players) if (teams[t].chips > 0 && !Roulette.IsReady(t)) all = false;
            if (ready && all) StartRouletteSpin();
            Notify();
            return true;
        }

        /// <summary>Host: spins without waiting for the remaining teams, or moves on after the result.</summary>
        public bool AdvanceRoulette(int team = HostTeam)
        {
            if (Roulette == null || team != HostTeam || Roulette.Stage == RouletteStage.Spinning) return false;
            if (Roulette.Stage == RouletteStage.Betting) StartRouletteSpin();
            else if (!Roulette.LastSpin)
            {
                Roulette.NextSpin();
                foreach (var t in teams) t.lastGain = 0;
            }
            else
            {
                Roulette = null;
                if (Phase == TurnPhase.CommonRound) return FinishCommonRound();
                Phase = TurnPhase.Settled;
                return EndTurn();
            }
            Notify();
            return true;
        }

        void StartRouletteSpin()
        {
            foreach (var t in teams) t.lastGain = 0;
            Roulette.StartSpin(teams, UnityEngine.Random.Range(0, RouletteTable.Numbers), Time.time);
        }

        public bool BuyCrown(bool buy, int team = HostTeam)
        {
            if (Phase != TurnPhase.CrownOffer || !IsAllowed(team)) return false;
            crownDecision = buy ? 1 : 0;
            return true;
        }

        public string CurrentChallenge { get; private set; }
        public int ChallengeSwaps { get; private set; }

        // Swapping costs a drink, handled at the table
        public bool SwapChallenge(int team = HostTeam)
        {
            if (Phase != TurnPhase.Challenge || !IsAllowed(team)) return false;
            CurrentChallenge = DrawChallenge(CurrentChallenge);
            ChallengeSwaps++;
            Notify();
            return true;
        }

        public bool ResolveChallenge(bool success, int team = HostTeam)
        {
            if (Phase != TurnPhase.Challenge || team != HostTeam || EnglishLock > 0) return false;
            int before = teams[ActiveTeam].chips;
            AddChips(ActiveTeam, success ? config.challengePoints : -config.challengePoints, LandedCategory);
            teams[ActiveTeam].lastGain = teams[ActiveTeam].chips - before;
            Phase = TurnPhase.Settled;
            Debug.Log($"[TurnManager] Wyzwanie '{CurrentChallenge}': {(success ? "podołali" : "nie podołali")} → {teams[ActiveTeam].lastGain}");
            Notify();
            return true;
        }

        string DrawChallenge(string exclude)
        {
            var list = new List<string>();
            foreach (var c in config.challenges) if (!string.IsNullOrWhiteSpace(c)) list.Add(c.Trim());
            if (list.Count > 1) list.Remove(exclude);
            return list.Count > 0 ? list[UnityEngine.Random.Range(0, list.Count)] : "(brak wyzwań w GameConfig)";
        }

        // Free points entry: positive adds, negative subtracts
        public bool SubmitPoints(int delta, int team = HostTeam)
        {
            if (Phase != TurnPhase.PointsEntry || team != HostTeam || EnglishLock > 0) return false;
            int before = teams[ActiveTeam].chips;
            AddChips(ActiveTeam, delta, LandedCategory);
            teams[ActiveTeam].lastGain = teams[ActiveTeam].chips - before;
            Phase = TurnPhase.Settled;
            Debug.Log($"[TurnManager] {config.teams[ActiveTeam].name}: {LandedCategory?.name} {delta:+#;-#;0} żetonów (razem {teams[ActiveTeam].chips})");
            Notify();
            return true;
        }

        // Quiz 2026: the active team puts photos on a timeline

        /// <summary>The running quiz, or null. Stays until the end of the turn, so its result can be seen.</summary>
        public TimelineQuiz Quiz { get; private set; }
        public bool QuizMonthsVisible => Quiz != null && (config.quizShowMonths || Quiz.Stage == QuizStage.Done);

        void StartQuiz()
        {
            string folder = System.IO.Path.Combine(Application.streamingAssetsPath, "Quiz2026");
            var events = new List<QuizEvent>();
            foreach (var e in config.quizEvents)
                if (e.month is >= 1 and <= 12 && !string.IsNullOrWhiteSpace(e.image) && System.IO.File.Exists(System.IO.Path.Combine(folder, e.image))) events.Add(e);

            Quiz = new TimelineQuiz(config.quizPhotos, taken =>
            {
                // No repeats until every photo has been shown; then only the months that ran out start again
                var open = events.FindAll(e => !taken.Contains(e.month));
                if (open.Count == 0) return null;
                var free = open.FindAll(e => !used.Quiz.Contains(e.image));
                if (free.Count == 0)
                {
                    foreach (var e in open) used.Quiz.Remove(e.image);
                    free = open;
                }
                var picked = free[UnityEngine.Random.Range(0, free.Count)];
                used.Quiz.Add(picked.image);
                return new QuizCard { Event = picked, Path = System.IO.Path.Combine(folder, picked.image) };
            });
            if (Quiz.Stage != QuizStage.Done) { Phase = TurnPhase.Quiz; return; }
            Quiz = null;
            Phase = TurnPhase.PointsEntry; // no photos: the host enters the points
            ShowNotice("Quiz 2026: brak zdjęć w GameConfig", 6f);
            Debug.LogWarning("[TurnManager] Quiz 2026: za mało zdjęć w GameConfig → Quiz Events");
        }

        /// <summary>Starts placing the next photo. number: Quiz.Number the tap was made for.</summary>
        public bool QuizNext(int number, int team = HostTeam)
        {
            if (Phase != TurnPhase.Quiz || !IsAllowed(team) || number != Quiz.Number || EnglishLock > 0 || !Quiz.Next()) return false;
            Notify();
            return true;
        }

        /// <summary>slot: how many events on the timeline are earlier.</summary>
        public bool QuizPlace(int number, int slot, int team = HostTeam)
        {
            if (Phase != TurnPhase.Quiz || !IsAllowed(team) || number != Quiz.Number || !Quiz.Place(slot)) return false;
            if (Quiz.LastCorrect)
            {
                AddChips(ActiveTeam, config.quizPoints, LandedCategory);
                teams[ActiveTeam].lastGain = Quiz.Correct * config.quizPoints;
            }
            if (Quiz.Stage == QuizStage.Done) Phase = TurnPhase.Settled;
            Debug.Log($"[TurnManager] Quiz 2026: '{Quiz.Current.Event.caption}' {(Quiz.LastCorrect ? "dobrze" : "źle")} ({Quiz.Placed}/{Quiz.Photos})");
            Notify();
            return true;
        }

        public bool ChooseTopic(int option, int team = HostTeam)
        {
            if (Phase != TurnPhase.Landed || !NeedsTopic || !IsAllowed(team)) return false;
            if (option < 0 || option >= topics.Length) return false;
            ChosenTopic = topics[option];
            if (ActiveRule.timeSeconds <= 0) Phase = TurnPhase.Scoring;
            Debug.Log($"[TurnManager] {config.teams[ActiveTeam].name} wybiera kategorię pytań: {ChosenTopic}");
            Notify();
            return true;
        }

        // Film: the opposing team gets two titles from one streaming service on its phone and plays them

        readonly List<string> drawnFilms = new();
        /// <summary>Titles of this turn; secret for the guessing team until the points are given.</summary>
        public IReadOnlyList<string> DrawnFilms => drawnFilms;
        public string FilmPlatform { get; private set; } = "";
        /// <summary>Team that plays the films for the active team.</summary>
        public int FilmHost => turnOrder[(turnPos + 1) % turnOrder.Count];
        /// <summary>The titles are drawn and the team is still guessing.</summary>
        public bool FilmsRunning => drawnFilms.Count > 0 && Phase is (TurnPhase.Landed or TurnPhase.Timing or TurnPhase.Scoring);

        /// <summary>Other titles, e.g. when a film is no longer available. Only the team that plays them may ask.</summary>
        public bool RedrawFilms(int team = HostTeam)
        {
            if (!FilmsRunning || (team != HostTeam && team != FilmHost)) return false;
            DrawFilms(ActiveRule.maxAnswers);
            Notify();
            return true;
        }

        void ClearFilms()
        {
            drawnFilms.Clear();
            FilmPlatform = "";
        }

        // All titles from one platform; no repeats until that is no longer possible
        void DrawFilms(int count)
        {
            ClearFilms();
            if (TryDrawFilms(count)) return;
            used.Films.Clear();
            TryDrawFilms(count);
        }

        bool TryDrawFilms(int count)
        {
            var free = new List<FilmEntry>();
            foreach (var f in config.films)
                if (!string.IsNullOrWhiteSpace(f.title) && f.platforms != null && !used.Films.Contains(f.title)) free.Add(f);
            Shuffle(free);
            // Near the end of the list films with few possible partners go first, so that none is left alone
            int Partners(FilmEntry film) => free.FindAll(f => f != film && Array.Exists(f.platforms, x => Array.IndexOf(film.platforms, x) >= 0)).Count;
            var order = new List<FilmEntry>(free);
            if (free.Count <= 20)
            {
                var partners = new Dictionary<FilmEntry, int>();
                foreach (var f in free) partners[f] = Partners(f);
                order.Sort((x, y) => partners[x].CompareTo(partners[y]));
            }
            foreach (var first in order)
            {
                var platforms = new List<string>(first.platforms);
                Shuffle(platforms);
                foreach (var platform in platforms)
                {
                    var same = free.FindAll(f => f != first && Array.IndexOf(f.platforms, platform) >= 0);
                    if (same.Count < count - 1) continue;
                    if (free.Count <= 20) same.Sort((x, y) => Partners(x).CompareTo(Partners(y)));
                    FilmPlatform = platform;
                    drawnFilms.Add(first.title);
                    for (int i = 0; i < count - 1; i++) drawnFilms.Add(same[i].title);
                    foreach (var title in drawnFilms) used.Films.Add(title);
                    return true;
                }
            }
            return false;
        }

        // Drawn words (Znane osoby): the team picks the source, then taps "ready" to see the words and start the timer

        public WordSource Words { get; private set; }
        /// <summary>Words of this turn, empty until the team is ready.</summary>
        public IReadOnlyList<string> DrawnWords => drawnWords;
        /// <summary>Id of the phone that shows the words, so teammates' phones do not give them away.</summary>
        public string WordsDevice { get; private set; } = "";
        readonly List<string> drawnWords = new();

        void ResetWords(bool offerChoice)
        {
            drawnWords.Clear();
            WordsDevice = "";
            Words = offerChoice ? WordSource.Choosing : WordSource.None;
        }

        /// <summary>Points for one answer in the category being played; words drawn by the game give fewer than the card.</summary>
        public int PointsPerAnswer => ActiveRule == null ? config.chipsPerCorrectAnswer
            : Words == WordSource.Drawn ? config.drawnWordsPoints : ActiveRule.pointsPerAnswer;

        /// <summary>
        /// Drawn words show up at once on the phone that chose them; the timer waits for StartTimer.
        /// Can be changed to the card until then, e.g. when the phone stops working.
        /// </summary>
        public bool ChooseWordSource(bool drawn, int team = HostTeam, string device = "")
        {
            if (Phase != TurnPhase.Landed || Words == WordSource.None || !IsAllowed(team)) return false;
            if (drawn && Words == WordSource.Drawn) return false;
            Words = drawn ? WordSource.Drawn : WordSource.Card;
            drawnWords.Clear();
            WordsDevice = drawn ? device : "";
            if (drawn) DrawWords(ActiveRule.maxAnswers);
            else if (ActiveRule.timeSeconds <= 0) Phase = TurnPhase.Scoring;
            Notify();
            return true;
        }

        /// <summary>Moves the drawn words to the phone of the player who explains.</summary>
        public bool ShowWordsOn(string device, int team)
        {
            if (Words != WordSource.Drawn || team != ActiveTeam || string.IsNullOrEmpty(device)) return false;
            WordsDevice = device;
            Notify();
            return true;
        }

        // No repeats until the whole list has been used
        void DrawWords(int count)
        {
            var all = new List<string>();
            foreach (var w in config.drawnWords)
                if (!string.IsNullOrWhiteSpace(w) && !all.Contains(w.Trim())) all.Add(w.Trim());
            count = Mathf.Min(count, all.Count);
            Shuffle(all);
            foreach (var w in all) if (drawnWords.Count < count && used.Words.Add(w)) drawnWords.Add(w);
            if (drawnWords.Count == count) return;
            used.Words.Clear();
            foreach (var w in drawnWords) used.Words.Add(w);
            foreach (var w in all) if (drawnWords.Count < count && used.Words.Add(w)) drawnWords.Add(w);
        }

        public bool StartTimer(int team = HostTeam)
        {
            if (Phase != TurnPhase.Landed || ActiveRule == null || NeedsTopic || Words == WordSource.Choosing || EnglishLock > 0) return false;
            if (Words == WordSource.Drawn)
            {
                // The explaining player starts from the phone, but only once the words are visible somewhere
                if (!IsAllowed(team) || WordsDevice.Length == 0) return false;
            }
            else if (team != HostTeam || ActiveRule.timeSeconds <= 0) return false;
            timerEnd = Time.time + ActiveRule.timeSeconds;
            Phase = ActiveRule.timeSeconds > 0 ? TurnPhase.Timing : TurnPhase.Scoring;
            Notify();
            return true;
        }

        public bool StopTimer(int team = HostTeam)
        {
            if (Phase != TurnPhase.Timing || team != HostTeam) return false;
            Phase = TurnPhase.Scoring;
            Notify();
            return true;
        }

        // Ruled categories: answers counted after the timer; others: placeholder entry
        public bool SubmitCategoryResult(int correctAnswers, int team = HostTeam)
        {
            if (team != HostTeam || EnglishLock > 0) return false;
            if (ActiveRule != null ? Phase != TurnPhase.Scoring : Phase != TurnPhase.Landed) return false;
            int max = ActiveRule?.maxAnswers ?? config.maxCorrectAnswersPlaceholder;
            int perAnswer = PointsPerAnswer;
            correctAnswers = Mathf.Clamp(correctAnswers, 0, max);
            int gain = correctAnswers * perAnswer;
            AddChips(ActiveTeam, gain, LandedCategory);
            teams[ActiveTeam].lastGain = gain;
            Phase = TurnPhase.Settled;
            Debug.Log($"[TurnManager] {config.teams[ActiveTeam].name}: {correctAnswers} poprawnych → +{gain} żetonów (razem {teams[ActiveTeam].chips})");
            Notify();
            return true;
        }

        public void AdjustChips(int teamIndex, int delta)
        {
            if (teamIndex < 0 || teamIndex >= teams.Count) return;
            int before = teams[teamIndex].chips;
            AddChips(teamIndex, delta);
            stats.Teams[teamIndex].corrections += teams[teamIndex].chips - before;
            turnEndAt = -1f; // time to see the correction
            ShowNotice($"Mistrz gry: {config.teams[teamIndex].name} {(delta >= 0 ? "+" : "")}{delta} żetonów", 1.5f);
        }

        public bool EndTurn(int team = HostTeam)
        {
            bool canEnd = Phase == TurnPhase.Settled || (Phase == TurnPhase.Landed && !LandedNeedsResult);
            if (!canEnd || !IsAllowed(team)) return false;
            if (Phase == TurnPhase.Settled && LandedCategory != null && LandedCategory != ShopCategory)
                stats.EndCategory(LandedCategory.name, new[] { ActiveTeam }, common: false);
            LandedCategory = null;
            InEnglish = false;
            ActiveRule = null;
            LandedViaMystery = false;
            ChosenTopic = null;
            topics = null;
            ResetWords(false);
            ClearFilms();
            Quiz = null;
            teams[ActiveTeam].lastGain = 0;
            if (debugCategory) turnPos--; // the same team still has its turn
            debugCategory = false;
            if (turnPos + 1 >= turnOrder.Count)
            {
                StartCommonChoice();
                return true;
            }
            turnPos++;
            Phase = TurnPhase.WaitingForRoll;
            cameraRig?.SetFollow(pawns[ActiveTeam].transform);
            Notify();
            return true;
        }

        public bool ChooseCommonCategory(int option, int team = HostTeam)
        {
            if (Phase != TurnPhase.CommonChoice) return false;
            if (team != HostTeam && team != CommonChooser) return false;
            if (option < 0 || option >= commonOptions.Count) return false;
            lastCommonId = commonOptions[option].id;
            StartCommonCategory(commonOptions[option]);
            return true;
        }

        void StartCommonCategory(CategoryDef category, int familiadaNumber = 0)
        {
            CommonCategory = category;
            Phase = TurnPhase.CommonRound;
            if (IsKtoWiecej) StartKtoWiecej();
            if (IsFloor) StartFloor();
            if (CommonCategory.id == config.familiadaCategoryId) StartFamiliada(familiadaNumber);
            if (CommonCategory.id == config.rouletteCategoryId) Roulette = new RouletteGame(turnOrder, config.rouletteSpins);
            AwardTeam = -1;
            AwardDone = false;
            ItemIndex = 0;
            CommonPointsTeam = -1;
            Debug.Log($"[TurnManager] Runda {Round}: {config.teams[CommonChooser].name} wybiera kategorię wspólną → {CommonCategory.name}");
            Notify();
        }

        // TODO: replace with the common category module result
        public bool FinishCommonRound(int team = HostTeam)
        {
            if (Phase != TurnPhase.CommonRound || team != HostTeam) return false;
            if (Roulette != null) return false;
            if (IsKtoWiecej && KwStage != KtoWiecejStage.Done) return false;
            if (CommonAward != null && !AwardDone) return false;
            if (CommonItems != null && !ItemsDone) return false;
            stats.EndCategory(CommonCategory.name, turnOrder, common: true);
            foreach (var t in teams) t.lastGain = 0;
            Familiada = null;
            if (FloorDuel?.Upcoming != null) used.Photos.Remove(PhotoKey(FloorDuel.Upcoming)); // loaded, but never shown
            FloorDuel = null;
            FloorTopic = null;
            floorOptions.Clear();
            CommonCategory = null;
            commonOptions.Clear();
            CommonChooser = -1;
            if (!debugCategory)
            {
                stats.EndRound(teams);
                turnPos = 0;
                Round++;
            }
            debugCategory = false;
            Phase = TurnPhase.WaitingForRoll;
            cameraRig?.SetFollow(pawns[ActiveTeam].transform);
            Notify();
            return true;
        }

        // Points entry round (Black Jack): any team, any number of entries, host ends the round

        public bool IsCommonPoints => Phase == TurnPhase.CommonRound && CommonCategory != null && config.IsPointsEntry(CommonCategory.id);
        public int CommonPointsTeam { get; private set; } = -1;

        public bool SelectCommonPointsTeam(int teamIndex)
        {
            if (!IsCommonPoints || teamIndex < 0 || teamIndex >= teams.Count) return false;
            CommonPointsTeam = teamIndex;
            Notify();
            return true;
        }

        public bool SubmitCommonPoints(int delta)
        {
            if (!IsCommonPoints || CommonPointsTeam < 0) return false;
            int t = CommonPointsTeam;
            int before = teams[t].chips;
            AddChips(t, delta, CommonCategory);
            teams[t].lastGain += teams[t].chips - before;
            Debug.Log($"[TurnManager] {CommonCategory.name}: {config.teams[t].name} {delta:+#;-#;0} (razem {teams[t].chips})");
            CommonPointsTeam = -1;
            Notify();
            return true;
        }

        // Item rounds (e.g. Piosenki): each item goes to one team or nobody

        public CommonItemsRule CommonItems => Phase == TurnPhase.CommonRound ? config.GetCommonItems(CommonCategory?.id) : null;
        public int ItemIndex { get; private set; }
        public bool ItemsDone => CommonItems != null && ItemIndex >= CommonItems.items;

        // teamIndex < 0: nobody scored
        public bool SubmitItemWinner(int teamIndex)
        {
            var rule = CommonItems;
            if (rule == null || ItemsDone || teamIndex >= teams.Count) return false;
            if (teamIndex >= 0)
            {
                AddChips(teamIndex, rule.pointsPerItem, CommonCategory);
                teams[teamIndex].lastGain += rule.pointsPerItem;
            }
            ItemIndex++;
            Debug.Log($"[TurnManager] {CommonCategory.name} {ItemIndex}/{rule.items}: {(teamIndex >= 0 ? config.teams[teamIndex].name : "nikt")}");
            Notify();
            return true;
        }

        // Award rounds (e.g. Familiada): host picks the winning team and its points

        public CommonAwardRule CommonAward => Phase == TurnPhase.CommonRound ? config.GetCommonAward(CommonCategory?.id) : null;
        public int AwardTeam { get; private set; } = -1;
        public bool AwardDone { get; private set; }

        // The Floor: the choosing team picks the topic first, then it is an award round

        public bool IsFloor => Phase == TurnPhase.CommonRound && CommonCategory != null && CommonCategory.id == config.floorCategoryId;
        public IReadOnlyList<string> FloorOptions => floorOptions;
        public string FloorTopic { get; private set; }
        public bool NeedsFloorTopic => IsFloor && FloorTopic == null && floorOptions.Count > 0;
        readonly List<string> floorOptions = new();
        string lastFloorTopic;

        const int MinFloorPhotos = 3;

        void StartFloor()
        {
            FloorDuel = null;
            FloorTopic = null;
            floorOptions.Clear();
            var pool = new List<string>();
            foreach (var t in config.floorTopics) if (!string.IsNullOrWhiteSpace(t)) pool.Add(t.Trim());
            // Topics still waiting for their photos are not drawn
            var ready = pool.FindAll(t => FloorDuel.FindPhotos(t).Count >= MinFloorPhotos);
            if (ready.Count > 0) pool = ready;
            if (pool.Count > config.floorTopicChoices) pool.Remove(lastFloorTopic);
            Shuffle(pool);
            for (int i = 0; i < pool.Count && i < Mathf.Max(1, config.floorTopicChoices); i++) floorOptions.Add(pool[i]);
        }

        public bool ChooseFloorTopic(int option, int team = HostTeam)
        {
            if (!NeedsFloorTopic || option < 0 || option >= floorOptions.Count) return false;
            if (team != HostTeam && team != CommonChooser) return false;
            SetFloorTopic(floorOptions[option]);
            Debug.Log($"[TurnManager] The Floor: {config.teams[CommonChooser].name} wybiera kategorię {FloorTopic}");
            Notify();
            return true;
        }

        // Topics with photos are played as a duel, the others are run by the host

        /// <summary>The running photo duel, or null.</summary>
        public FloorDuel FloorDuel { get; private set; }

        static string PhotoKey(string path) => System.IO.Path.GetFileName(System.IO.Path.GetDirectoryName(path)) + "/" + System.IO.Path.GetFileName(path);

        void SetFloorTopic(string topic)
        {
            FloorTopic = lastFloorTopic = topic;
            FloorDuel = null;
            var photos = FloorDuel.FindPhotos(topic);
            if (photos.Count < MinFloorPhotos) return;
            int first = CommonChooser;
            int second = turnOrder[(turnOrder.IndexOf(first) + 1) % turnOrder.Count];
            string last = null;
            FloorDuel = new FloorDuel(first, second, config.floorSeconds, config.floorPassSeconds, () =>
            {
                // No repeats, also between rounds, until every photo has been shown
                var free = photos.FindAll(p => !used.Photos.Contains(PhotoKey(p)));
                if (free.Count == 0)
                {
                    foreach (var p in photos) used.Photos.Remove(PhotoKey(p));
                    free = photos.FindAll(p => p != last && p != FloorDuel?.Photo);
                }
                last = free[UnityEngine.Random.Range(0, free.Count)];
                used.Photos.Add(PhotoKey(last));
                return last;
            });
        }

        public bool FloorStart(int team = HostTeam)
        {
            if (FloorDuel == null || team != HostTeam || !FloorDuel.Start()) return false;
            Notify();
            return true;
        }

        /// <summary>The guessing team (its phone) or the host confirms a correct answer. number: FloorDuel.Number the tap was made for.</summary>
        public bool FloorCorrect(int number, int team = HostTeam)
        {
            if (!CanAnswerFloor(number, team) || !FloorDuel.Correct()) return false;
            Notify();
            return true;
        }

        public bool FloorPass(int number, int team = HostTeam)
        {
            if (!CanAnswerFloor(number, team) || !FloorDuel.Pass()) return false;
            Notify();
            return true;
        }

        bool CanAnswerFloor(int number, int team) =>
            FloorDuel != null && number == FloorDuel.Number && (team == HostTeam || team == FloorDuel.Team);

        // Familiada: the game checks typed answers; at the end the host gives the fixed prize to one team

        /// <summary>The running Familiada question, or null (also when there are no questions in GameConfig).</summary>
        public FamiliadaGame Familiada { get; private set; }

        // number: position in GameConfig from 1 (debug), 0 = random
        void StartFamiliada(int number)
        {
            var pool = new List<FamiliadaQuestion>();
            foreach (var q in config.familiadaQuestions)
                if (!string.IsNullOrWhiteSpace(q.question) && q.answers != null && q.answers.Length > 0) pool.Add(q);
            Familiada = null;
            if (pool.Count == 0) return;
            if (pool.TrueForAll(q => used.Familiada.Contains(q.question))) used.Familiada.Clear();
            pool.RemoveAll(q => used.Familiada.Contains(q.question));
            var picked = number > 0 ? config.familiadaQuestions[number - 1] : pool[UnityEngine.Random.Range(0, pool.Count)];
            used.Familiada.Add(picked.question);
            Familiada = new FamiliadaGame(picked, turnOrder, config.familiadaErrors, config.familiadaNextTeamErrors, config.familiadaRows);
        }

        public bool AwardFamiliada(int teamIndex)
        {
            if (Familiada == null || Familiada.Stage != FamiliadaStage.Done || AwardDone || teamIndex >= teams.Count) return false;
            if (teamIndex < 0) return SkipAward();
            AwardTeam = teamIndex;
            AddChips(teamIndex, config.familiadaPoints, CommonCategory);
            teams[teamIndex].lastGain = config.familiadaPoints;
            AwardDone = true;
            Debug.Log($"[TurnManager] Familiada: {config.teams[teamIndex].name} +{config.familiadaPoints}");
            Notify();
            return true;
        }

        public bool SelectAwardTeam(int teamIndex)
        {
            if (NeedsFloorTopic) return false;
            if (CommonAward == null || AwardDone || teamIndex < 0 || teamIndex >= teams.Count) return false;
            AwardTeam = teamIndex;
            if (CommonAward.SingleShot) return SubmitAward(1);
            Notify();
            return true;
        }

        public bool SkipAward()
        {
            if (NeedsFloorTopic) return false;
            if (CommonAward == null || AwardDone) return false;
            AwardTeam = -1;
            AwardDone = true;
            Notify();
            return true;
        }

        public bool SubmitAward(int correctAnswers)
        {
            var rule = CommonAward;
            if (rule == null || AwardDone || AwardTeam < 0) return false;
            int gain = Mathf.Clamp(correctAnswers, 0, rule.maxAnswers) * rule.pointsPerAnswer;
            AddChips(AwardTeam, gain, CommonCategory);
            teams[AwardTeam].lastGain = gain;
            AwardDone = true;
            Debug.Log($"[TurnManager] {CommonCategory.name}: {config.teams[AwardTeam].name} +{gain}");
            Notify();
            return true;
        }

        // Kto więcej: bidding happens at the table, host picks the answering team

        public bool IsKtoWiecej => Phase == TurnPhase.CommonRound && CommonCategory != null && CommonCategory.id == config.ktoWiecejCategoryId;
        public KtoWiecejStage KwStage { get; private set; }
        public string KwTopic { get; private set; }
        public int KwTeam { get; private set; } = -1;
        public float KwTimeLeft => KwStage == KtoWiecejStage.Timing ? Mathf.Max(0f, kwTimerEnd - Time.time) : 0f;
        float kwTimerEnd;
        string lastKwTopic;

        void StartKtoWiecej()
        {
            var list = new List<string>();
            foreach (var s in config.ktoWiecejTopics) if (!string.IsNullOrWhiteSpace(s)) list.Add(s.Trim());
            if (list.TrueForAll(used.KtoWiecej.Contains))
            {
                used.KtoWiecej.Clear();
                if (list.Count > 1) list.Remove(lastKwTopic);
            }
            list.RemoveAll(used.KtoWiecej.Contains);
            KwTopic = list.Count > 0 ? list[UnityEngine.Random.Range(0, list.Count)] : "(brak kategorii w GameConfig)";
            lastKwTopic = KwTopic;
            if (list.Count > 0) used.KtoWiecej.Add(KwTopic);
            KwTeam = -1;
            KwStage = KtoWiecejStage.PickTeam;
        }

        public bool SelectKtoWiecejTeam(int teamIndex)
        {
            if (!IsKtoWiecej || KwStage is not (KtoWiecejStage.PickTeam or KtoWiecejStage.Ready)) return false;
            if (teamIndex < 0 || teamIndex >= teams.Count) return false;
            KwTeam = teamIndex;
            KwStage = KtoWiecejStage.Ready;
            Notify();
            return true;
        }

        public bool StartKtoWiecejTimer()
        {
            if (!IsKtoWiecej || KwStage != KtoWiecejStage.Ready) return false;
            kwTimerEnd = Time.time + config.ktoWiecejSeconds;
            KwStage = KtoWiecejStage.Timing;
            Notify();
            return true;
        }

        public bool StopKtoWiecejTimer()
        {
            if (KwStage != KtoWiecejStage.Timing) return false;
            KwStage = KtoWiecejStage.Result;
            Notify();
            return true;
        }

        public bool ResolveKtoWiecej(bool success)
        {
            if (!IsKtoWiecej || KwStage != KtoWiecejStage.Result) return false;
            int before = teams[KwTeam].chips;
            AddChips(KwTeam, success ? config.ktoWiecejPoints : -config.ktoWiecejPoints, CommonCategory);
            teams[KwTeam].lastGain = teams[KwTeam].chips - before;
            KwStage = KtoWiecejStage.Done;
            Debug.Log($"[TurnManager] Kto więcej '{KwTopic}': {config.teams[KwTeam].name} {(success ? "wykonali" : "nie wykonali")} → {teams[KwTeam].lastGain}");
            Notify();
            return true;
        }

        bool IsAllowed(int team) => team == HostTeam || team == ActiveTeam;

        // Turn flow

        IEnumerator RollAndMove(int forcedSteps)
        {
            InCasino = false;
            InShop = false;
            LandedViaItem = false;
            Phase = TurnPhase.Rolling;
            DiceValue = UnityEngine.Random.Range(config.diceMin, config.diceMax + 1);
            Notify();
            for (float t = 0; t < config.diceRollAnimSeconds; t += 0.06f)
            {
                DiceDisplay = UnityEngine.Random.Range(config.diceMin, config.diceMax + 1);
                yield return new WaitForSeconds(0.06f);
            }
            if (forcedSteps > 0) DiceValue = forcedSteps;
            DiceDisplay = DiceValue;
            if (forcedSteps > 0)
            {
                StepsLeft = forcedSteps;
                ShowNotice($"DEBUG: ruch o {forcedSteps} pól", 2f);
            }
            else
            {
                var counted = stats.Teams[ActiveTeam];
                counted.rolls++;
                counted.rollSum += DiceValue;
                if (DiceValue == config.diceMax) counted.topRolls++;
                StepsLeft = ModifiedSteps(ActiveTeam, DiceValue, out string why);
                if (why != null) ShowNotice(why, 3f);
            }
            Notify();
            yield return new WaitForSeconds(0.3f);

            var pawn = pawns[ActiveTeam];
            cameraRig?.SetFollow(pawn.transform);
            Phase = TurnPhase.Moving;
            Notify();
            while (StepsLeft > 0)
            {
                // Every link except the one we came from
                var options = new List<int>(board.Data.Neighbours(pawn.TileId));
                if (options.Count > 1) options.Remove(cameFrom[ActiveTeam]);
                int nextId;
                if (options.Count > 1)
                {
                    PathOptions = options.ToArray();
                    chosenPath = -1;
                    board.SetHighlighted(PathOptions);
                    Phase = TurnPhase.ChoosingPath;
                    Notify();
                    while (chosenPath < 0) yield return null;
                    nextId = PathOptions[chosenPath];
                    board.SetHighlighted(null);
                    PathOptions = null;
                    Phase = TurnPhase.Moving;
                    Notify();
                }
                else nextId = options[0];

                yield return pawn.HopTo(board.GetTileTop(nextId), config.hopSeconds, config.hopHeight);
                cameFrom[ActiveTeam] = pawn.TileId;
                pawn.TileId = nextId;
                StepsLeft--;
                stats.Teams[ActiveTeam].tiles++;
                Notify();

                for (int other = 0; other < pawns.Count; other++)
                    if (other != ActiveTeam && pawns[other].TileId == nextId) yield return TheftRoutine(other);
                if (FinishIfWon()) yield break; // stole the last crown

                bool onCrown = Crown != null && Crown.gameObject.activeSelf && Crown.TileId == nextId;
                if (onCrown && (StepsLeft == 0 || config.buyCrownWhenPassing))
                {
                    yield return CrownOfferRoutine();
                    if (FinishIfWon()) yield break;
                }

                if (board.GetTile(nextId).casino)
                {
                    yield return CasinoOfferRoutine();
                    if (InCasino) break;
                }

                if (board.GetTile(nextId).shop)
                {
                    Say(config.shopLinesPassing, nextId);
                    yield return ShopOfferRoutine(nextId);
                    if (InShop) break;
                }
            }

            LayoutPawns(snap: false);
            if (InShop)
            {
                LandedCategory = ShopCategory;
                LandedViaMystery = false;
                ActiveRule = null;
                ChosenTopic = null;
                topics = null;
                Phase = TurnPhase.Shop;
                stats.Teams[ActiveTeam].shopVisits++;
                Say(config.shopLinesEnter, ShopTile);
                Debug.Log($"[TurnManager] Runda {Round}: {config.teams[ActiveTeam].name} wchodzi do sklepu na polu {pawn.TileId}");
                Landed?.Invoke(ActiveTeam, pawn.TileId, LandedCategory);
                Notify();
                yield break;
            }
            if (InCasino)
            {
                stats.Teams[ActiveTeam].casinoVisits++;
                StartCasino();
                yield break;
            }
            LandedCategory = board.GetCategoryOf(pawn.TileId);
            LandedViaMystery = LandedCategory != null && LandedCategory.Kind == TileKind.Mystery;
            LandedViaItem = false;
            if (teams[ActiveTeam].forcedCategory)
            {
                var forced = board.Data.GetCategory(config.forcedCategoryId);
                if (forced != null)
                {
                    LandedCategory = forced;
                    LandedViaMystery = false;
                    LandedViaItem = true;
                }
                teams[ActiveTeam].forcedCategory = false;
            }
            if (LandedViaMystery) StartMysteryChoice();
            else StartLandedCategory();
        }

        // "?" tile: the opposing team picks the category for the active one

        readonly List<CategoryDef> mysteryOptions = new();
        public IReadOnlyList<CategoryDef> MysteryOptions => mysteryOptions;
        /// <summary>The team that picks: the next one after the active team.</summary>
        public int MysteryChooser => turnOrder[(turnPos + 1) % turnOrder.Count];

        void StartMysteryChoice()
        {
            mysteryOptions.Clear();
            mysteryOptions.AddRange(BoardCategories());
            if (mysteryOptions.Count == 0) { StartLandedCategory(); return; }
            ActiveRule = null;
            ChosenTopic = null;
            topics = null;
            Phase = TurnPhase.MysteryChoice;
            Debug.Log($"[TurnManager] Runda {Round}: {config.teams[ActiveTeam].name} stoi na polu ?, kategorię wybiera {config.teams[MysteryChooser].name}");
            Notify();
        }

        public bool ChooseMysteryCategory(int option, int team = HostTeam)
        {
            if (Phase != TurnPhase.MysteryChoice || (team != HostTeam && team != MysteryChooser)) return false;
            if (option < 0 || option >= mysteryOptions.Count) return false;
            LandedCategory = mysteryOptions[option];
            StartLandedCategory();
            return true;
        }

        void StartCasino()
        {
            LandedCategory = CasinoCategory;
            LandedViaMystery = false;
            ActiveRule = null;
            ChosenTopic = null;
            topics = null;
            casinoGames.Clear();
            foreach (var id in config.casinoGameIds)
            {
                var g = board.Data.GetCategory(id);
                if (g != null && config.IsOn(id)) casinoGames.Add(g);
            }
            Phase = casinoGames.Count > 0 ? TurnPhase.CasinoGame : TurnPhase.PointsEntry;
            int tile = pawns[ActiveTeam].TileId;
            Debug.Log($"[TurnManager] Runda {Round}: {config.teams[ActiveTeam].name} wchodzi do kasyna na polu {tile}");
            Landed?.Invoke(ActiveTeam, tile, LandedCategory);
            Notify();
        }

        /// <summary>The active team may speak only English in the current category.</summary>
        public bool InEnglish { get; private set; }
        float englishLockUntil;
        /// <summary>Whole seconds until the category can be started after a SpeakEnglish item, or 0.</summary>
        public int EnglishLock => InEnglish && CategoryNotStarted ? Mathf.Max(0, Mathf.CeilToInt(englishLockUntil - Time.time)) : 0;

        void BeginEnglish()
        {
            InEnglish = true;
            englishLockUntil = Time.time + config.englishLockSeconds;
        }

        /// <summary>The active team stands on a category that nobody has started. Without a timer it counts until the result is given.</summary>
        bool CategoryNotStarted => LandedCategory != null && LandedCategory.Kind != TileKind.Start && !InCasino && !InShop && Phase switch
        {
            TurnPhase.Landed or TurnPhase.Challenge or TurnPhase.PointsEntry => true,
            TurnPhase.Quiz => Quiz.Stage == QuizStage.Intro,
            TurnPhase.Scoring => ActiveRule != null && ActiveRule.timeSeconds <= 0 && drawnWords.Count == 0,
            _ => false,
        };

        // Not a second time for the same category, and not when the team is already playing
        bool CanSendEnglish(int target)
        {
            if (Phase is TurnPhase.Setup or TurnPhase.GameOver || teams[target].english > 0) return false;
            if (target != ActiveTeam) return true;
            if (CategoryNotStarted) return !InEnglish;
            return Phase is not (TurnPhase.Timing or TurnPhase.Scoring or TurnPhase.Quiz);
        }

        void GiveBackEnglish()
        {
            if (InEnglish) teams[ActiveTeam].english++;
            InEnglish = false;
        }

        // Starts LandedCategory for the active team
        void StartLandedCategory()
        {
            int tile = pawns[ActiveTeam].TileId;
            ActiveRule = config.GetRule(LandedCategory?.id);
            // A swapped category is still in English, without waiting again
            if (!InEnglish && LandedCategory != null && LandedCategory.Kind != TileKind.Start && teams[ActiveTeam].english > 0)
            {
                teams[ActiveTeam].english--;
                BeginEnglish();
            }
            ChosenTopic = null;
            topics = ActiveRule?.topics;
            ClearFilms();
            Quiz = null;
            if (ActiveRule != null && LandedCategory.id == config.filmCategoryId) DrawFilms(ActiveRule.maxAnswers);
            ResetWords(ActiveRule != null && LandedCategory.id == config.drawnWordsCategoryId && config.drawnWords.Length > 0);
            Phase = ActiveRule != null && !NeedsTopic && Words == WordSource.None && ActiveRule.timeSeconds <= 0 ? TurnPhase.Scoring : TurnPhase.Landed;
            if (LandedCategory != null && LandedCategory.id == config.quizCategoryId)
                StartQuiz();
            else if (LandedCategory != null && config.IsPointsEntry(LandedCategory.id))
                Phase = TurnPhase.PointsEntry;
            else if (LandedCategory != null && LandedCategory.id == config.challengeCategoryId)
            {
                CurrentChallenge = DrawChallenge(null);
                ChallengeSwaps = 0;
                Phase = TurnPhase.Challenge;
            }
            Debug.Log($"[TurnManager] Runda {Round}: {config.teams[ActiveTeam].name} stoi na polu {tile} → {LandedCategory?.name}");
            Landed?.Invoke(ActiveTeam, tile, LandedCategory);
            Notify();
        }

        IEnumerator ShopOfferRoutine(int tile)
        {
            shopDecision = -1;
            ShopTile = tile;
            Phase = TurnPhase.ShopOffer;
            Notify();
            while (shopDecision < 0) yield return null;
            Phase = TurnPhase.Moving;
            if (shopDecision == 1)
            {
                InShop = true;
                StepsLeft = 0;
            }
            Notify();
        }

        IEnumerator CasinoOfferRoutine()
        {
            if (config.casinoGameIds.Length > 0 && !Array.Exists(config.casinoGameIds, config.IsOn)) yield break; // every game is off
            if (teams[ActiveTeam].chips <= 0)
            {
                ShowNotice("Kasyno! Brak żetonów do postawienia", 2f);
                yield return new WaitForSeconds(1.2f);
                yield break;
            }

            casinoDecision = -1;
            Phase = TurnPhase.CasinoOffer;
            Notify();
            while (casinoDecision < 0) yield return null;
            Phase = TurnPhase.Moving;
            if (casinoDecision == 1)
            {
                InCasino = true;
                StepsLeft = 0;
            }
            Notify();
        }

        IEnumerator CrownOfferRoutine()
        {
            int team = ActiveTeam;
            var state = teams[team];
            int price = CrownPrice;
            if (state.chips < price)
            {
                ShowNotice($"Korona! Za mało żetonów: {state.chips}/{price}", 2f);
                yield return new WaitForSeconds(1.2f);
                yield break;
            }

            crownDecision = -1;
            Phase = TurnPhase.CrownOffer;
            Notify();
            while (crownDecision < 0) yield return null;
            Phase = TurnPhase.Moving;

            if (crownDecision == 1)
            {
                state.chips -= price;
                state.crowns++;
                stats.Teams[team].crownsBought++;
                stats.Teams[team].spentOnCrowns += price;
                Debug.Log($"[TurnManager] {config.teams[team].name} kupuje koronę! Korony: {state.crowns}, żetony: {state.chips}");
                ShowNotice($"{config.teams[team].name} zdobywa KORONĘ! ({state.crowns}/{config.crownsToWin})", 2.5f);
                CrownBought?.Invoke(team);
                Notify();
                if (state.crowns >= config.crownsToWin)
                {
                    yield return new WaitForSeconds(2.5f); // the summary comes next
                    yield break;
                }

                int newSpot = PickCrownSpot(fromTile: pawns[team].TileId, exclude: Crown.TileId);
                if (newSpot >= 0)
                {
                    yield return new WaitForSeconds(0.6f);
                    cameraRig?.Focus(board.GetTileTop(newSpot), 2.6f);
                    yield return Crown.FlyTo(newSpot, board.GetTileTop(newSpot));
                    UpdateMystery(newSpot);
                    Notify();
                    yield return new WaitForSeconds(0.8f);
                    cameraRig?.SetFollow(pawns[team].transform);
                }
            }
            Notify();
        }

        int PickCrownSpot(int fromTile, int exclude)
        {
            var spots = board.Data.CrownSpots();
            spots.Remove(exclude);
            if (spots.Count == 0) return -1;
            var dist = board.Data.Distances(fromTile);
            var far = spots.FindAll(s => dist[s] >= config.crownMinRespawnDistance && dist[s] != int.MaxValue);
            var pool = far.Count > 0 ? far : spots;
            return pool[UnityEngine.Random.Range(0, pool.Count)];
        }

        // Common round

        void StartCommonChoice()
        {
            commonOptions.Clear();
            var pool = new List<CategoryDef>();
            foreach (var id in config.commonCategoryIds)
            {
                var c = board.Data.GetCategory(id);
                if (c != null) { if (config.IsOn(id)) pool.Add(c); }
                else Debug.LogWarning($"[TurnManager] Unknown common category '{id}'.");
            }
            if (config.avoidRepeatCommonCategory && pool.Count > config.commonChoiceCount)
                pool.RemoveAll(c => c.id == lastCommonId);
            if (pool.Count > 1 && teams.TrueForAll(t => t.chips <= 0)) pool.RemoveAll(c => c.id == config.rouletteCategoryId); // nothing to bet
            Shuffle(pool);
            bool exclusiveTaken = false;
            foreach (var c in pool)
            {
                if (commonOptions.Count >= config.commonChoiceCount) break;
                bool exclusive = config.commonExclusiveIds != null && Array.IndexOf(config.commonExclusiveIds, c.id) >= 0;
                if (exclusive && exclusiveTaken) continue;
                exclusiveTaken |= exclusive;
                commonOptions.Add(c);
            }

            CommonChooser = PickCommonChooser();
            Phase = TurnPhase.CommonChoice;
            Debug.Log($"[TurnManager] Koniec rundy {Round}. Wybiera {config.teams[CommonChooser].name}: " +
                      string.Join(" / ", commonOptions.ConvertAll(c => c.name)));
            Notify();
        }

        // Fewest chips; tie -> closest to start; then random
        int PickCommonChooser()
        {
            var fromStart = board.Data.Distances(0);
            var candidates = new List<int>(turnOrder);
            int minChips = int.MaxValue;
            foreach (int t in candidates) minChips = Mathf.Min(minChips, teams[t].chips);
            candidates.RemoveAll(t => teams[t].chips != minChips);
            int minDist = int.MaxValue;
            foreach (int t in candidates) minDist = Mathf.Min(minDist, fromStart[pawns[t].TileId]);
            candidates.RemoveAll(t => fromStart[pawns[t].TileId] != minDist);
            return candidates[UnityEngine.Random.Range(0, candidates.Count)];
        }

        // Helpers

        /// <summary>Categories that have their own tiles on the board, also when a nearby crown covers them.</summary>
        List<CategoryDef> BoardCategories()
        {
            var used = new HashSet<string>();
            foreach (var t in board.Data.tiles) used.Add(t.OwnType);
            return board.Data.categories.FindAll(c => used.Contains(c.id) && c.Kind is not (TileKind.Start or TileKind.Mystery));
        }

        // category: where the chips come from, for the statistics
        void AddChips(int team, int delta, CategoryDef category = null)
        {
            int before = teams[team].chips;
            teams[team].chips = Mathf.Max(0, before + delta);
            stats.Teams[team].maxChips = Mathf.Max(stats.Teams[team].maxChips, teams[team].chips);
            if (category != null) stats.Score(team, category.name, teams[team].chips - before);
            Notify();
        }

        void ShowNotice(string text, float seconds)
        {
            Notice = text;
            noticeUntil = Time.time + seconds;
            Notify();
        }

        void LayoutPawns(bool snap)
        {
            var byTile = new Dictionary<int, List<Pawn>>();
            foreach (var p in pawns)
            {
                if (!byTile.TryGetValue(p.TileId, out var list)) byTile[p.TileId] = list = new List<Pawn>();
                list.Add(p);
            }
            foreach (var kv in byTile)
            {
                int n = kv.Value.Count;
                for (int i = 0; i < n; i++)
                {
                    Vector3 offset = n == 1 ? Vector3.zero
                        : Quaternion.Euler(0, 360f * i / n + 45f, 0) * Vector3.forward * 0.42f;
                    var p = kv.Value[i];
                    p.Offset = offset;
                    Vector3 target = board.GetTileTop(kv.Key) + offset;
                    if (snap) p.transform.position = target;
                    else if ((p.transform.position - target).sqrMagnitude > 0.0001f)
                        StartCoroutine(p.HopTo(target, 0.15f, 0.1f));
                }
            }
        }

        static void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        void Notify() => StateChanged?.Invoke();
    }
}
