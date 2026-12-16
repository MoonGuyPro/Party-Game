using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PartyGame
{
    public enum TurnPhase { WaitingForRoll, Rolling, Moving, ChoosingPath, CrownOffer, Landed, Timing, Scoring, Hitster, PointsEntry, Challenge, Settled, CommonChoice, CommonRound, Setup, CasinoOffer, ShopOffer, Shop }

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
    }

    public class TurnManager : MonoBehaviour
    {
        public const int HostTeam = -1;

        [SerializeField] GameConfig config;
        [SerializeField] Board board;
        [SerializeField] CameraRig cameraRig;
        GameConfig defaultConfig;
        const int BoardSeed = 11;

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
        readonly List<int> hitsterYears = new();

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
            if (config == null) config = GameConfig.CreateDefault();
            // Work on a copy so menu settings never overwrite the asset
            defaultConfig = config;
            config = Instantiate(defaultConfig);
            if (board == null) board = FindAnyObjectByType<Board>();
            if (FindAnyObjectByType<PhoneServer>() == null) gameObject.AddComponent<PhoneServer>();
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

            // Categories are always laid out here, spread evenly (board.json only gives the default share)
            var tiles = GameSettings.DescribeTiles(data);
            int total = GameSettings.PlacedTileCount(data);
            GameSettings.Fill(tiles, saved);
            GameSettings.AssignTileTypes(data, GameSettings.TileCounts(tiles, total), BoardSeed);

            board.ShopSign = config.shopSignText;
            board.Build(data);
        }

        public int MaxTeams => Mathf.Min(4, config.teams.Length);

        /// <summary>Starts the game with the chosen number of teams (2–4).</summary>
        public bool StartGame(int teamCount)
        {
            if (Phase != TurnPhase.Setup || teamCount < 2 || teamCount > MaxTeams) return false;
            for (int i = 0; i < teamCount; i++)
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
            if (config.randomizeTurnOrder) Shuffle(turnOrder);
            LayoutPawns(snap: true);

            Crown = Crown.Create();
            int spot = PickCrownSpot(fromTile: 0, exclude: -1);
            if (spot >= 0) Crown.PlaceAt(spot, board.GetTileTop(spot));
            else Crown.gameObject.SetActive(false);

            if (cameraRig != null)
            {
                cameraRig.Overview = false;
                cameraRig.ResetZoom();
                cameraRig.SetFollow(pawns[ActiveTeam].transform);
                cameraRig.SnapNow();
                if (spot >= 0) cameraRig.Focus(board.GetTileTop(spot), 2.5f);
            }

            Phase = TurnPhase.WaitingForRoll;
            Debug.Log($"[TurnManager] Start gry: {teamCount} drużyny, {board.TileCount} pól, korona na polu {spot}. Kolejność: " +
                      string.Join(", ", turnOrder.ConvertAll(t => config.teams[t].name)));
            Notify();
            return true;
        }

        void Update()
        {
            if (Notice != null && Time.time > noticeUntil) { Notice = null; Notify(); }
            if (Phase == TurnPhase.Timing && Time.time >= timerEnd) StopTimer();
            if (KwStage == KtoWiecejStage.Timing && Time.time >= kwTimerEnd) StopKtoWiecejTimer();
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

        public bool BuyItem(int index, int team = HostTeam)
        {
            if (Phase != TurnPhase.Shop || !IsAllowed(team)) return false;
            if (index < 0 || index >= config.shopItems.Length) return false;
            var item = config.shopItems[index];
            var st = teams[ActiveTeam];
            if (st.chips < item.price)
            {
                ShowNotice($"Za mało żetonów na: {item.name} ({st.chips}/{item.price})", 2.5f);
                return false;
            }
            st.chips -= item.price;
            st.items[index]++;
            Say(config.shopLinesBuy, ShopTile);
            Debug.Log($"[TurnManager] {config.teams[ActiveTeam].name} kupuje {item.name} za {item.price} (zostało {st.chips})");
            Notify();
            return true;
        }

        /// <summary>Uses an owned item before rolling. Target is ignored for items used on yourself.</summary>
        public bool UseItem(int index, int target, int team = HostTeam)
        {
            if (Phase != TurnPhase.WaitingForRoll || !IsAllowed(team)) return false;
            if (index < 0 || index >= config.shopItems.Length) return false;
            int user = ActiveTeam;
            var st = teams[user];
            if (st.items[index] <= 0) return false;
            var item = config.shopItems[index];
            if (!item.targetsOpponent) target = user;
            else if (target < 0 || target >= teams.Count || target == user) return false;

            var t = teams[target];
            switch (item.effect)
            {
                case ItemEffect.SlowDown: t.slowTurns += item.turns; t.slowAmount = item.amount; break;
                case ItemEffect.SpeedUp: t.speedTurns += item.turns; t.speedAmount = item.amount; break;
                case ItemEffect.OnlyOneStep: t.oneStepTurns += item.turns; break;
                case ItemEffect.ForceCategory: t.forcedCategory = true; break;
            }
            st.items[index]--;
            string who = config.teams[user].name;
            ShowNotice(target == user ? $"{who} używa: {item.name}!" : $"{who} rzuca {item.name} na: {config.teams[target].name}!", 3.5f);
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
            return string.Join(", ", parts);
        }

        static string Tury(int n) => n == 1 ? "tura" : n % 10 is >= 2 and <= 4 && (n % 100 < 12 || n % 100 > 14) ? "tury" : "tur";

        public int ItemCount(int team)
        {
            int n = 0;
            foreach (int c in teams[team].items) n += c;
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
            if (Phase != TurnPhase.Challenge || team != HostTeam) return false;
            int before = teams[ActiveTeam].chips;
            AddChips(ActiveTeam, success ? config.challengePoints : -config.challengePoints);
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
            if (Phase != TurnPhase.PointsEntry || team != HostTeam) return false;
            int before = teams[ActiveTeam].chips;
            AddChips(ActiveTeam, delta);
            teams[ActiveTeam].lastGain = teams[ActiveTeam].chips - before;
            Phase = TurnPhase.Settled;
            Debug.Log($"[TurnManager] {config.teams[ActiveTeam].name}: {LandedCategory?.name} {delta:+#;-#;0} żetonów (razem {teams[ActiveTeam].chips})");
            Notify();
            return true;
        }

        public IReadOnlyList<int> HitsterYears => hitsterYears;
        public int HitsterLastAdded { get; private set; } = -1;
        public int HitsterSongsPlayed { get; private set; }
        public int HitsterCorrect { get; private set; }

        // year > 0: correct placement, year is added; year <= 0: wrong answer
        public bool HitsterAnswer(int year, int team = HostTeam)
        {
            if (Phase != TurnPhase.Hitster || team != HostTeam) return false;
            if (year > 0)
            {
                int i = 0;
                while (i < hitsterYears.Count && hitsterYears[i] <= year) i++;
                hitsterYears.Insert(i, year);
                HitsterLastAdded = i;
                HitsterCorrect++;
            }
            else HitsterLastAdded = -1;
            HitsterSongsPlayed++;
            Debug.Log($"[TurnManager] Hitster: piosenka {HitsterSongsPlayed}/{config.hitsterSongs} " + (year > 0 ? $"dobrze ({year})" : "źle"));
            if (HitsterSongsPlayed >= config.hitsterSongs)
            {
                int gain = HitsterCorrect * config.hitsterPointsPerSong;
                AddChips(ActiveTeam, gain);
                teams[ActiveTeam].lastGain = gain;
                Phase = TurnPhase.Settled;
            }
            Notify();
            return true;
        }

        void StartHitster()
        {
            hitsterYears.Clear();
            int min = config.hitsterYearMin, max = config.hitsterYearMax;
            int count = Mathf.Min(config.hitsterStartYears, max - min + 1);
            while (hitsterYears.Count < count)
            {
                int y = UnityEngine.Random.Range(min, max + 1);
                if (!hitsterYears.Contains(y)) hitsterYears.Add(y);
            }
            hitsterYears.Sort();
            HitsterLastAdded = -1;
            HitsterSongsPlayed = 0;
            HitsterCorrect = 0;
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

        public bool StartTimer(int team = HostTeam)
        {
            if (Phase != TurnPhase.Landed || ActiveRule == null || ActiveRule.timeSeconds <= 0 || NeedsTopic || team != HostTeam) return false;
            timerEnd = Time.time + ActiveRule.timeSeconds;
            Phase = TurnPhase.Timing;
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
            if (team != HostTeam) return false;
            if (ActiveRule != null ? Phase != TurnPhase.Scoring : Phase != TurnPhase.Landed) return false;
            int max = ActiveRule?.maxAnswers ?? config.maxCorrectAnswersPlaceholder;
            int perAnswer = ActiveRule?.pointsPerAnswer ?? config.chipsPerCorrectAnswer;
            correctAnswers = Mathf.Clamp(correctAnswers, 0, max);
            int gain = correctAnswers * perAnswer;
            AddChips(ActiveTeam, gain);
            teams[ActiveTeam].lastGain = gain;
            Phase = TurnPhase.Settled;
            Debug.Log($"[TurnManager] {config.teams[ActiveTeam].name}: {correctAnswers} poprawnych → +{gain} żetonów (razem {teams[ActiveTeam].chips})");
            Notify();
            return true;
        }

        public void AdjustChips(int teamIndex, int delta)
        {
            if (teamIndex < 0 || teamIndex >= teams.Count) return;
            AddChips(teamIndex, delta);
            ShowNotice($"Mistrz gry: {config.teams[teamIndex].name} {(delta >= 0 ? "+" : "")}{delta} żetonów", 1.5f);
        }

        public bool EndTurn(int team = HostTeam)
        {
            bool canEnd = Phase == TurnPhase.Settled || (Phase == TurnPhase.Landed && !LandedNeedsResult);
            if (!canEnd || !IsAllowed(team)) return false;
            LandedCategory = null;
            ActiveRule = null;
            LandedViaMystery = false;
            ChosenTopic = null;
            topics = null;
            teams[ActiveTeam].lastGain = 0;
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
            CommonCategory = commonOptions[option];
            lastCommonId = CommonCategory.id;
            Phase = TurnPhase.CommonRound;
            if (IsKtoWiecej) StartKtoWiecej();
            if (IsFloor) StartFloor();
            AwardTeam = -1;
            AwardDone = false;
            ItemIndex = 0;
            CommonPointsTeam = -1;
            Debug.Log($"[TurnManager] Runda {Round}: {config.teams[CommonChooser].name} wybiera kategorię wspólną → {CommonCategory.name}");
            Notify();
            return true;
        }

        // TODO: replace with the common category module result
        public bool FinishCommonRound(int team = HostTeam)
        {
            if (Phase != TurnPhase.CommonRound || team != HostTeam) return false;
            if (IsKtoWiecej && KwStage != KtoWiecejStage.Done) return false;
            if (CommonAward != null && !AwardDone) return false;
            if (CommonItems != null && !ItemsDone) return false;
            foreach (var t in teams) t.lastGain = 0;
            FloorTopic = null;
            floorOptions.Clear();
            CommonCategory = null;
            commonOptions.Clear();
            CommonChooser = -1;
            turnPos = 0;
            Round++;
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
            AddChips(t, delta);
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
                AddChips(teamIndex, rule.pointsPerItem);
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

        void StartFloor()
        {
            FloorTopic = null;
            floorOptions.Clear();
            var pool = new List<string>();
            foreach (var t in config.floorTopics) if (!string.IsNullOrWhiteSpace(t)) pool.Add(t.Trim());
            if (pool.Count > config.floorTopicChoices) pool.Remove(lastFloorTopic);
            Shuffle(pool);
            for (int i = 0; i < pool.Count && i < Mathf.Max(1, config.floorTopicChoices); i++) floorOptions.Add(pool[i]);
        }

        public bool ChooseFloorTopic(int option, int team = HostTeam)
        {
            if (!NeedsFloorTopic || option < 0 || option >= floorOptions.Count) return false;
            if (team != HostTeam && team != CommonChooser) return false;
            FloorTopic = lastFloorTopic = floorOptions[option];
            Debug.Log($"[TurnManager] The Floor: {config.teams[CommonChooser].name} wybiera kategorię {FloorTopic}");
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
            AddChips(AwardTeam, gain);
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
            if (list.Count > 1) list.Remove(lastKwTopic);
            KwTopic = list.Count > 0 ? list[UnityEngine.Random.Range(0, list.Count)] : "(brak kategorii w GameConfig)";
            lastKwTopic = KwTopic;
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
            AddChips(KwTeam, success ? config.ktoWiecejPoints : -config.ktoWiecejPoints);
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
                Notify();

                bool onCrown = Crown != null && Crown.gameObject.activeSelf && Crown.TileId == nextId;
                if (onCrown && (StepsLeft == 0 || config.buyCrownWhenPassing))
                    yield return CrownOfferRoutine();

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
                Say(config.shopLinesEnter, ShopTile);
                Debug.Log($"[TurnManager] Runda {Round}: {config.teams[ActiveTeam].name} wchodzi do sklepu na polu {pawn.TileId}");
                Landed?.Invoke(ActiveTeam, pawn.TileId, LandedCategory);
                Notify();
                yield break;
            }
            if (InCasino)
            {
                LandedCategory = CasinoCategory;
                LandedViaMystery = false;
                ActiveRule = null;
                ChosenTopic = null;
                topics = null;
                Phase = TurnPhase.PointsEntry;
                Debug.Log($"[TurnManager] Runda {Round}: {config.teams[ActiveTeam].name} wchodzi do kasyna na polu {pawn.TileId}");
                Landed?.Invoke(ActiveTeam, pawn.TileId, LandedCategory);
                Notify();
                yield break;
            }
            LandedCategory = board.GetCategoryOf(pawn.TileId);
            LandedViaMystery = LandedCategory != null && LandedCategory.Kind == TileKind.Mystery;
            if (LandedViaMystery) LandedCategory = DrawMysteryCategory() ?? LandedCategory;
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
            ActiveRule = config.GetRule(LandedCategory?.id);
            ChosenTopic = null;
            topics = ActiveRule?.topics;
            Phase = ActiveRule != null && !NeedsTopic && ActiveRule.timeSeconds <= 0 ? TurnPhase.Scoring : TurnPhase.Landed;
            if (LandedCategory != null && LandedCategory.id == config.hitsterCategoryId)
            {
                StartHitster();
                Phase = TurnPhase.Hitster;
            }
            else if (LandedCategory != null && config.IsPointsEntry(LandedCategory.id))
                Phase = TurnPhase.PointsEntry;
            else if (LandedCategory != null && LandedCategory.id == config.challengeCategoryId)
            {
                CurrentChallenge = DrawChallenge(null);
                ChallengeSwaps = 0;
                Phase = TurnPhase.Challenge;
            }
            Debug.Log($"[TurnManager] Runda {Round}: {config.teams[ActiveTeam].name} stoi na polu {pawn.TileId} → {LandedCategory?.name}");
            Landed?.Invoke(ActiveTeam, pawn.TileId, LandedCategory);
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
            if (state.chips < config.crownPrice)
            {
                ShowNotice($"Korona! Za mało żetonów: {state.chips}/{config.crownPrice}", 2f);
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
                state.chips -= config.crownPrice;
                state.crowns++;
                Debug.Log($"[TurnManager] {config.teams[team].name} kupuje koronę! Korony: {state.crowns}, żetony: {state.chips}");
                ShowNotice($"{config.teams[team].name} zdobywa KORONĘ! ({state.crowns})", 2.5f);
                CrownBought?.Invoke(team);
                Notify();

                int newSpot = PickCrownSpot(fromTile: pawns[team].TileId, exclude: Crown.TileId);
                if (newSpot >= 0)
                {
                    yield return new WaitForSeconds(0.6f);
                    cameraRig?.Focus(board.GetTileTop(newSpot), 2.6f);
                    yield return Crown.FlyTo(newSpot, board.GetTileTop(newSpot));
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
                if (c != null) pool.Add(c);
                else Debug.LogWarning($"[TurnManager] Unknown common category '{id}'.");
            }
            if (config.avoidRepeatCommonCategory && pool.Count > config.commonChoiceCount)
                pool.RemoveAll(c => c.id == lastCommonId);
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

        CategoryDef DrawMysteryCategory()
        {
            var pool = new List<CategoryDef>();
            foreach (var id in config.mysteryCategoryIds)
            {
                var c = board.Data.GetCategory(id);
                if (c != null && c.Kind != TileKind.Mystery) pool.Add(c);
                else Debug.LogWarning($"[TurnManager] Unknown ? category '{id}'.");
            }
            return pool.Count > 0 ? pool[UnityEngine.Random.Range(0, pool.Count)] : null;
        }

        void AddChips(int team, int delta)
        {
            teams[team].chips = Mathf.Max(0, teams[team].chips + delta);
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
