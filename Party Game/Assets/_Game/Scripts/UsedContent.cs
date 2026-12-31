using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PartyGame
{
    /// <summary>What was already drawn from one list (questions, words, photos...).</summary>
    public class UsedPool
    {
        readonly HashSet<string> used = new();
        readonly Action changed;
        public UsedPool(Action changed) => this.changed = changed;
        public IEnumerable<string> Values => used;
        public bool Contains(string key) => used.Contains(key);
        public bool Add(string key) { bool added = used.Add(key); if (added) changed(); return added; }
        public void Remove(string key) { if (used.Remove(key)) changed(); }
        public void Clear() { if (used.Count > 0) { used.Clear(); changed(); } }
    }

    /// <summary>Remembers drawn content in a file, so nothing repeats after a restart until its whole list has been used.</summary>
    public class UsedContent
    {
        [Serializable] class Entry { public string name; public List<string> used = new(); }
        [Serializable] class SaveFile { public List<Entry> lists = new(); }

        public readonly UsedPool Familiada, Quiz, Films, Words, KtoWiecej, Photos;
        readonly List<(string name, UsedPool pool)> pools = new();
        bool dirty;

        public static string DefaultPath => Path.Combine(Application.persistentDataPath, "used.json");

        public UsedContent()
        {
            UsedPool Pool(string name) { var p = new UsedPool(() => dirty = true); pools.Add((name, p)); return p; }
            Familiada = Pool("familiada");
            Quiz = Pool("quiz2026");
            Films = Pool("film");
            Words = Pool("znaneOsoby");
            KtoWiecej = Pool("ktoWiecej");
            Photos = Pool("theFloor");
        }

        public void Clear()
        {
            foreach (var (_, pool) in pools) pool.Clear();
        }

        public void Load(string path)
        {
            try
            {
                if (!File.Exists(path)) return;
                var file = JsonUtility.FromJson<SaveFile>(File.ReadAllText(path));
                if (file?.lists == null) return;
                foreach (var entry in file.lists)
                    foreach (var (name, pool) in pools)
                        if (name == entry.name) foreach (var key in entry.used) pool.Add(key);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[UsedContent] Nie udało się wczytać użytych pytań: " + e.Message);
            }
            dirty = false;
        }

        public void SaveIfChanged(string path)
        {
            if (!dirty) return;
            dirty = false;
            var file = new SaveFile();
            foreach (var (name, pool) in pools) file.lists.Add(new Entry { name = name, used = new List<string>(pool.Values) });
            try
            {
                File.WriteAllText(path, JsonUtility.ToJson(file, true));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[UsedContent] Nie udało się zapisać użytych pytań: " + e.Message);
            }
        }
    }
}
