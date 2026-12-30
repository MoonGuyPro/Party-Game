using System;
using System.Collections.Generic;
using UnityEngine;

namespace PartyGame
{
    /// <summary>
    /// Category icons drawn in code (white shape with a dark outline, transparent background).
    /// Shapes are distance functions in a -1..1 square, +y up.
    /// </summary>
    public static class TileIcons
    {
        const int Size = 128;
        static readonly Dictionary<string, Texture2D> cache = new();

        public const string QuestionMarkId = "?";

        public static Texture2D Get(string categoryId)
        {
            if (categoryId == null) return null;
            if (cache.TryGetValue(categoryId, out var tex) && tex != null) return tex;
            Func<Vector2, float>[] shape = categoryId switch
            {
                "pubQuiz" => new Func<Vector2, float>[] { BeerMug, BrainFoam },
                "tabu" => new Func<Vector2, float>[] { Face, Hand },
                _ => null,
            };
            if (shape != null)
            {
                tex = Render(shape);
                tex.name = "Icon_" + categoryId;
                cache[categoryId] = tex;
                return tex;
            }
            Func<Vector2, float> single = categoryId switch
            {
                "kalambury" => Mime,
                QuestionMarkId => QuestionMark,
                "znaneOsoby" => Star,
                "hitster" => Notes,
                "film" => Clapper,
                "quiz2026" => Calendar,
                _ => null,
            };
            if (single == null) return null;
            tex = Render(single);
            tex.name = "Icon_" + categoryId;
            cache[categoryId] = tex;
            return tex;
        }

        static Texture2D Render(Func<Vector2, float> sdf) => Render(new[] { sdf });

