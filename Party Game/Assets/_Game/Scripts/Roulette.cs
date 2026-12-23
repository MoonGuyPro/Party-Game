using System;
using System.Collections.Generic;
using UnityEngine;

namespace PartyGame
{
    public enum RouletteStage { Betting, Spinning, Result }

    /// <summary>
    /// European table (single zero): bet ids, the numbers they cover and their payouts.
    /// Inside bets: "n-17", "n-17-18", ... (sorted numbers). Outside: red, black, even, odd, low, high, d1-d3, c1-c3.
    /// </summary>
    public static class RouletteTable
    {
        public const int Numbers = 37;

        /// <summary>Pocket order on the wheel, clockwise.</summary>
        public static readonly int[] Wheel =
        {
            0, 32, 15, 19, 4, 21, 2, 25, 17, 34, 6, 27, 13, 36, 11, 30, 8, 23, 10,
            5, 24, 16, 33, 1, 20, 14, 31, 9, 22, 18, 29, 7, 28, 12, 35, 3, 26
        };

        static readonly HashSet<int> red = new() { 1, 3, 5, 7, 9, 12, 14, 16, 18, 19, 21, 23, 25, 27, 30, 32, 34, 36 };

        public static bool IsRed(int n) => red.Contains(n);

        public static Color ColorOf(int n) =>
            n == 0 ? new Color(0.05f, 0.5f, 0.2f) : IsRed(n) ? new Color(0.75f, 0.1f, 0.12f) : new Color(0.08f, 0.08f, 0.09f);

        public static string ColorName(int n) => n == 0 ? "zielone" : IsRed(n) ? "czerwone" : "czarne";

        static Dictionary<string, int[]> bets;

        static Dictionary<string, int[]> Bets
        {
            get
            {
                if (bets != null) return bets;
                bets = new Dictionary<string, int[]>();
                void Inside(params int[] n) => bets["n-" + string.Join("-", n)] = n;
                void Outside(string id, Predicate<int> covers)
                {
                    var list = new List<int>();
                    for (int n = 1; n < Numbers; n++) if (covers(n)) list.Add(n);
                    bets[id] = list.ToArray();
                }

                for (int n = 0; n < Numbers; n++) Inside(n);
                for (int n = 1; n < Numbers; n++)
                {
                    bool lastInRow = n % 3 == 0, lastRow = n > 33;
                    if (!lastInRow) Inside(n, n + 1);
                    if (!lastRow) Inside(n, n + 3);
                    if (!lastInRow && !lastRow) Inside(n, n + 1, n + 3, n + 4);
                    if (n % 3 != 1) continue;
                    Inside(n, n + 1, n + 2);
                    if (!lastRow) Inside(n, n + 1, n + 2, n + 3, n + 4, n + 5);
                }
                Inside(0, 1); Inside(0, 2); Inside(0, 3);
                Inside(0, 1, 2); Inside(0, 2, 3);
                Inside(0, 1, 2, 3);

                Outside("red", IsRed);
                Outside("black", n => !IsRed(n));
                Outside("even", n => n % 2 == 0);
                Outside("odd", n => n % 2 == 1);
                Outside("low", n => n <= 18);
                Outside("high", n => n >= 19);
                for (int i = 1; i <= 3; i++)
                {
                    int k = i;
                    Outside("d" + k, n => (n - 1) / 12 == k - 1);
                    Outside("c" + k, n => (n - 1) % 3 == k - 1);
                }
                return bets;
            }
        }

        public static IEnumerable<string> AllBetIds => Bets.Keys;

        /// <summary>Numbers a bet covers, or null when there is no such bet.</summary>
        public static int[] Covered(string id) => id != null && Bets.TryGetValue(id, out var n) ? n : null;

        /// <summary>Winnings per chip on top of the returned stake (35 for a single number, 1 for red...).</summary>
        public static int Odds(string id) => 36 / Covered(id).Length - 1;

        public static string Name(string id)
        {
            switch (id)
            {
                case "red": return "Czerwone";
                case "black": return "Czarne";
                case "even": return "Parzyste";
                case "odd": return "Nieparzyste";
                case "low": return "1–18";
                case "high": return "19–36";
                case "d1": return "1. tuzin";
                case "d2": return "2. tuzin";
                case "d3": return "3. tuzin";
                case "c1": return "Kolumna 1–34";
                case "c2": return "Kolumna 2–35";
                case "c3": return "Kolumna 3–36";
            }
            var n = Covered(id);
            if (n == null) return id;
            return n.Length == 1 ? "Numer " + n[0] : n.Length == 6 ? $"Numery {n[0]}–{n[5]}" : "Numery " + string.Join(", ", n);
        }

