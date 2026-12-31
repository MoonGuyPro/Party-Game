using System;
using System.Collections.Generic;
using UnityEngine;

namespace PartyGame
{
    /// <summary>One team's result in one category over the whole game.</summary>
    public class CategoryStats
    {
        public int plays, chips;
    }

    /// <summary>Everything counted for one team during the game.</summary>
    public class TeamStats
    {
        // Copied from the game when the summary is shown
        public int chips, crowns;

        public int maxChips;
        public int crownsBought, crownsStolen, spentOnCrowns;
        public int itemsBought, itemsUsed, spentInShop;
        public int theftsTried, theftsDone, chipsStolen;
        public int rolls, rollSum, topRolls, tiles;
        public int shopVisits, casinoVisits;
        public int commonWins;
        public int corrections;
        public int bestGain;
        public string bestCategory;
        public readonly Dictionary<string, CategoryStats> categories = new();
        public readonly List<int> history = new(); // chips at the start and after every round

        internal int gain; // in the category being played now

        public int Earned { get { int n = 0; foreach (var c in categories.Values) n += c.chips; return n; } }
        public float AverageRoll => rolls > 0 ? (float)rollSum / rolls : 0f;

        public CategoryStats Category(string name)
        {
            if (!categories.TryGetValue(name, out var c)) categories[name] = c = new CategoryStats();
            return c;
        }
    }

    /// <summary>Statistics of a whole game, shown on the summary screen.</summary>
    public class GameStats
    {
        public readonly TeamStats[] Teams;
        public int Rounds = 1;
        public float Seconds;
        /// <summary>Made-up numbers, to see how the summary looks.</summary>
        public bool Example;
        readonly float startedAt;

        public GameStats(int teams, int startChips, float now)
        {
            startedAt = now;
            Teams = new TeamStats[teams];
            for (int i = 0; i < teams; i++)
            {
                Teams[i] = new TeamStats { maxChips = startChips };
                Teams[i].history.Add(startChips);
            }
        }

        public void Score(int team, string category, int delta)
        {
            Teams[team].Category(category).chips += delta;
            Teams[team].gain += delta;
        }

        /// <summary>The category is over: counts it as played and looks for the best result.</summary>
        public void EndCategory(string category, IReadOnlyList<int> players, bool common)
        {
            int best = 0, winner = -1;
            foreach (int t in players)
            {
                var s = Teams[t];
                s.Category(category).plays++;
                if (s.gain > s.bestGain) { s.bestGain = s.gain; s.bestCategory = category; }
                if (s.gain > best) { best = s.gain; winner = t; }
                else if (s.gain == best) winner = -1;
            }
            if (common && winner >= 0) Teams[winner].commonWins++;
            DropCategory();
        }

        /// <summary>Forgets which part of the chips came from the category being played now.</summary>
        public void DropCategory()
        {
            foreach (var s in Teams) s.gain = 0;
        }

        public void EndRound(IReadOnlyList<TeamState> teams)
        {
            for (int i = 0; i < Teams.Length; i++) Teams[i].history.Add(teams[i].chips);
        }

        /// <summary>Copies what the summary needs from the game.</summary>
        public void Snapshot(IReadOnlyList<TeamState> teams, int round, float now)
        {
            Rounds = round;
            Seconds = now - startedAt;
            for (int i = 0; i < Teams.Length; i++)
            {
                Teams[i].chips = teams[i].chips;
                Teams[i].crowns = teams[i].crowns;
            }
        }

        /// <summary>More crowns, then more chips; -1 = a draw.</summary>
        public int Leader()
        {
            int best = 0;
            bool tie = false;
            for (int i = 1; i < Teams.Length; i++)
            {
                int d = Teams[i].crowns != Teams[best].crowns ? Teams[i].crowns - Teams[best].crowns : Teams[i].chips - Teams[best].chips;
                if (d > 0) { best = i; tie = false; }
                else if (d == 0) tie = true;
            }
            return tie ? -1 : best;
        }

        /// <summary>A made-up finished game. name: category name for its id.</summary>
        public static GameStats CreateExample(Func<string, string> name)
        {
            var g = new GameStats(2, 50, 0f) { Rounds = 17, Seconds = 7920f, Example = true };
            void Cat(string id, int playsA, int chipsA, int playsB, int chipsB)
            {
                var a = g.Teams[0].Category(name(id)); a.plays = playsA; a.chips = chipsA;
                var b = g.Teams[1].Category(name(id)); b.plays = playsB; b.chips = chipsB;
            }
            Cat("kalambury", 5, 280, 4, 175);
            Cat("znaneOsoby", 3, 168, 4, 147);
            Cat("quiz2026", 2, 60, 2, 50);
            Cat("hitster", 2, 36, 2, 48);
            Cat("film", 1, 24, 2, 36);
            Cat("tabu", 2, 28, 1, 16);
            Cat("piosenki", 4, 90, 4, 45);
            Cat("familiada", 4, 120, 4, 0);
            Cat("theFloor", 3, 60, 3, 30);
            Cat("ktoWiecej", 3, 30, 3, -30);
            Cat("ruletka", 2, -20, 2, 40);

            var t = g.Teams[0];
            t.chips = 76; t.crowns = 3; t.maxChips = 376; t.crownsBought = 3; t.spentOnCrowns = 700;
            t.itemsBought = 4; t.itemsUsed = 3; t.spentInShop = 230; t.theftsTried = 3; t.theftsDone = 2; t.chipsStolen = 80;
            t.rolls = 17; t.rollSum = 62; t.topRolls = 3; t.tiles = 65; t.shopVisits = 2; t.casinoVisits = 1; t.commonWins = 10;
            t.bestGain = 56; t.bestCategory = name("kalambury");
            t.history.AddRange(new[] { 85, 127, 171, 64, 118, 180, 239, 292, 31, 89, 148, 211, 267, 302, 326, 338, 76 });

            t = g.Teams[1];
            t.chips = 177; t.crowns = 1; t.maxChips = 264; t.crownsBought = 1; t.spentOnCrowns = 200;
            t.itemsBought = 5; t.itemsUsed = 5; t.spentInShop = 150; t.theftsTried = 1;
            t.rolls = 17; t.rollSum = 58; t.topRolls = 2; t.tiles = 55; t.shopVisits = 2; t.casinoVisits = 0; t.commonWins = 4;
            t.bestGain = 49; t.bestCategory = name("znaneOsoby");
            t.history.AddRange(new[] { 71, 120, 166, 141, 173, 207, 188, 196, 233, 64, 88, 131, 112, 159, 134, 168, 177 });
            return g;
        }
    }
}
