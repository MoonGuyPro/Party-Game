using System;
using UnityEngine;

namespace PartyGame
{
    [Serializable]
    public class TeamDef
    {
        public string name = "Drużyna";
        public Color color = Color.white;
    }

    [Serializable]
    public class CategoryRule
    {
        public string categoryId;
        public int pointsPerAnswer = 1;
        public int maxAnswers = 8;
        [Tooltip("0 = no timer.")]
        public int timeSeconds = 60;
        [Tooltip("Physical deck the card comes from, shown on screen. Empty = none.")]
        public string cardSource = "Party Time";
        [Tooltip("Question topics the team picks from. Empty = no choice.")]
        public string[] topics = { };

        public int MaxPoints => pointsPerAnswer * maxAnswers;
    }

    // Common round where the host gives points to one chosen team
    [Serializable]
    public class CommonAwardRule
    {
        public string categoryId;
        public int pointsPerAnswer = 10;
        public int maxAnswers = 5;

        public int MaxPoints => pointsPerAnswer * maxAnswers;
        // One fixed prize: picking the team awards it at once
        public bool SingleShot => maxAnswers <= 1;
    }

    // Common round of several items, each one may go to any team
    [Serializable]
    public class CommonItemsRule
    {
        public string categoryId;
        public string itemName = "Piosenka";
        public int items = 4;
        public int pointsPerItem = 10;
    }

    [Serializable]
    public class QuizEvent
    {
        public string caption;
        [Range(1, 12)] public int month = 1;
        [Tooltip("File in StreamingAssets/Quiz2026")]
        public string image;
    }

    [Serializable]
    public class FilmEntry
    {
        public string title;
        [Tooltip("Streaming services that have it. Both films of a turn are drawn from the same one.")]
        public string[] platforms = { };
    }

    public enum ItemEffect
    {
        SlowDown,     // target moves `amount` fewer tiles than rolled
        SpeedUp,      // target moves `amount` more tiles than rolled
        ForceCategory,// target's next landing plays forcedCategoryId
        OnlyOneStep,  // target moves exactly 1 tile
        SwapCategory, // used after landing: plays another random category instead
        SwapPlaces,   // both pawns trade tiles
        StealChips,   // used when passing an opponent: takes `amount` chips if the host says it worked
        StealCrown,   // the same, for one crown
        SpeakEnglish, // target speaks only English in the category it is about to start, or in its next one
    }

    [Serializable]
    public class ShopItem
    {
        public string id;
        public string name;
        [TextArea] public string description;
        public int price = 10;
        public ItemEffect effect;
        [Tooltip("How many of the target's turns it lasts.")]
        public int turns = 1;
        public int amount = 1;
        [Tooltip("Used on an opposing team (otherwise on yourself).")]
        public bool targetsOpponent = true;
        [Tooltip("How many times one bought item can be used. With more than one the team can buy the next one only after using it up.")]
        [Min(1)] public int uses = 1;

        public bool ManyUses => uses > 1;
        /// <summary>Description with the current number of uses.</summary>
        public string FullDescription => ManyUses ? $"{description} Działa {uses} razy, licząc też nieudane próby." : description;
    }

    [CreateAssetMenu(menuName = "Party Game/Game Config", fileName = "GameConfig")]
    public class GameConfig : ScriptableObject
    {
        public TeamDef[] teams =
        {
            new() { name = "Czerwoni",  color = new Color(0.90f, 0.20f, 0.20f) },
            new() { name = "Niebiescy", color = new Color(0.20f, 0.45f, 0.95f) },
            new() { name = "Żółci",     color = new Color(0.98f, 0.82f, 0.15f) },
            new() { name = "Zieloni",   color = new Color(0.20f, 0.75f, 0.30f) },
        };

        [Header("Dice")]
        public int diceMin = 1;
        public int diceMax = 6;
        public float diceRollAnimSeconds = 0.8f;