        // Layers are drawn in order, each with its own outline, so later shapes sit on top
        static Texture2D Render(Func<Vector2, float>[] layers)
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            var px = new Color32[Size * Size];
            float pixel = 2f / Size;
            const float outline = 0.07f;
            var fill = new Color(1f, 1f, 1f);
            var edge = new Color(0.08f, 0.08f, 0.1f);
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                var p = new Vector2((x + 0.5f) / Size * 2f - 1f, (y + 0.5f) / Size * 2f - 1f);
                var c = new Color(0, 0, 0, 0);
                foreach (var sdf in layers)
                {
                    float d = sdf(p);
                    float outer = Mathf.Clamp01(0.5f - (d - outline) / pixel); // shape + outline
                    float inner = Mathf.Clamp01(0.5f - d / pixel);             // inside the shape
                    c = Over(c, edge, outer);
                    c = Over(c, fill, inner);
                }
                px[y * Size + x] = c;
            }
            tex.SetPixels32(px);
            tex.Apply(true);
            return tex;
        }

        static Color Over(Color dst, Color src, float a)
        {
            float outA = a + dst.a * (1f - a);
            if (outA <= 0f) return new Color(0, 0, 0, 0);
            var rgb = ((Vector4)src * a + (Vector4)dst * dst.a * (1f - a)) / outA;
            return new Color(rgb.x, rgb.y, rgb.z, outA);
        }

        // Distance helpers

        static float Circle(Vector2 p, Vector2 c, float r) => (p - c).magnitude - r;

        static float Box(Vector2 p, Vector2 c, Vector2 half, float radius = 0f, float angleDeg = 0f)
        {
            p -= c;
            if (angleDeg != 0f)
            {
                float a = -angleDeg * Mathf.Deg2Rad, cs = Mathf.Cos(a), sn = Mathf.Sin(a);
                p = new Vector2(p.x * cs - p.y * sn, p.x * sn + p.y * cs);
            }
            var q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - half + Vector2.one * radius;
            return Vector2.Max(q, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
        }

        static float Segment(Vector2 p, Vector2 a, Vector2 b, float r)
        {
            Vector2 pa = p - a, ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            return (pa - ba * h).magnitude - r;
        }

        static float Union(params float[] d)
        {
            float m = d[0];
            for (int i = 1; i < d.Length; i++) m = Mathf.Min(m, d[i]);
            return m;
        }

        static float Cut(float d, float hole) => Mathf.Max(d, -hole);

        static float Polygon(Vector2 p, Vector2[] v)
        {
            float d = Vector2.Dot(p - v[0], p - v[0]);
            float s = 1f;
            for (int i = 0, j = v.Length - 1; i < v.Length; j = i, i++)
            {
                Vector2 e = v[j] - v[i], w = p - v[i];
                Vector2 b = w - e * Mathf.Clamp01(Vector2.Dot(w, e) / Vector2.Dot(e, e));
                d = Mathf.Min(d, Vector2.Dot(b, b));
                bool c1 = p.y >= v[i].y, c2 = p.y < v[j].y, c3 = e.x * w.y > e.y * w.x;
                if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) s = -s;
            }
            return s * Mathf.Sqrt(d);
        }

        // Icons

        static float BeerMug(Vector2 p)
        {
            float body = Box(p, new Vector2(-0.12f, -0.12f), new Vector2(0.4f, 0.52f), 0.08f);
            float handle = Cut(Box(p, new Vector2(0.36f, -0.08f), new Vector2(0.26f, 0.3f), 0.18f),
                               Box(p, new Vector2(0.36f, -0.08f), new Vector2(0.12f, 0.15f), 0.08f));
            float glass = Union(body, handle);
            // Two vertical grooves on the glass
            return Cut(glass, Union(Box(p, new Vector2(-0.28f, -0.16f), new Vector2(0.035f, 0.3f), 0.03f), Box(p, new Vector2(0.04f, -0.16f), new Vector2(0.035f, 0.3f), 0.03f)));
        }

        // Foam shaped like a brain, sitting on the mug
        static float BrainFoam(Vector2 p)
        {
            var c = new Vector2(-0.12f, 0.5f);
            float brain = Union(
                Circle(p, c + new Vector2(-0.3f, -0.02f), 0.22f),
                Circle(p, c + new Vector2(-0.12f, 0.12f), 0.22f),
                Circle(p, c + new Vector2(0.12f, 0.12f), 0.22f),
                Circle(p, c + new Vector2(0.3f, -0.02f), 0.22f),
                Box(p, c + new Vector2(0f, -0.1f), new Vector2(0.44f, 0.12f), 0.1f));
            float folds = Union(
                Segment(p, c + new Vector2(0f, 0.3f), c + new Vector2(0f, -0.18f), 0.025f),
                Segment(p, c + new Vector2(-0.34f, 0.08f), c + new Vector2(-0.18f, -0.02f), 0.022f),
                Segment(p, c + new Vector2(-0.2f, 0.24f), c + new Vector2(-0.12f, 0.08f), 0.022f),
                Segment(p, c + new Vector2(0.34f, 0.08f), c + new Vector2(0.18f, -0.02f), 0.022f),
                Segment(p, c + new Vector2(0.2f, 0.24f), c + new Vector2(0.12f, 0.08f), 0.022f));
            return Cut(brain, folds);
        }

        // Face with eyes and brows; the hand covers the mouth
        static float Face(Vector2 p)
        {
            float head = Circle(p, new Vector2(0f, 0.08f), 0.74f);
            float eyes = Union(Circle(p, new Vector2(-0.27f, 0.26f), 0.09f), Circle(p, new Vector2(0.27f, 0.26f), 0.09f));
            float brows = Union(
                Segment(p, new Vector2(-0.42f, 0.46f), new Vector2(-0.14f, 0.5f), 0.035f),
                Segment(p, new Vector2(0.14f, 0.5f), new Vector2(0.42f, 0.46f), 0.035f));
            return Cut(head, Union(eyes, brows));
        }

        static float Hand(Vector2 p)
        {
            var o = new Vector2(0.02f, -0.36f);
            float palm = Box(p, o, new Vector2(0.3f, 0.2f), 0.14f, -8f);
            float fingers = Union(
                Segment(p, o + new Vector2(-0.22f, 0.1f), o + new Vector2(-0.26f, 0.38f), 0.075f),
                Segment(p, o + new Vector2(-0.07f, 0.12f), o + new Vector2(-0.08f, 0.46f), 0.075f),
                Segment(p, o + new Vector2(0.08f, 0.12f), o + new Vector2(0.1f, 0.44f), 0.075f),
                Segment(p, o + new Vector2(0.22f, 0.08f), o + new Vector2(0.27f, 0.34f), 0.07f),
                Segment(p, o + new Vector2(0.28f, -0.06f), o + new Vector2(0.46f, 0.08f), 0.07f));
            float hand = Union(palm, fingers);
            // Thin gaps between fingers so they read as separate
            float gaps = Union(
                Segment(p, o + new Vector2(-0.145f, 0.16f), o + new Vector2(-0.17f, 0.5f), 0.012f),
                Segment(p, o + new Vector2(0.005f, 0.16f), o + new Vector2(0.01f, 0.5f), 0.012f),
                Segment(p, o + new Vector2(0.15f, 0.14f), o + new Vector2(0.185f, 0.45f), 0.012f));
            return Cut(hand, gaps);
        }

        static float QuestionMark(Vector2 p)
        {
            var c = new Vector2(0f, 0.36f);
            float ring = Mathf.Abs(Circle(p, c, 0.36f)) - 0.13f;
            // Open the ring on the lower left so it reads as a hook
            var q = p - c;
            if (q.y < 0f && q.x < 0.05f) ring = Mathf.Max(ring, -q.y);
            float stem = Segment(p, new Vector2(0.12f, 0.05f), new Vector2(0f, -0.3f), 0.13f);
            float dot = Circle(p, new Vector2(0f, -0.7f), 0.16f);
            return Union(ring, stem, dot);
        }

        static float Mime(Vector2 p)
        {
            return Union(
                Circle(p, new Vector2(0f, 0.55f), 0.2f),
                Segment(p, new Vector2(0f, 0.3f), new Vector2(0f, -0.25f), 0.11f),
                Segment(p, new Vector2(0f, 0.18f), new Vector2(-0.42f, 0.52f), 0.08f),
                Segment(p, new Vector2(0f, 0.18f), new Vector2(0.45f, 0.38f), 0.08f),
                Segment(p, new Vector2(0.45f, 0.38f), new Vector2(0.55f, 0.72f), 0.08f),
                Segment(p, new Vector2(0f, -0.25f), new Vector2(-0.32f, -0.8f), 0.09f),
                Segment(p, new Vector2(0f, -0.25f), new Vector2(0.34f, -0.78f), 0.09f));
        }

        static float NoEntry(Vector2 p)
        {
            float ring = Mathf.Abs(Circle(p, Vector2.zero, 0.66f)) - 0.13f;
            float slash = Segment(p, new Vector2(-0.46f, 0.46f), new Vector2(0.46f, -0.46f), 0.12f);
            return Union(ring, slash);
        }

        static Vector2[] starPoints;

        static float Star(Vector2 p)
        {
            if (starPoints == null)
            {
                starPoints = new Vector2[10];
                for (int i = 0; i < 10; i++)
                {
                    float a = Mathf.PI / 2f + i * Mathf.PI / 5f;
                    float r = i % 2 == 0 ? 0.88f : 0.38f;
                    starPoints[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r + new Vector2(0f, -0.06f);
                }
            }
            return Polygon(p, starPoints);
        }

        static float Notes(Vector2 p)
        {
            return Union(
                Box(p, new Vector2(-0.42f, -0.5f), new Vector2(0.22f, 0.15f), 0.15f, 20f),
                Box(p, new Vector2(0.38f, -0.36f), new Vector2(0.22f, 0.15f), 0.15f, 20f),
                Segment(p, new Vector2(-0.25f, -0.45f), new Vector2(-0.25f, 0.5f), 0.065f),
                Segment(p, new Vector2(0.55f, -0.31f), new Vector2(0.55f, 0.64f), 0.065f),
                Box(p, new Vector2(0.15f, 0.6f), new Vector2(0.42f, 0.1f), 0.03f, 10f));
        }

        static float Calendar(Vector2 p)
        {
            float page = Box(p, new Vector2(0f, -0.08f), new Vector2(0.68f, 0.64f), 0.1f);
            float holes = Box(p, new Vector2(0f, 0.24f), new Vector2(0.56f, 0.04f));
            for (int y = 0; y < 2; y++)
            for (int x = -1; x <= 1; x++)
                holes = Mathf.Min(holes, Box(p, new Vector2(x * 0.38f, -0.06f - y * 0.34f), new Vector2(0.1f, 0.1f), 0.02f));
            float rings = Union(Segment(p, new Vector2(-0.34f, 0.5f), new Vector2(-0.34f, 0.74f), 0.08f), Segment(p, new Vector2(0.34f, 0.5f), new Vector2(0.34f, 0.74f), 0.08f));
            return Union(Cut(page, holes), rings);
        }

        static float Clapper(Vector2 p)
        {
            float board = Box(p, new Vector2(0f, -0.22f), new Vector2(0.7f, 0.45f), 0.06f);
            float top = Box(p, new Vector2(-0.02f, 0.45f), new Vector2(0.72f, 0.13f), 0.04f, 12f);
            float stripes = Union(
                Box(p, new Vector2(-0.42f, 0.38f), new Vector2(0.06f, 0.16f), 0f, -20f),
                Box(p, new Vector2(-0.08f, 0.45f), new Vector2(0.06f, 0.16f), 0f, -20f),
                Box(p, new Vector2(0.26f, 0.52f), new Vector2(0.06f, 0.16f), 0f, -20f));
            float hinge = Circle(p, new Vector2(-0.66f, 0.25f), 0.1f);
            float lines = Union(Box(p, new Vector2(0f, -0.1f), new Vector2(0.5f, 0.035f)), Box(p, new Vector2(0f, -0.34f), new Vector2(0.5f, 0.035f)));
            return Union(Cut(board, lines), Cut(top, stripes), hinge);
        }
    }
}
