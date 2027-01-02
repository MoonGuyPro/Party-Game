using System.Collections.Generic;
using UnityEngine;

namespace PartyGame
{
    public static class Mats
    {
        static readonly Dictionary<string, Material> cache = new();

        /// <summary>Materials from Resources/Mats: thanks to them the shaders and their variants are included in a build.</summary>
        static Material Base(string name) => Resources.Load<Material>("Mats/" + name);

        public static Material Lit(Color color, float smoothness = 0.2f, float metallic = 0f)
        {
            string key = $"lit{color}{smoothness}{metallic}";
            if (cache.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Base("Lit")) { color = color };
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", metallic);
            return cache[key] = m;
        }

        public static Material Emissive(Color color, float intensity)
        {
            string key = $"emi{color}{intensity}";
            if (cache.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Base("Emissive")) { color = color };
            m.SetFloat("_Smoothness", 0.8f);
            m.SetFloat("_Metallic", 0.9f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", color * intensity);
            return cache[key] = m;
        }

        public static Material Transparent(Color color)
        {
            string key = $"tr{color}";
            if (cache.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Base("Transparent"));
            m.SetFloat("_Surface", 1);
            m.SetFloat("_Blend", 0);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_ZWrite", 0);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            m.SetColor("_BaseColor", color);
            return cache[key] = m;
        }

        /// <summary>Unlit alpha-blended material showing a texture (icons lying on tiles).</summary>
        public static Material Decal(Texture2D tex)
        {
            string key = "decal" + tex.GetInstanceID();
            if (cache.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Base("Transparent"));
            m.SetFloat("_Surface", 1);
            m.SetFloat("_Blend", 0);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            return cache[key] = m;
        }

        public static Transform Prim(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localScale, Material mat, string name = null)
        {
            var go = GameObject.CreatePrimitive(type);
            if (name != null) go.name = name;
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go.transform;
        }
    }
}