        [Header("Movement")]
        public float hopSeconds = 0.28f;
        public float hopHeight = 0.6f;

        [Header("Economy")]
        public int startChips = 50;
        public int chipsPerCorrectAnswer = 10;
        [Tooltip("Temporary: max correct answers entered with keys 0-5.")]
        public int maxCorrectAnswersPlaceholder = 5;
        public int gameMasterAdjustStep = 10;
        [Tooltip("The result of a turn is shown this long, then the next team plays. 0 = wait for the host.")]
        public float turnEndSeconds = 5f;

        [Header("Category rules")]
        public CategoryRule[] categoryRules =
        {
            new() { categoryId = "kalambury",  pointsPerAnswer = 7, maxAnswers = 8, timeSeconds = 60 },
            new() { categoryId = "tabu",       pointsPerAnswer = 3, maxAnswers = 8, timeSeconds = 45 },
            new() { categoryId = "znaneOsoby", pointsPerAnswer = 8, maxAnswers = 8, timeSeconds = 60 },
            new() { categoryId = "pubQuiz",    pointsPerAnswer = 5, maxAnswers = 5, timeSeconds = 0, cardSource = "", topics = new[] { "Historia", "Geografia", "Sport" } },
            new() { categoryId = "film",       pointsPerAnswer = 12, maxAnswers = 2, timeSeconds = 0, cardSource = "" },
            new() { categoryId = "hitster",    pointsPerAnswer = 6, maxAnswers = 4, timeSeconds = 0, cardSource = "" },
        };

        [Header("Film")]
        public string filmCategoryId = "film";
        [Tooltip("Films and cartoons the opposing team plays. Availability in Poland checked on 23.12.2026.")]
        public FilmEntry[] films =
        {
            new() { title = "Shrek (2001)", platforms = new[] { "Netflix", "Prime Video" } },
            new() { title = "Jak wytresować smoka (2010)", platforms = new[] { "Netflix", "Prime Video" } },
            new() { title = "Kung Fu Panda (2008)", platforms = new[] { "Netflix", "Prime Video" } },
            new() { title = "Epoka lodowcowa (2002)", platforms = new[] { "Netflix", "Disney+" } },
            new() { title = "Minionki (2015)", platforms = new[] { "Prime Video", "Disney+" } },
            new() { title = "Madagaskar (2005)", platforms = new[] { "Prime Video" } },
            new() { title = "Król Lew (1994)", platforms = new[] { "Disney+" } },
            new() { title = "Kraina lodu (2013)", platforms = new[] { "Disney+" } },
            new() { title = "Toy Story (1995)", platforms = new[] { "Disney+" } },
            new() { title = "Gdzie jest Nemo? (2003)", platforms = new[] { "Disney+" } },
            new() { title = "Auta (2006)", platforms = new[] { "Disney+" } },
            new() { title = "Potwory i spółka (2001)", platforms = new[] { "Disney+" } },
            new() { title = "Aladyn (1992)", platforms = new[] { "Disney+" } },
            new() { title = "Ratatuj (2007)", platforms = new[] { "Disney+" } },
            new() { title = "W głowie się nie mieści (2015)", platforms = new[] { "Disney+" } },
            new() { title = "Podziemny krąg (1999)", platforms = new[] { "Netflix", "HBO Max" } },
            new() { title = "Władca Pierścieni: Drużyna Pierścienia (2001)", platforms = new[] { "Prime Video", "Disney+", "HBO Max" } },
            new() { title = "Matrix (1999)", platforms = new[] { "Prime Video" } },
            new() { title = "Gladiator (2000)", platforms = new[] { "Prime Video" } },
            new() { title = "Park Jurajski (1993)", platforms = new[] { "Prime Video" } },
            new() { title = "Incepcja (2010)", platforms = new[] { "HBO Max" } },
            new() { title = "Mroczny Rycerz (2008)", platforms = new[] { "HBO Max" } },
            new() { title = "Titanic (1997)", platforms = new[] { "Disney+" } },
            new() { title = "Gwiezdne wojny: Nowa nadzieja (1977)", platforms = new[] { "Disney+" } },
            new() { title = "Avatar (2009)", platforms = new[] { "Disney+" } },
            new() { title = "Interstellar (2014)", platforms = new[] { "Prime Video", "HBO Max" } },
            new() { title = "Harry Potter i Kamień Filozoficzny (2001)", platforms = new[] { "Prime Video", "HBO Max" } },
            new() { title = "Joker (2019)", platforms = new[] { "Netflix" } },
            new() { title = "Wilk z Wall Street (2013)", platforms = new[] { "Prime Video" } },
            new() { title = "Piraci z Karaibów: Klątwa Czarnej Perły (2003)", platforms = new[] { "Disney+" } },
        };

