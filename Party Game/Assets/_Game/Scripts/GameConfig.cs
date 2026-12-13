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

    [CreateAssetMenu(menuName = "Party Game/Game Config", fileName = "GameConfig")]
    public class GameConfig : ScriptableObject
    {
        [Range(2, 4)] public int teamCount = 4;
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

        [Header("Category rules")]
        public CategoryRule[] categoryRules =
        {
            new() { categoryId = "kalambury",  pointsPerAnswer = 3, maxAnswers = 8, timeSeconds = 60 },
            new() { categoryId = "tabu",       pointsPerAnswer = 2, maxAnswers = 8, timeSeconds = 45 },
            new() { categoryId = "znaneOsoby", pointsPerAnswer = 4, maxAnswers = 8, timeSeconds = 60 },
            new() { categoryId = "pubQuiz",    pointsPerAnswer = 5, maxAnswers = 5, timeSeconds = 0, cardSource = "", topics = new[] { "Historia", "Geografia", "Sport" } },
            new() { categoryId = "film",       pointsPerAnswer = 15, maxAnswers = 2, timeSeconds = 0, cardSource = "" },
        };

        public CategoryRule GetRule(string categoryId) =>
            categoryId == null ? null : Array.Find(categoryRules, r => r.categoryId == categoryId);

        [Header("Question mark tile")]
        [Tooltip("Category ids drawn at random when landing on a ? tile.")]
        public string[] mysteryCategoryIds = { "wyzwanie", "gambling" };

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

        [Header("Black Jack")]
        [Tooltip("Category where the host types the points won or lost (negative subtracts).")]
        public string pointsEntryCategoryId = "gambling";

        [Header("Hitster")]
        public string hitsterCategoryId = "hitster";
        public int hitsterStartYears = 5;
        public int hitsterYearMin = 1950;
        public int hitsterYearMax = 2025;
        public int hitsterSongs = 5;
        public int hitsterPointsPerSong = 4;

        [Header("Crown")]
        public int crownPrice = 100;
        public bool buyCrownWhenPassing = true;
        [Tooltip("Min forward distance from the buyer for the next crown spot.")]
        public int crownMinRespawnDistance = 8;

        [Header("Common round")]
        [Tooltip("Category ids from board.json played by all teams after each round.")]
        public string[] commonCategoryIds = { "ktoWiecej", "familiada", "piosenki", "gambling", "aktorzy", "rezyserzy", "tworcyGier" };
        public int commonChoiceCount = 2;
        public bool avoidRepeatCommonCategory = true;

        [Header("Kto więcej (common)")]
        public string ktoWiecejCategoryId = "ktoWiecej";
        public int ktoWiecejSeconds = 30;
        [Tooltip("Chips added on success or subtracted on failure for the answering team.")]
        public int ktoWiecejPoints = 30;
        public string[] ktoWiecejTopics = { "Marki aut", "Polskie firmy", "Marki kosmetyków" };

        [Header("Common award rounds")]
        public CommonAwardRule[] commonAwardRules =
        {
            new() { categoryId = "familiada", pointsPerAnswer = 10, maxAnswers = 5 },
            new() { categoryId = "aktorzy",    pointsPerAnswer = 40, maxAnswers = 1 },
            new() { categoryId = "rezyserzy",  pointsPerAnswer = 40, maxAnswers = 1 },
            new() { categoryId = "tworcyGier", pointsPerAnswer = 40, maxAnswers = 1 },
        };

        public CommonAwardRule GetCommonAward(string categoryId) =>
            categoryId == null ? null : Array.Find(commonAwardRules, r => r.categoryId == categoryId);

        [Header("Common item rounds")]
        public CommonItemsRule[] commonItemsRules =
        {
            new() { categoryId = "piosenki", itemName = "Piosenka", items = 4, pointsPerItem = 10 },
        };

        public CommonItemsRule GetCommonItems(string categoryId) =>
            categoryId == null ? null : Array.Find(commonItemsRules, r => r.categoryId == categoryId);

        [Header("Turn order")]
        public bool randomizeTurnOrder = true;

        public static GameConfig CreateDefault() => CreateInstance<GameConfig>();
    }
}
