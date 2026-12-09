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

        [Header("Crown")]
        public int crownPrice = 100;
        public bool buyCrownWhenPassing = true;
        [Tooltip("Min forward distance from the buyer for the next crown spot.")]
        public int crownMinRespawnDistance = 8;

        [Header("Turn order")]
        public bool randomizeTurnOrder = true;

        public static GameConfig CreateDefault() => CreateInstance<GameConfig>();
    }
}