        [Header("Drawn words (Znane osoby)")]
        [Tooltip("In this category the team chooses between words drawn by the game and a physical card.")]
        public string drawnWordsCategoryId = "znaneOsoby";
        [Tooltip("Points for a word drawn by the game. Words from the physical card give the points of the category rule.")]
        public int drawnWordsPoints = 5;
        [Tooltip("The game draws as many as the category has answers (8) and shows them on the team's phone.")]
        public string[] drawnWords =
        {
            "Lewy", "Szczęsny", "Rafonix", "Owsiak", "Łatwogang", "Stuu", "Fagata", "Oliwka Brazil",
            "Bambi", "Leosia", "Bedoes", "White 2115", "Chivas", "JJJoker", "Blowek", "Rezi",
            "Tiger Bonzo", "Adam Małysz", "Makówka Music", "Sentino", "Naruciak", "Jeleniewska", "Wardęga", "Leksiu",
            "Friz", "Wersow", "Maja Friza", "Natsu", "Kruszwil", "Kamerzysta", "Seksmasterka", "Konfitura",
            "Samochodoza", "Abstrachuje", "Isamu", "Izak", "Gimper", "Wojanek", "Mandzio", "DeejayPalaside",
            "Karolek", "Jasiu Dąbrowski", "Trąba", "Mini Majk", "Boxdel", "Fitlovers", "Wujas", "Doda",
            "Maryla Rodowicz", "Sławomir", "Zenek Martyniuk", "Pasut", "Budda", "Bagi", "Wieniawa", "Kizo",
            "Owca", "Robur", "Pączek", "Saker", "Lexy", "Książulo",
        };

        public CategoryRule GetRule(string categoryId) =>
            categoryId == null ? null : Array.Find(categoryRules, r => r.categoryId == categoryId);

        [Header("Challenge")]
        public string challengeCategoryId = "wyzwanie";
        [Tooltip("Chips won on success and lost on failure.")]
        public int challengePoints = 20;
        public string[] challenges =
        {
            "Wygraj w siłowaniu na rękę z wybraną drużyną",
            "Zrób 20 pompek",
            "Zaśpiewaj refren wybranej piosenki z pamięci",
        };

        [Header("Black Jack / Poker / Casino")]
        [Tooltip("Categories where the host types the points won or lost (negative subtracts).")]
        public string[] pointsEntryCategoryIds = { "gambling", "poker" };

        public bool IsPointsEntry(string categoryId) =>
            categoryId != null && Array.IndexOf(pointsEntryCategoryIds, categoryId) >= 0;

        [Header("Quiz 2026")]
        public string quizCategoryId = "quiz2026";
        [Tooltip("Photos the team places on the timeline, right or wrong; the first one, given for free, does not count.")]
        public int quizPhotos = 3;
        [Tooltip("For each photo in the right place.")]
        public int quizPoints = 10;
        [Tooltip("Show months on the timeline during the game. Otherwise they appear only at the end.")]
        public bool quizShowMonths = false;
        public QuizEvent[] quizEvents = { };

