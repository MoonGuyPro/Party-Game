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
    /// Settings menu values: category scoring, which categories are on and how many tiles of each the board has.
    /// Saved to settings.json in the player's data folder and applied over GameConfig.
    /// </summary>
    public static class GameSettings
    {
        public const string TilePrefix = "tiles.";
        public const string OnPrefix = "on.";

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
                bool words = r.categoryId == cfg.drawnWordsCategoryId;
                if (words) list.Add(new SettingEntry { key = "words.points", group = g, label = "Punkty za hasło losowane przez grę", value = cfg.drawnWordsPoints, min = 0, max = 200 });
                list.Add(new SettingEntry { key = $"rule.{r.categoryId}.points", group = g, label = words ? $"Punkty za hasło z karty {r.cardSource}" : "Punkty za odpowiedź", value = r.pointsPerAnswer, min = 0, max = 200 });
                list.Add(new SettingEntry { key = $"rule.{r.categoryId}.count", group = g, label = "Liczba pytań", value = r.maxAnswers, min = 1, max = 9 });
                list.Add(new SettingEntry { key = $"rule.{r.categoryId}.time", group = g, label = "Czas w sekundach (0 = bez limitu)", value = r.timeSeconds, min = 0, max = 600, step = 5 });
            }

            string qz = Name(cfg.quizCategoryId);
            list.Add(new SettingEntry { key = "quiz.points", group = qz, label = "Punkty za wydarzenie", value = cfg.quizPoints, min = 0, max = 200 });
            list.Add(new SettingEntry { key = "quiz.count", group = qz, label = "Liczba zdjęć do ułożenia", value = cfg.quizPhotos, min = 1, max = 6 });

            list.Add(new SettingEntry { key = "challenge.points", group = Name(cfg.challengeCategoryId), label = "Punkty (zysk albo strata)", value = cfg.challengePoints, min = 0, max = 200 });

            string kw = Name(cfg.ktoWiecejCategoryId);
            list.Add(new SettingEntry { key = "ktoWiecej.points", group = kw, label = "Punkty (zysk albo strata)", value = cfg.ktoWiecejPoints, min = 0, max = 200 });
            list.Add(new SettingEntry { key = "ktoWiecej.time", group = kw, label = "Czas w sekundach", value = cfg.ktoWiecejSeconds, min = 5, max = 600, step = 5 });

            list.Add(new SettingEntry { key = "roulette.spins", group = Name(cfg.rouletteCategoryId), label = "Liczba losowań w jednej grze", value = cfg.rouletteSpins, min = 1, max = 10 });

            list.Add(new SettingEntry { key = "familiada.points", group = Name(cfg.familiadaCategoryId), label = "Punkty dla drużyny", value = cfg.familiadaPoints, min = 0, max = 500, step = 5 });

            list.Add(new SettingEntry { key = "floor.time", group = Name(cfg.floorCategoryId), label = "Czas drużyny w sekundach (zdjęcia)", value = cfg.floorSeconds, min = 5, max = 600, step = 5 });

            foreach (var r in cfg.commonAwardRules)
            {
                if (r.categoryId == cfg.familiadaCategoryId) continue; // fixed prize above
                string g = Name(r.categoryId);
                if (r.SingleShot)
                    list.Add(new SettingEntry { key = $"award.{r.categoryId}.points", group = g, label = "Punkty dla drużyny", value = r.pointsPerAnswer, min = 0, max = 500, step = 5 });
                else
                {
                    list.Add(new SettingEntry { key = $"award.{r.categoryId}.points", group = g, label = "Punkty za odpowiedź", value = r.pointsPerAnswer, min = 0, max = 200 });
                    list.Add(new SettingEntry { key = $"award.{r.categoryId}.count", group = g, label = "Liczba odpowiedzi", value = r.maxAnswers, min = 2, max = 20 });
                }
            }

            for (int i = 0; i < cfg.crownPrices.Length; i++)
                list.Add(new SettingEntry { key = $"crown.{i + 1}", group = "Korony", label = $"Cena {i + 1}. korony w grze", value = cfg.crownPrices[i], min = 0, max = 1000, step = 10 });

            foreach (var item in cfg.shopItems)
                list.Add(new SettingEntry { key = $"shop.{item.id}.price", group = "Sklep — ceny przedmiotów", label = item.name, value = item.price, min = 0, max = 1000, step = 5 });
            foreach (var item in cfg.shopItems)
                if (item.effect == ItemEffect.StealChips)
                    list.Add(new SettingEntry { key = $"shop.{item.id}.amount", group = "Sklep — ceny przedmiotów", label = $"{item.name}: ile żetonów kradnie", value = item.amount, min = 5, max = 1000, step = 5 });
            foreach (var item in cfg.shopItems)
                if (item.effect == ItemEffect.StealChips)
                    list.Add(new SettingEntry { key = $"shop.{item.id}.uses", group = "Sklep — ceny przedmiotów", label = $"{item.name}: ile razy można użyć", value = item.uses, min = 1, max = 20 });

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
                    case "words":
                        cfg.drawnWordsPoints = v;
                        break;
                    case "quiz":
                        if (k[1] == "points") cfg.quizPoints = v; else cfg.quizPhotos = v;
                        break;
                    case "challenge":
                        cfg.challengePoints = v;
                        break;
                    case "ktoWiecej":
                        if (k[1] == "points") cfg.ktoWiecejPoints = v; else cfg.ktoWiecejSeconds = v;
                        break;
                    case "floor":
                        cfg.floorSeconds = v;
                        break;
                    case "familiada":
                        cfg.familiadaPoints = v;
                        break;
                    case "roulette":
                        cfg.rouletteSpins = v;
                        break;
                    case "award":
                        var award = cfg.GetCommonAward(k[1]);
                        if (award == null) break;
                        if (k[2] == "points") award.pointsPerAnswer = v; else award.maxAnswers = v;
                        break;
                    case "crown":
                        if (int.TryParse(k[1], out int nth) && nth >= 1 && nth <= cfg.crownPrices.Length) cfg.crownPrices[nth - 1] = v;
                        break;
                    case "shop":
                        int idx = cfg.ShopItemIndex(k[1]);
                        if (idx < 0) break;
                        if (k[2] == "amount") cfg.shopItems[idx].amount = v;
                        else if (k[2] == "uses") cfg.shopItems[idx].uses = v;
                        else cfg.shopItems[idx].price = v;
                        break;
                    case "items":
                        var items = cfg.GetCommonItems(k[1]);
                        if (items == null) break;
                        if (k[2] == "points") items.pointsPerItem = v; else items.items = v;
                        break;
                }
            }
        }

        // Categories on (1) and off (0)

        public static List<SettingEntry> DescribeCategories(GameConfig cfg, BoardData data)
        {
            var list = new List<SettingEntry>();
            foreach (var c in data.categories)
            {
                bool common = Array.IndexOf(cfg.commonCategoryIds, c.id) >= 0;
                if (!common && !IsPlaced(c)) continue;
                list.Add(new SettingEntry { key = OnPrefix + c.id, group = common ? CommonGroup : BoardGroup, label = c.name, value = cfg.IsOn(c.id) ? 1 : 0, min = 0, max = 1 });
            }
            return list;
        }

        public const string BoardGroup = "Na planszy", CommonGroup = "Wspólne (między rundami)";

        public static void ApplyCategories(GameConfig cfg, List<SettingEntry> categories)
        {
            var off = new List<string>();
            foreach (var e in categories) if (e.value == 0) off.Add(e.key.Substring(OnPrefix.Length));
            cfg.disabledCategoryIds = off.ToArray();
            // An item that leads to a category nobody plays is not sold
            if (!cfg.IsOn(cfg.forcedCategoryId)) cfg.shopItems = Array.FindAll(cfg.shopItems, i => i.effect != ItemEffect.ForceCategory);
        }

        /// <summary>Tile shares of the categories that are on.</summary>
        public static List<SettingEntry> OnlyOn(List<SettingEntry> tiles, List<SettingEntry> categories) =>
            tiles.FindAll(t => categories.Find(c => c.key == OnPrefix + t.key.Substring(TilePrefix.Length)) is not { value: 0 });

        /// <summary>
        /// Turns a category on or off. The shares of the other board categories change in proportion, so they still add up to 100%.
        /// One category of each group has to stay on, otherwise nothing changes and the result is false.
        /// </summary>
        public static bool Toggle(SettingEntry category, List<SettingEntry> categories, List<SettingEntry> tiles)
        {
            bool on = category.value == 0;
            if (!on && !categories.Exists(c => c != category && c.group == category.group && c.value == 1)) return false;
            category.value = on ? 1 : 0;
            var own = tiles.Find(t => t.key == TilePrefix + category.key.Substring(OnPrefix.Length));
            if (own == null) return true;

            var others = OnlyOn(tiles, categories);
            others.Remove(own);
            if (on) own.value = own.value > 0 ? Mathf.Min(own.value, 90) : 10; // an off category remembers its share
            var shares = TileCounts(others, on ? 100 - own.value : 100);
            if (shares.Count > 0) foreach (var e in others) e.value = shares[e.key.Substring(TilePrefix.Length)];
            else if (on) own.value = 100;
            else others[0].value = 100;
            return true;
        }

        // Board distribution (percent of category tiles; start is not counted)

        /// <summary>Can have its own tiles ("off" in board.json: none by default).</summary>
        public static bool IsPlaced(CategoryDef c) => c.kind is "category" or "off";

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
                list.Add(new SettingEntry { key = TilePrefix + c.id, group = "Plansza", label = c.name, value = pct, min = 0, max = 100 });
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

        /// <summary>
        /// Re-colours the board's tiles to match the counts, spreading each category evenly:
        /// tiles of the same category close to each other (by walking distance) are penalised,
        /// and swaps are tried (simulated annealing) until the layout is as even as it gets.
        /// Different ways from the start or a fork lead to different categories after the same number of steps (up to maxSteps).
        /// The "?" tiles are put over it later, see Board.UpdateMystery.
        /// </summary>
        public static void AssignTileTypes(BoardData data, Dictionary<string, int> counts, int seed, int maxSteps)
        {
            var pool = new List<int>();
            foreach (var t in data.tiles)
            {
                var c = data.GetCategory(t.type);
                if (c == null || c.kind != "start") pool.Add(t.id);
            }

            var bag = new List<string>();
            foreach (var kv in counts) for (int i = 0; i < kv.Value; i++) bag.Add(kv.Key);
            if (bag.Count != pool.Count || pool.Count < 2) return;

            // Category per pool slot, as small ints
            var ids = new List<string>(counts.Keys);
            var type = new int[pool.Count];
            var rng = new System.Random(seed);
            for (int i = bag.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (bag[i], bag[j]) = (bag[j], bag[i]);
            }
            for (int i = 0; i < pool.Count; i++) type[i] = ids.IndexOf(bag[i]);

            // Ideal gap: tiles divided by how many of the most common category there are
            int maxCount = 0;
            foreach (var kv in counts) maxCount = Mathf.Max(maxCount, kv.Value);
            int radius = Mathf.Clamp(Mathf.FloorToInt((float)pool.Count / Mathf.Max(1, maxCount)) - 1, 2, 10);

            // Nearby slots with their penalty weight
            var slotOf = new Dictionary<int, int>();
            for (int i = 0; i < pool.Count; i++) slotOf[pool[i]] = i;
            var near = new List<(int slot, float w)>[pool.Count];
            for (int i = 0; i < pool.Count; i++)
            {
                near[i] = new List<(int, float)>();
                var dist = data.Distances(pool[i]);
                for (int j = 0; j < pool.Count; j++)
                {
                    if (j == i) continue;
                    int d = dist[pool[j]];
                    if (d > radius) continue;
                    float w = (radius + 1 - d) * (radius + 1 - d);
                    if (d == 1) w += 200f; // neighbours must differ
                    near[i].Add((j, w));
                }
            }

            foreach (var pair in data.ChoicePairs(maxSteps))
            {
                if (!slotOf.TryGetValue(pair.Key.a, out int a) || !slotOf.TryGetValue(pair.Key.b, out int b)) continue;
                near[a].Add((b, 150f * pair.Value));
                near[b].Add((a, 150f * pair.Value));
            }

            float Cost(int slot, int cat)
            {
                float c = 0f;
                foreach (var (j, w) in near[slot]) if (type[j] == cat) c += w;
                return c;
            }

            float temp = 30f;
            const int Iterations = 300000;
            float cool = Mathf.Pow(0.01f / temp, 1f / Iterations);
            for (int it = 0; it < Iterations; it++, temp *= cool)
            {
                int a = rng.Next(pool.Count), b = rng.Next(pool.Count);
                int ta = type[a], tb = type[b];
                if (ta == tb) continue;
                float before = Cost(a, ta) + Cost(b, tb);
                type[a] = tb; type[b] = ta;
                float after = Cost(a, tb) + Cost(b, ta);
                float delta = after - before;
                if (delta > 0f && rng.NextDouble() >= Mathf.Exp(-delta / temp))
                {
                    type[a] = ta; type[b] = tb; // undo
                }
            }

            for (int i = 0; i < pool.Count; i++) data.tiles[pool[i]].type = ids[type[i]];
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