        /// <summary>
        /// Chip position of an inside bet on the number grid. x: 0–3 across a row of three numbers,
        /// y: 0–1 is the zero, 1–13 are the twelve rows. Same layout as on the phone page.
        /// </summary>
        public static Vector2 Position(int[] n)
        {
            if (n.Length == 1 && n[0] == 0) return new Vector2(1.5f, 0.5f);
            Vector2 sum = Vector2.zero;
            int count = 0;
            foreach (int k in n)
            {
                if (k == 0) continue;
                sum += new Vector2((k - 1) % 3 + 0.5f, (k - 1) / 3 + 1.5f);
                count++;
            }
            var p = sum / count;
            if (n[0] == 0) return new Vector2(n.Length == 4 ? 0f : p.x, 1f);
            if (n.Length is 3 or 6) p.x = 0f; // streets sit on the outer edge
            return p;
        }
    }

    public class RouletteBet
    {
        public string id;
        public int amount;
    }

    /// <summary>One roulette session: teams bet, the ball is spun, winnings are counted. No Unity scene access.</summary>
    public class RouletteGame
    {
        public RouletteStage Stage { get; private set; } = RouletteStage.Betting;
        public IReadOnlyList<int> Players => players;
        public int Spin { get; private set; } = 1;
        public int Spins { get; }
        /// <summary>Winning number; decided when the ball starts, shown only in the Result stage.</summary>
        public int Result { get; private set; } = -1;
        public float SpinStart { get; private set; }

        readonly List<int> players;
        readonly Dictionary<int, List<RouletteBet>> bets = new(); // in the order they were placed
        readonly HashSet<int> ready = new();
        readonly Dictionary<int, int> net = new();

        public RouletteGame(IEnumerable<int> teams, int spins)
        {
            players = new List<int>(teams);
            Spins = Mathf.Max(1, spins);
            foreach (int t in players) { bets[t] = new List<RouletteBet>(); net[t] = 0; }
        }

        public bool Plays(int team) => bets.ContainsKey(team);
        public bool IsReady(int team) => ready.Contains(team);
        public int Net(int team) => net.TryGetValue(team, out int n) ? n : 0;
        public bool LastSpin => Spin >= Spins;

        public int Stake(int team)
        {
            int sum = 0;
            if (bets.TryGetValue(team, out var list)) foreach (var b in list) sum += b.amount;
            return sum;
        }

        /// <summary>The team's bets with chips on the same spot added together.</summary>
        public List<RouletteBet> Bets(int team)
        {
            var merged = new List<RouletteBet>();
            if (!bets.TryGetValue(team, out var list)) return merged;
            foreach (var b in list)
            {
                var same = merged.Find(m => m.id == b.id);
                if (same != null) same.amount += b.amount;
                else merged.Add(new RouletteBet { id = b.id, amount = b.amount });
            }
            return merged;
        }

        public bool Place(int team, string id, int amount, int chips)
        {
            if (!CanEdit(team) || amount <= 0 || RouletteTable.Covered(id) == null) return false;
            if (amount > chips - Stake(team)) return false;
            bets[team].Add(new RouletteBet { id = id, amount = amount });
            return true;
        }

        public bool Undo(int team)
        {
            if (!CanEdit(team) || bets[team].Count == 0) return false;
            bets[team].RemoveAt(bets[team].Count - 1);
            return true;
        }

        public bool Clear(int team)
        {
            if (!CanEdit(team)) return false;
            bets[team].Clear();
            return true;
        }

        bool CanEdit(int team) => Stage == RouletteStage.Betting && Plays(team) && !IsReady(team);

        public bool SetReady(int team, bool on)
        {
            if (Stage != RouletteStage.Betting || !Plays(team)) return false;
            return on ? ready.Add(team) : ready.Remove(team);
        }

        /// <summary>Locks the bets, takes the stakes from the teams' chips and picks the number.</summary>
        public void StartSpin(IReadOnlyList<TeamState> teams, int number, float now)
        {
            if (Stage != RouletteStage.Betting) return;
            foreach (int t in players)
            {
                // The host may have lowered the chips after the bets were placed
                while (Stake(t) > teams[t].chips) bets[t].RemoveAt(bets[t].Count - 1);
                teams[t].chips -= Stake(t);
            }
            Result = number;
            SpinStart = now;
            Stage = RouletteStage.Spinning;
        }

        public static int Payout(string id, int amount, int number) =>
            Array.IndexOf(RouletteTable.Covered(id), number) >= 0 ? amount * (RouletteTable.Odds(id) + 1) : 0;

        /// <summary>Pays the winning bets out.</summary>
        public void Settle(IReadOnlyList<TeamState> teams)
        {
            if (Stage != RouletteStage.Spinning) return;
            foreach (int t in players)
            {
                int won = 0;
                foreach (var b in bets[t]) won += Payout(b.id, b.amount, Result);
                teams[t].chips += won;
                net[t] = won - Stake(t);
                teams[t].lastGain = net[t];
            }
            Stage = RouletteStage.Result;
        }

        public void NextSpin()
        {
            if (Stage != RouletteStage.Result || LastSpin) return;
            foreach (int t in players) { bets[t].Clear(); net[t] = 0; }
            ready.Clear();
            Result = -1;
            Spin++;
            Stage = RouletteStage.Betting;
        }
    }
}