        [Header("Hitster")]
        public string hitsterCategoryId = "hitster";
        [Tooltip("Cards laid on the table before the songs. Only a hint on the screen; songs and points are in Category Rules.")]
        public int hitsterStartCards = 5;

        [Header("Phones")]
        [Tooltip("Phone controllers over Wi-Fi (QR code per team).")]
        public bool phonesEnabled = true;
        public int phonePort = 8080;
        [Tooltip("Address shown in the QR codes. Empty = detect the computer's Wi-Fi address.")]
        public string phoneHostOverride = "";

        [Header("Shop")]
        public string shopkeeperName = "Pan Wiesiu";
        [Tooltip("Sign on the ground by each shop.")]
        public string shopSignText = "Sklep Pana Wiesia";
        [Tooltip("Seconds a shopkeeper line stays on screen.")]
        public float shopkeeperLineSeconds = 4f;
        [Tooltip("Said when a pawn walks onto the shop tile.")]
        public string[] shopLinesPassing =
        {
            "Kto zachodzi od tyłu jak pedał, ten pedał.",
            "Kto piwo bezalkoholowe wypije, ten się zmieni w babę i mu fiutek obgnije.",
            "Piwo na suma? Piwo to jest dobre dla dzieci.",
        };
        [Tooltip("Said when a team walks into the shop.")]
        public string[] shopLinesEnter =
        {
            "Mhmhmhmhmhmmm, byle jak odkurzaczem, jak u obcego, bo i tak się zara nabrudzi.",
            "U siebie rób jak u siebie, a u obcego na odpierdol. Ja nawet u siebie zrobiłem na odpierdol.",
        };
        [Tooltip("Said when a team buys something.")]
        public string[] shopLinesBuy =
        {
            "Nawet pan Jezus wodę w alkohol zmieniał.",
            "Po to pan Jezus dał nam oczy, żeby robić na oko, nie?",
            "W chuj jest doskonały, kto wprowadza w błąd pały.",
        };
        [Tooltip("Said when a team leaves the shop.")]
        public string[] shopLinesExit =
        {
            "Kto naparzać się cyka, ten po jednym piwie się zgrzy-ka.",
            "Kto nie czeka na ziomka z otwieraniem flaszek, ten będzie grubszy niż Walaszek.",
            "Którym ciągle baba dupę truje, tych po miesiącu strzelają chuje.",
        };

        [Header("Shop items")]
        public ShopItem[] shopItems =
        {
            new() { id = "gowno", name = "Gówno", description = "Przeciwnik przez 3 tury rusza się o 1 pole mniej, niż wyrzuci.", price = 20, effect = ItemEffect.SlowDown, turns = 3, amount = 1, targetsOpponent = true },
            new() { id = "dzik", name = "Dzik", description = "Przez 3 tury ruszacie się o 1 pole więcej, niż wyrzucicie.", price = 30, effect = ItemEffect.SpeedUp, turns = 3, amount = 1, targetsOpponent = false },
            new() { id = "brzezin", name = "Brzezin", description = "Przeciwnik w swojej najbliższej turze na pewno trafi na pokazywanie (Kalambury).", price = 30, effect = ItemEffect.ForceCategory, turns = 1, targetsOpponent = true },
            new() { id = "kac", name = "Kac Morderca", description = "Przeciwnik przez 2 tury może ruszyć się tylko o 1 pole.", price = 100, effect = ItemEffect.OnlyOneStep, turns = 2, targetsOpponent = true },
            new() { id = "wymiana", name = "Wymiana", description = "Po wylądowaniu na polu, zanim zaczniecie grać, zamieniacie wylosowaną kategorię na inną, losową.", price = 10, effect = ItemEffect.SwapCategory, targetsOpponent = false },
            new() { id = "zamiana", name = "Zamiana miejscami", description = "Zamieniacie się miejscami z przeciwną drużyną, a potem normalnie rzucacie kostką.", price = 100, effect = ItemEffect.SwapPlaces, targetsOpponent = true },
            new() { id = "wytrych", name = "Płaszcz Cygana", description = "Gdy przechodzicie obok przeciwnika, możecie przelać jego żetony do siebie. Żeby kradzież się udała, musicie wygrać rzut kośćmi z drużyną, którą okradacie.", price = 50, effect = ItemEffect.StealChips, amount = 40, targetsOpponent = true, uses = 3 },
            new() { id = "zlodziejKorony", name = "Złodziej korony", description = "Gdy przechodzicie obok przeciwnika, możecie ukraść mu koronę. Żeby kradzież się udała, musicie wygrać rzut kośćmi z drużyną, którą okradacie. Jednorazowy.", price = 200, effect = ItemEffect.StealCrown, targetsOpponent = true },
            new() { id = "poAngielsku", name = "Po angielsku", description = "Użyjecie w dowolnym momencie, zanim przeciwnik zacznie kategorię. W tej kategorii może on mówić tylko po angielsku. Start jest zablokowany na 10 sekund.", price = 20, effect = ItemEffect.SpeakEnglish, targetsOpponent = true },
        };
        [Tooltip("Category played by a team hit with a ForceCategory item.")]
        public string forcedCategoryId = "kalambury";
        [Tooltip("After a SpeakEnglish item the category cannot be started for this many seconds.")]
        public float englishLockSeconds = 10f;

