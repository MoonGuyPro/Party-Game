using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PartyGame
{
    public enum TileKind { Start, Category, Gambling, Drink, Mystery }

    [Serializable]
    public class CategoryDef
    {
        public string id;
        public string name;
        public string color;
        public string kind;

        public Color UnityColor => ColorUtility.TryParseHtmlString(color, out var c) ? c : Color.magenta;

        public bool CommonOnly => kind == "common";

        public TileKind Kind => kind switch
        {
            "start" => TileKind.Start,
            "gambling" => TileKind.Gambling,
            "drink" => TileKind.Drink,
            "mystery" => TileKind.Mystery,
            _ => TileKind.Category,
        };
    }

    [Serializable]
    public class TileDef
    {
        public int id;
        public string type;
        public int x, z;
        public int[] next;
        public bool crownSpot;
        public bool casino;
        public bool shop;

        /// <summary>Category hidden under the "?" while the tile is one; null when it is not.</summary>
        [NonSerialized] public string baseType;
        public string OwnType => baseType ?? type;
    }

    [Serializable]
    public class BoardData
    {
        public float tileSpacing = 2f;
        public List<CategoryDef> categories = new();
        public List<TileDef> tiles = new();

        public const string RelativePath = "Content/board.json";

        public static BoardData LoadFromStreamingAssets()
        {
            string path = Path.Combine(Application.streamingAssetsPath, RelativePath);
            if (!File.Exists(path))
                throw new FileNotFoundException($"Brak pliku planszy: {path}");
            var data = JsonUtility.FromJson<BoardData>(File.ReadAllText(path));
            data.Validate();
            return data;
        }

        public CategoryDef GetCategory(string id)
        {
            foreach (var c in categories)
                if (c.id == id) return c;
            return null;
        }

        public List<int> CrownSpots()
        {
            var list = new List<int>();
            foreach (var t in tiles) if (t.crownSpot) list.Add(t.id);
            return list;
        }

        List<int>[] neighbours;

        /// <summary>Tiles linked to this one in either direction (pawns can walk both ways).</summary>
        public IReadOnlyList<int> Neighbours(int id)
        {
            if (neighbours == null)
            {
                neighbours = new List<int>[tiles.Count];
                for (int i = 0; i < tiles.Count; i++) neighbours[i] = new List<int>();
                foreach (var t in tiles)
                    foreach (int n in t.next)
                    {
                        if (!neighbours[t.id].Contains(n)) neighbours[t.id].Add(n);
                        if (!neighbours[n].Contains(t.id)) neighbours[n].Add(t.id);
                    }
            }
            return neighbours[id];
        }

        // BFS over links in both directions
        public int[] Distances(int from)
        {
            var dist = new int[tiles.Count];
            for (int i = 0; i < dist.Length; i++) dist[i] = int.MaxValue;
            var queue = new Queue<int>();
            dist[from] = 0;
            queue.Enqueue(from);
            while (queue.Count > 0)
            {
                int a = queue.Dequeue();
                foreach (int b in Neighbours(a))
                    if (dist[b] == int.MaxValue) { dist[b] = dist[a] + 1; queue.Enqueue(b); }
            }
            return dist;
        }

        /// <summary>Tiles where a pawn going from a tile to its neighbour can end after this many steps; more than one when another fork is on the way.</summary>
        public List<int> Landings(int from, int to, int steps)
        {
            var at = new HashSet<(int tile, int from)> { (to, from) };
            for (int step = 1; step < steps; step++)
            {
                var next = new HashSet<(int, int)>();
                foreach (var (tile, last) in at)
                {
                    var links = Neighbours(tile);
                    foreach (int n in links) if (n != last || links.Count == 1) next.Add((n, tile));
                }
                at = next;
            }
            var result = new List<int>();
            foreach (var (tile, _) in at) if (!result.Contains(tile)) result.Add(tile);
            return result;
        }

        /// <summary>
        /// Pairs of tiles a team can choose between: reached with the same number of steps (up to maxSteps) by going
        /// different ways from the start or a fork. The weight is 1 when these are the only two tiles for that number,
        /// less when later forks give more of them.
        /// </summary>
        public Dictionary<(int a, int b), float> ChoicePairs(int maxSteps)
        {
            var pairs = new Dictionary<(int a, int b), float>();
            foreach (var fork in tiles)
            {
                var ways = Neighbours(fork.id);
                if (ways.Count < 3 && GetCategory(fork.type)?.Kind != TileKind.Start) continue;
                var at = new List<HashSet<(int tile, int from)>>(); // per way: where the pawn can be now
                foreach (int n in ways) at.Add(new HashSet<(int, int)> { (n, fork.id) });
                for (int step = 1; step <= maxSteps; step++)
                {
                    var ends = at.ConvertAll(states => { var set = new HashSet<int>(); foreach (var s in states) set.Add(s.tile); return set; });
                    for (int i = 0; i < ends.Count; i++)
                        for (int j = i + 1; j < ends.Count; j++)
                            foreach (int a in ends[i])
                                foreach (int b in ends[j])
                                {
                                    if (a == b) continue;
                                    var key = a < b ? (a, b) : (b, a);
                                    float w = 1f / (ends[i].Count * ends[j].Count);
                                    if (!pairs.TryGetValue(key, out float old) || w > old) pairs[key] = w;
                                }
                    for (int i = 0; i < at.Count; i++)
                    {
                        var next = new HashSet<(int, int)>();
                        foreach (var (tile, from) in at[i])
                        {
                            var links = Neighbours(tile);
                            foreach (int n in links) if (n != from || links.Count == 1) next.Add((n, tile));
                        }
                        at[i] = next;
                    }
                }
            }
            return pairs;
        }

        void Validate()
        {
            for (int i = 0; i < tiles.Count; i++)
            {
                var t = tiles[i];
                if (t.id != i) Debug.LogWarning($"[Board] Tile at index {i} has id {t.id}.");
                if (GetCategory(t.type) == null) Debug.LogWarning($"[Board] Tile {t.id}: unknown type '{t.type}'.");
                if (t.next == null || t.next.Length == 0) Debug.LogWarning($"[Board] Tile {t.id} has no next tile.");
                else foreach (var n in t.next)
                    if (n < 0 || n >= tiles.Count) Debug.LogWarning($"[Board] Tile {t.id}: next {n} out of range.");
            }
        }
    }
}
