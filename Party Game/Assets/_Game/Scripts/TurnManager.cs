using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PartyGame
{
    public enum TurnPhase { WaitingForRoll, Rolling, Moving, ChoosingPath, CrownOffer, Landed, Timing, Scoring, Hitster, Settled, CommonChoice, CommonRound }

    [Serializable]
    public class TeamState
    {
        public int chips;
        public int crowns;
        public int lastGain;
    }

    public class TurnManager : MonoBehaviour
    {
        public const int HostTeam = -1;

        [SerializeField] GameConfig config;
        [SerializeField] Board board;
        [SerializeField] CameraRig cameraRig;

        public event Action StateChanged;
        public event Action<int, int, CategoryDef> Landed;
        public event Action<int> CrownBought;

        public GameConfig Config => config;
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
        readonly List<CategoryDef> commonOptions = new();
        string lastCommonId;
        int turnPos;
        int chosenPath = -1;
        int crownDecision = -1; // -1 pending, 0 no, 1 yes
        float noticeUntil;

        void Awake()
        {
            if (config == null) config = GameConfig.CreateDefault();
            if (board == null) board = FindAnyObjectByType<Board>();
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
                board.Build(BoardData.LoadFromStreamingAssets());
            }
            catch (Exception e)
            {
                LastError = e.Message;
                Debug.LogError("[TurnManager] " + e);
                enabled = false;
                return;
            }

            int teamCount = Mathf.Clamp(config.teamCount, 2, Mathf.Min(4, config.teams.Length));
            for (int i = 0; i < teamCount; i++)
            {
                var go = new GameObject($"Pawn_{config.teams[i].name}");
                var pawn = go.AddComponent<Pawn>();
                pawn.Init(i, config.teams[i].color);
                pawn.TileId = 0;
                pawns.Add(pawn);
                teams.Add(new TeamState { chips = config.startChips });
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
                cameraRig.SetOverviewBounds(board.Bounds);
                cameraRig.SetFollow(pawns[ActiveTeam].transform);
                cameraRig.SnapNow();
                if (spot >= 0) cameraRig.Focus(board.GetTileTop(spot), 2.5f);
            }

            Phase = TurnPhase.WaitingForRoll;
            Debug.Log($"[TurnManager] Start gry: {teamCount} drużyny, {board.TileCount} pól, korona na polu {spot}. Kolejność: " +
                      string.Join(", ", turnOrder.ConvertAll(t => config.teams[t].name)));
            Notify();
        }

        void Update()
        {
            if (Notice != null && Time.time > noticeUntil) { Notice = null; Notify(); }
            if (Phase == TurnPhase.Timing && Time.time >= timerEnd) StopTimer();
        }

        // Commands (keyboard now, phones later)

        public bool RequestRoll(int team = HostTeam)
        {
            if (Phase != TurnPhase.WaitingForRoll || !IsAllowed(team)) return false;
            StartCoroutine(RollAndMove());
            return true;
        }

        public bool ChoosePath(int option, int team = HostTeam)
        {
            if (Phase != TurnPhase.ChoosingPath || !IsAllowed(team)) return false;
            if (PathOptions == null || option < 0 || option >= PathOptions.Length) return false;
            chosenPath = option;
            return true;
        }

        public bool BuyCrown(bool buy, int team = HostTeam)
        {
            if (Phase != TurnPhase.CrownOffer || !IsAllowed(team)) return false;
            crownDecision = buy ? 1 : 0;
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
            Debug.Log($"[TurnManager] Runda {Round}: {config.teams[CommonChooser].name} wybiera kategorię wspólną → {CommonCategory.name}");
            Notify();
            return true;
        }

        // TODO: replace with the common category module result
        public bool FinishCommonRound(int team = HostTeam)
        {
            if (Phase != TurnPhase.CommonRound || team != HostTeam) return false;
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

        bool IsAllowed(int team) => team == HostTeam || team == ActiveTeam;

        // Turn flow

        IEnumerator RollAndMove()
        {
            Phase = TurnPhase.Rolling;
            DiceValue = UnityEngine.Random.Range(config.diceMin, config.diceMax + 1);
            Notify();
            for (float t = 0; t < config.diceRollAnimSeconds; t += 0.06f)
            {
                DiceDisplay = UnityEngine.Random.Range(config.diceMin, config.diceMax + 1);
                yield return new WaitForSeconds(0.06f);
            }
            DiceDisplay = DiceValue;
            StepsLeft = DiceValue;
            Notify();
            yield return new WaitForSeconds(0.3f);

            var pawn = pawns[ActiveTeam];
            cameraRig?.SetFollow(pawn.transform);
            Phase = TurnPhase.Moving;
            Notify();
            while (StepsLeft > 0)
            {
                var tile = board.GetTile(pawn.TileId);
                int nextId;
                if (tile.next.Length > 1)
                {
                    PathOptions = tile.next;
                    chosenPath = -1;
                    board.SetHighlighted(tile.next);
                    Phase = TurnPhase.ChoosingPath;
                    Notify();
                    while (chosenPath < 0) yield return null;
                    nextId = tile.next[chosenPath];
                    board.SetHighlighted(null);
                    PathOptions = null;
                    Phase = TurnPhase.Moving;
                    Notify();
                }
                else nextId = tile.next[0];

                yield return pawn.HopTo(board.GetTileTop(nextId), config.hopSeconds, config.hopHeight);
                pawn.TileId = nextId;
                StepsLeft--;
                Notify();

                bool onCrown = Crown != null && Crown.gameObject.activeSelf && Crown.TileId == nextId;
                if (onCrown && (StepsLeft == 0 || config.buyCrownWhenPassing))
                    yield return CrownOfferRoutine();
            }

            LayoutPawns(snap: false);
            LandedCategory = board.GetCategoryOf(pawn.TileId);
            LandedViaMystery = LandedCategory != null && LandedCategory.Kind == TileKind.Mystery;
            if (LandedViaMystery) LandedCategory = DrawMysteryCategory() ?? LandedCategory;
            ActiveRule = config.GetRule(LandedCategory?.id);
            ChosenTopic = null;
            topics = ActiveRule?.topics;
            Phase = ActiveRule != null && !NeedsTopic && ActiveRule.timeSeconds <= 0 ? TurnPhase.Scoring : TurnPhase.Landed;
            if (LandedCategory != null && LandedCategory.id == config.hitsterCategoryId)
            {
                StartHitster();
                Phase = TurnPhase.Hitster;
            }
            Debug.Log($"[TurnManager] Runda {Round}: {config.teams[ActiveTeam].name} stoi na polu {pawn.TileId} → {LandedCategory?.name}");
            Landed?.Invoke(ActiveTeam, pawn.TileId, LandedCategory);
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
            var dist = board.Data.ForwardDistances(fromTile);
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
            for (int i = 0; i < pool.Count && i < config.commonChoiceCount; i++) commonOptions.Add(pool[i]);

            CommonChooser = PickCommonChooser();
            Phase = TurnPhase.CommonChoice;
            Debug.Log($"[TurnManager] Koniec rundy {Round}. Wybiera {config.teams[CommonChooser].name}: " +
                      string.Join(" / ", commonOptions.ConvertAll(c => c.name)));
            Notify();
        }

        // Fewest chips; tie -> closest to start; then random
        int PickCommonChooser()
        {
            var fromStart = board.Data.ForwardDistances(0);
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