        public int ShopItemIndex(string id) => Array.FindIndex(shopItems, i => i.id == id);

        [Header("Crown")]
        [Tooltip("Price of the first, second, ... crown bought in the game. The same for every team, no matter who bought the earlier ones. Crowns after the end of the list cost as much as the last one.")]
        public int[] crownPrices = { 150, 200, 250, 300, 300 };
        [Tooltip("The game ends when a team has this many crowns.")]
        [Min(1)] public int crownsToWin = 3;
        /// <summary>Price of the next crown when this many were already bought in the game.</summary>
        public int CrownPrice(int bought) => crownPrices.Length == 0 ? 0 : crownPrices[Mathf.Clamp(bought, 0, crownPrices.Length - 1)];
        public bool buyCrownWhenPassing = true;
        [Tooltip("Min distance (in tiles, any direction) from the buyer for the next crown spot.")]
        public int crownMinRespawnDistance = 8;
        [Tooltip("Every tile up to this far from the crown (any direction) is a ? tile while the crown stands there. 0 = none.")]
        public int crownMysteryDistance = 5;
        [Tooltip("This many tiles right behind them are never a ? tile, so the ones around the crown stand out.")]
        public int crownMysteryGap = 2;
        [Tooltip("How many ? tiles are on the board. The ones around the crown count too, the rest is drawn at random each time the crown moves.")]
        public int mysteryTiles = 20;

        [Header("Categories that are off")]
        [Tooltip("These do not appear on the board, in the common choice and in the casino. Changed in the menu: Settings, Categories.")]
        public string[] disabledCategoryIds = { "pubQuiz", "wyzwanie", "theFloor" };
        public bool IsOn(string categoryId) => disabledCategoryIds == null || Array.IndexOf(disabledCategoryIds, categoryId) < 0;

        [Header("Common round")]
        [Tooltip("Category ids from board.json played by all teams after each round.")]
        public string[] commonCategoryIds = { "ktoWiecej", "familiada", "piosenki", "gambling", "poker", "theFloor", "ruletka" };
        [Tooltip("At most one of these is offered in the same common choice.")]
        public string[] commonExclusiveIds = { "gambling", "poker", "ruletka" };
        public int commonChoiceCount = 3;
        public bool avoidRepeatCommonCategory = true;

