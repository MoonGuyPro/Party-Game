using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PartyGame
{
    /// <summary>Photos loaded from disk; only the ones asked for last stay in memory.</summary>
    public class PhotoCache
    {
        readonly Dictionary<string, Texture2D> loaded = new();

        /// <summary>The photo, or null when it is not loaded or cannot be read.</summary>
        public Texture2D Get(string path) => path != null && loaded.TryGetValue(path, out var tex) ? tex : null;

        /// <summary>Loads these photos and frees all the others. Nulls are skipped.</summary>
        public void Keep(params string[] paths)
        {
            if (loaded.Count > 0)
                foreach (var path in new List<string>(loaded.Keys))
                    if (System.Array.IndexOf(paths, path) < 0)
                    {
                        if (loaded[path] != null) Object.Destroy(loaded[path]);
                        loaded.Remove(path);
                    }
            foreach (var path in paths) Load(path);
        }

        void Load(string path)
        {
            if (path == null || loaded.ContainsKey(path)) return;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            try
            {
                if (tex.LoadImage(File.ReadAllBytes(path), true)) { loaded[path] = tex; return; }
            }
            catch (IOException e) { Debug.LogWarning($"[PhotoCache] {path}: {e.Message}"); }
            Object.Destroy(tex);
            loaded[path] = null;
        }
    }
}
