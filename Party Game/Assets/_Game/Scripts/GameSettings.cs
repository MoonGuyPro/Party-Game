using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PartyGame
{
    /// <summary>One number the players can change in the Settings menu.</summary>
    public class SettingEntry
    {
        public string key;
        public string group;
        public string label;
        public int value;
        public int min;
        public int max = 999;
        public int step = 1;
    }

    /// <summary>
    /// Settings menu values: category scoring and how many tiles of each category the board has.
    /// Saved to settings.json in the player's data folder and applied over GameConfig.
    /// </summary>
    public static class GameSettings
    {
        public const string TilePrefix = "tiles.";

        [Serializable] class Pair { public string key; public int value; }
        [Serializable] class SaveFile { public List<Pair> values = new(); }

        static string FilePath => Path.Combine(Application.persistentDataPath, "settings.json");

        // Scoring

        public static List<SettingEntry> DescribeScoring(GameConfig cfg, BoardData data)
        {
            var list = new List<SettingEntry>();
            string Name(string id) => data?.GetCategory(id)?.name ?? id;

            foreach (var r in cfg.categoryRules)
            {
                string g = Name(r.categoryId);
                list.Add(new SettingEntry { key = $"rule.{r.categoryId}.points", group = g, label = "Punkty za odpowiedź", value = r.pointsPerAnswer, min = 0, max = 200 });
                list.Add(new SettingEntry { key = $"rule.{r.categoryId}.count", group = g, label = "Liczba pytań", value = r.maxAnswers, min = 1, max = 9 });
                list.Add(new SettingEntry { key = $"rule.{r.categoryId}.time", group = g, label = "Czas w sekundach (0 = bez limitu)", value = r.timeSeconds, min = 0, max = 600, step = 5 });
            }

            string h = Name(cfg.hitsterCategoryId);
            list.Add(new SettingEntry { key = "hitster.points", group = h, label = "Punkty za piosenkę", value = cfg.hitsterPointsPerSong, min = 0, max = 200 });
            list.Add(new SettingEntry { key = "hitster.songs", group = h, label = "Liczba piosenek", value = cfg.hitsterSongs, min = 1, max = 20 });

            list.Add(new SettingEntry { key = "challenge.points", group = Name(cfg.challengeCategoryId), label = "Punkty (zysk albo strata)", value = cfg.challengePoints, min = 0, max = 200 });

            string kw = Name(cfg.ktoWiecejCategoryId);
            list.Add(new SettingEntry { key = "ktoWiecej.points", group = kw, label = "Punkty (zysk albo strata)", value = cfg.ktoWiecejPoints, min = 0, max = 200 });
            list.Add(new SettingEntry { key = "ktoWiecej.time", group = kw, label = "Czas w sekundach", value = cfg.ktoWiecejSeconds, min = 5, max = 600, step = 5 });

            foreach (var r in cfg.commonAwardRules)
            {
                string g = Name(r.categoryId);
                if (r.SingleShot)
                    list.Add(new SettingEntry { key = $"award.{r.categoryId}.points", group = g, label = "Punkty dla drużyny", value = r.pointsPerAnswer, min = 0, max = 500, step = 5 });
                else
                {
                    list.Add(new SettingEntry { key = $"award.{r.categoryId}.points", group = g, label = "Punkty za odpowiedź", value = r.pointsPerAnswer, min = 0, max = 200 });
                    list.Add(new SettingEntry { key = $"award.{r.categoryId}.count", group = g, label = "Liczba odpowiedzi", value = r.maxAnswers, min = 2, max = 20 });
                }
            }

            foreach (var item in cfg.shopItems)
                list.Add(new SettingEntry { key = $"shop.{item.id}.price", group = "Sklep — ceny przedmiotów", label = item.name, value = item.price, min = 0, max = 1000, step = 5 });

            foreach (var r in cfg.commonItemsRules)
            {
                string g = Name(r.categoryId);
                list.Add(new SettingEntry { key = $"items.{r.categoryId}.points", group = g, label = $"Punkty za: {r.itemName.ToLower()}", value = r.pointsPerItem, min = 0, max = 200 });
                list.Add(new SettingEntry { key = $"items.{r.categoryId}.count", group = g, label = $"Liczba (gra: {r.itemName.ToLower()})", value = r.items, min = 1, max = 20 });
            }
            return list;
        }

        public static void ApplyScoring(GameConfig cfg, List<SettingEntry> entries)
        {
            foreach (var e in entries)
            {
                string[] k = e.key.Split('.');
                int v = e.value;
                switch (k[0])
                {
                    case "rule":
                        var rule = cfg.GetRule(k[1]);
                        if (rule == null) break;
                        if (k[2] == "points") rule.pointsPerAnswer = v;
                        else if (k[2] == "count") rule.maxAnswers = v;
                        else if (k[2] == "time") rule.timeSeconds = v;
                        break;
                    case "hitster":
                        if (k[1] == "points") cfg.hitsterPointsPerSong = v; else cfg.hitsterSongs = v;
                        break;
                    case "challenge":
                        cfg.challengePoints = v;
                        break;
                    case "ktoWiecej":
                        if (k[1] == "points") cfg.ktoWiecejPoints = v; else cfg.ktoWiecejSeconds = v;
                        break;
                    case "award":
                        var award = cfg.GetCommonAward(k[1]);
                        if (award == null) break;
                        if (k[2] == "points") award.pointsPerAnswer = v; else award.maxAnswers = v;
                        break;
                    case "shop":
                        int idx = cfg.ShopItemIndex(k[1]);
                        if (idx >= 0) cfg.shopItems[idx].price = v;
                        break;
                    case "items":
                        var items = cfg.GetCommonItems(k[1]);
                        if (items == null) break;
                        if (k[2] == "points") items.pointsPerItem = v; else items.items = v;
                        break;
                }
            }
        }

        // Board distribution (percent of category tiles; start is not counted)

        public static bool IsPlaced(CategoryDef c) => c.kind is "category" or "mystery";

        public static List<SettingEntry> DescribeTiles(BoardData data)
        {
            var counts = new Dictionary<string, int>();
            int total = 0;
            foreach (var t in data.tiles)
            {
                var c = data.GetCategory(t.type);
                if (c == null || !IsPlaced(c)) continue;
                counts[t.type] = counts.TryGetValue(t.type, out int n) ? n + 1 : 1;
                total++;
            }

            var list = new List<SettingEntry>();
            foreach (var c in data.categories)
            {
                if (!IsPlaced(c)) continue;
                counts.TryGetValue(c.id, out int n);
                int pct = total > 0 ? Mathf.RoundToInt(n * 100f / total) : 0;
                list.Add(new SettingEntry { key = TilePrefix + c.id, group = "Plansza", label = c.kind == "mystery" ? "? (losowa)" : c.name, value = pct, min = 0, max = 100 });
            }
            return list;
        }

        public static int PlacedTileCount(BoardData data)
        {
            int n = 0;
            foreach (var t in data.tiles)
            {
                var c = data.GetCategory(t.type);
                if (c == null || c.kind != "start") n++;
            }
            return n;
        }

        /// <summary>Turns percentages into whole tile counts that add up to total (largest remainder).</summary>
        public static Dictionary<string, int> TileCounts(List<SettingEntry> tiles, int total)
        {
            var result = new Dictionary<string, int>();
            int sum = 0;
            foreach (var e in tiles) sum += Mathf.Max(0, e.value);
            if (sum <= 0) return result;

            var rest = new List<(string id, float frac)>();
            int given = 0;
            foreach (var e in tiles)
            {
                string id = e.key.Substring(TilePrefix.Length);
                float exact = Mathf.Max(0, e.value) * (float)total / sum;
                int whole = Mathf.FloorToInt(exact);
                result[id] = whole;
                given += whole;
                rest.Add((id, exact - whole));
            }
            rest.Sort((a, b) => b.frac.CompareTo(a.frac));
            for (int i = 0; given < total && rest.Count > 0; i = (i + 1) % rest.Count, given++) result[rest[i].id]++;
            return result;
        }

        /// <summary>Re-colours the board's tiles to match the counts, keeping neighbours different where possible.</summary>
        public static void AssignTileTypes(BoardData data, Dictionary<string, int> counts, int seed)
        {
            var pool = new List<int>();
            foreach (var t in data.tiles)
            {
                var c = data.GetCategory(t.type);
                if (c == null || c.kind != "start") pool.Add(t.id);
            }

            var bag = new List<string>();
            foreach (var kv in counts) for (int i = 0; i < kv.Value; i++) bag.Add(kv.Key);
            if (bag.Count != pool.Count) return;

            var rng = new System.Random(seed);
            for (int i = bag.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (bag[i], bag[j]) = (bag[j], bag[i]);
            }
            for (int i = 0; i < pool.Count; i++) data.tiles[pool[i]].type = bag[i];

            int Clashes(int id)
            {
                int n = 0;
                foreach (int nb in data.Neighbours(id))
                    if (data.tiles[nb].type == data.tiles[id].type) n++;
                return n;
            }

            var bad = new List<int>();
            for (int iter = 0; iter < 200000; iter++)
            {
                if (iter % 50 == 0)
                {
                    bad.Clear();
                    foreach (int id in pool) if (Clashes(id) > 0) bad.Add(id);
                    if (bad.Count == 0) break;
                }
                int a = bad[rng.Next(bad.Count)], b = pool[rng.Next(pool.Count)];
                int before = Clashes(a) + Clashes(b);
                (data.tiles[a].type, data.tiles[b].type) = (data.tiles[b].type, data.tiles[a].type);
                if (Clashes(a) + Clashes(b) > before)
                    (data.tiles[a].type, data.tiles[b].type) = (data.tiles[b].type, data.tiles[a].type);
            }
        }

        // Save file

        public static Dictionary<string, int> Load()
        {
            var result = new Dictionary<string, int>();
            try
            {
                if (!File.Exists(FilePath)) return result;
                var file = JsonUtility.FromJson<SaveFile>(File.ReadAllText(FilePath));
                if (file?.values != null) foreach (var p in file.values) result[p.key] = p.value;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Settings] Nie udało się wczytać ustawień: " + e.Message);
            }
            return result;
        }

        public static void Save(IEnumerable<SettingEntry> entries)
        {
            var file = new SaveFile();
            foreach (var e in entries) file.values.Add(new Pair { key = e.key, value = e.value });
            try
            {
                File.WriteAllText(FilePath, JsonUtility.ToJson(file, true));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Settings] Nie udało się zapisać ustawień: " + e.Message);
            }
        }

        public static void Delete()
        {
            try { if (File.Exists(FilePath)) File.Delete(FilePath); } catch { }
        }

        /// <summary>Overwrites entry values with saved ones where a saved value exists.</summary>
        public static void Fill(List<SettingEntry> entries, Dictionary<string, int> saved)
        {
            foreach (var e in entries)
                if (saved.TryGetValue(e.key, out int v)) e.value = Mathf.Clamp(v, e.min, e.max);
        }
    }
}