        [Header("Kto więcej (common)")]
        public string ktoWiecejCategoryId = "ktoWiecej";
        public int ktoWiecejSeconds = 30;
        [Tooltip("Chips added on success or subtracted on failure for the answering team.")]
        public int ktoWiecejPoints = 30;
        public string[] ktoWiecejTopics =
        {
            "Marki aut",
            "Polskie firmy",
            "Marki kosmetyków",
            "Brainroty",
            "Stolice afrykańskie",
            "Stolice azjatyckie",
            "Wytwórnie raperów",
            "Piosenki Sentino",
            "Piosenki White 2115",
            "Piosenki Locomode",
            "Piosenki Fagata",
            "Piłkarze",
            "Influencerzy po ksywce",
            "Osoby z wk",
            "Raperki",
            "Stare polskie piosenki (hity rock i pop)",
            "Piosenki disco polo",
            "Śmieszne filmiki",
            "Cringowe teksty",
            "Gwiazdy disco polo",
            "Polskie zespoły muzyczne",
            "Marki coli",
            "Smaki coli (Lime, Vanilla, Cherry)",
            "Politycy",
            "Filmy Tarantino",
            "Filmy z DiCaprio",
            "Czarni aktorzy",
            "Reżyserzy",
            "Szczyty górskie w Polsce",
            "Smaki Dzika",
            "Smaki Lays",
        };

        [Header("Common award rounds")]
        public CommonAwardRule[] commonAwardRules =
        {
            new() { categoryId = "familiada", pointsPerAnswer = 10, maxAnswers = 5 },
            new() { categoryId = "theFloor",   pointsPerAnswer = 30, maxAnswers = 1 },
        };

        public CommonAwardRule GetCommonAward(string categoryId) =>
            categoryId == null ? null : Array.Find(commonAwardRules, r => r.categoryId == categoryId);

        [Header("Familiada (common)")]
        public string familiadaCategoryId = "familiada";
        [Tooltip("Fixed prize for the team picked by the host, no matter how many answers were guessed.")]
        public int familiadaPoints = 30;
        [Tooltip("Wrong answers that eliminate the team that starts.")]
        public int familiadaErrors = 3;
        [Tooltip("Wrong answers that eliminate each next team. 1 = one attempt, like on TV.")]
        public int familiadaNextTeamErrors = 3;
        [Tooltip("Rows on the board. A question with more answers accepts all of them until the rows are full.")]
        public int familiadaRows = 5;
        public FamiliadaQuestion[] familiadaQuestions = FamiliadaQuestions.Default();

        [Header("The Floor (common)")]
        public string floorCategoryId = "theFloor";
        [Tooltip("Topics for The Floor; the choosing team picks one of floorTopicChoices random ones.")]
        public string[] floorTopics = { "Aktorzy", "Postacie z bajek", "YouTuberzy", "Makijaż", "Harry Potter", "Rasy psów" };
        public int floorTopicChoices = 2;
        [Tooltip("Clock of each team in topics that have photos (StreamingAssets/TheFloor/topic name).")]
        public int floorSeconds = 30;
        [Tooltip("How long the answer is shown after a pass; the clock keeps running.")]
        public float floorPassSeconds = 3f;

        [Header("Roulette (common and casino)")]
        public string rouletteCategoryId = "ruletka";
        [Tooltip("How many times the ball is spun in one game; teams bet again before each spin.")]
        public int rouletteSpins = 1;
        public float rouletteSpinSeconds = 9f;
        [Tooltip("Games to choose from after entering a casino (category ids).")]
        public string[] casinoGameIds = { "ruletka", "gambling", "poker" };

        [Header("Common item rounds")]
        public CommonItemsRule[] commonItemsRules =
        {
            new() { categoryId = "piosenki", itemName = "Piosenka", items = 4, pointsPerItem = 9 },
        };

        public CommonItemsRule GetCommonItems(string categoryId) =>
            categoryId == null ? null : Array.Find(commonItemsRules, r => r.categoryId == categoryId);

        [Header("Turn order")]
        public bool randomizeTurnOrder = true;

        public static GameConfig CreateDefault() => CreateInstance<GameConfig>();
    }
}
