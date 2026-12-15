using System.Collections.Generic;
using UnityEngine;

namespace PartyGame
{
    public class Board : MonoBehaviour
    {
        [SerializeField] float tileDiameter = 1.55f;
        [SerializeField] float tileHeight = 0.3f;
        [SerializeField] int decorationSeed = 5;

        public BoardData Data { get; private set; }
        public int TileCount => Data.tiles.Count;
        public Bounds Bounds { get; private set; }

        static readonly Color Gold = new(1f, 0.78f, 0.2f);

        readonly List<Transform> tileObjects = new();
        readonly List<Vector3> baseScales = new();
        readonly HashSet<int> highlighted = new();
        readonly List<Vector3> casinoSpots = new();

        public void Build(BoardData data)
        {
            Data = data;
            foreach (Transform child in transform) Destroy(child.gameObject);
            tileObjects.Clear();
            baseScales.Clear();
            casinoSpots.Clear();

            var tilesRoot = new GameObject("Tiles").transform;
            tilesRoot.SetParent(transform, false);
            var pathRoot = new GameObject("Paths").transform;
            pathRoot.SetParent(transform, false);

            // Tiles
            var b = new Bounds(TilePos(data.tiles[0]), Vector3.zero);
            foreach (var t in data.tiles)
            {
                var cat = data.GetCategory(t.type);
                var kind = cat?.Kind ?? TileKind.Category;
                float d = kind == TileKind.Start ? tileDiameter * 1.25f : tileDiameter;
                Vector3 p = TilePos(t);
                b.Encapsulate(p);

                var tile = Mats.Prim(PrimitiveType.Cylinder, tilesRoot, p, new Vector3(d, tileHeight * 0.5f, d),
                    Mats.Lit(cat?.UnityColor ?? Color.magenta, 0.35f), $"Tile_{t.id:000}_{t.type}");
                tileObjects.Add(tile);
                baseScales.Add(tile.localScale);

                Mats.Prim(PrimitiveType.Cylinder, tile.parent, p + Vector3.down * 0.12f,
                    new Vector3(d * 1.1f, tileHeight * 0.5f, d * 1.1f), Mats.Lit(new Color(0.18f, 0.16f, 0.14f)), $"Base_{t.id:000}");

                if (t.crownSpot) BuildCrownPedestal(tilesRoot, p, d, t.id);
                if (kind == TileKind.Mystery) BuildQuestionMark(tile, p, d);
            }

            // Path links
            var plank = Mats.Lit(new Color(0.78f, 0.66f, 0.48f), 0.1f);
            foreach (var t in data.tiles)
                foreach (int n in t.next)
                {
                    Vector3 a = TilePos(t), c = TilePos(data.tiles[n]);
                    Vector3 mid = (a + c) * 0.5f + Vector3.down * 0.08f;
                    var link = Mats.Prim(PrimitiveType.Cube, pathRoot, mid, new Vector3(0.35f, 0.08f, Vector3.Distance(a, c)), plank, "Link");
                    link.rotation = Quaternion.LookRotation(c - a);
                }

            // Casinos beside their tiles
            var casinoRoot = new GameObject("Casinos").transform;
            casinoRoot.SetParent(transform, false);
            foreach (var t in data.tiles)
                if (t.casino) BuildCasino(casinoRoot, t);

            b.Expand(new Vector3(6f, 0f, 6f));
            Bounds = b;
            BuildGround(b);
        }

        Vector3 TilePos(TileDef t) => transform.position + new Vector3(t.x * Data.tileSpacing, 0f, t.z * Data.tileSpacing);

        void BuildQuestionMark(Transform tile, Vector3 p, float d)
        {
            var go = new GameObject("QuestionMark");
            go.transform.SetParent(tile.parent, false);
            go.transform.position = p + Vector3.up * (tileHeight * 0.5f + 0.02f);
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var text = go.AddComponent<TextMesh>();
            text.text = "?";
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.GetComponent<MeshRenderer>().sharedMaterial = text.font.material;
            text.fontSize = 96;
            text.characterSize = d * 0.09f;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.fontStyle = FontStyle.Bold;
            text.color = Color.white;
        }

        void BuildCrownPedestal(Transform parent, Vector3 p, float d, int id)
        {
            var root = new GameObject($"CrownPedestal_{id:000}").transform;
            root.SetParent(parent, false);
            root.position = p;
            Mats.Prim(PrimitiveType.Cylinder, root, Vector3.down * 0.06f, new Vector3(d * 1.45f, 0.12f, d * 1.45f), Mats.Emissive(Gold, 0.6f), "GoldRing");
            for (int i = 0; i < 4; i++)
            {
                Vector3 off = Quaternion.Euler(0, 45 + 90 * i, 0) * Vector3.forward * (d * 0.78f);
                Mats.Prim(PrimitiveType.Cylinder, root, off + Vector3.up * 0.25f, new Vector3(0.14f, 0.35f, 0.14f), Mats.Emissive(Gold, 0.4f), "Post");
                Mats.Prim(PrimitiveType.Sphere, root, off + Vector3.up * 0.65f, Vector3.one * 0.2f, Mats.Emissive(Gold, 0.8f), "PostTop");
            }
        }

        static readonly Color CasinoRed = new(0.5f, 0.06f, 0.1f);
        static readonly Color CasinoGold = new(0.83f, 0.63f, 0.09f);

        void BuildCasino(Transform parent, TileDef t)
        {
            Vector3 p = TilePos(t);
            Vector3 dir = (TilePos(Data.tiles[t.next[0]]) - p).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, dir);
            float off = Data.tileSpacing * 0.95f;
            // Pick the side with more free space
            if (DistanceToPath(p - side * off) > DistanceToPath(p + side * off)) side = -side;
            Vector3 c = p + side * off;
            casinoSpots.Add(c);

            // Marker ring on the tile itself
            Mats.Prim(PrimitiveType.Cylinder, parent, p + Vector3.down * 0.05f, new Vector3(tileDiameter * 1.3f, 0.1f, tileDiameter * 1.3f), Mats.Emissive(CasinoRed, 1.2f), $"CasinoRing_{t.id:000}");

            var root = new GameObject($"Casino_{t.id:000}").transform;
            root.SetParent(parent, false);
            root.position = c;
            root.rotation = Quaternion.LookRotation(-side); // front faces the tile

            var red = Mats.Lit(CasinoRed, 0.4f);
            var gold = Mats.Emissive(CasinoGold, 0.9f);
            Mats.Prim(PrimitiveType.Cube, root, new Vector3(0f, 0.5f, 0f), new Vector3(1.5f, 1.0f, 1.1f), red, "Hall");
            Mats.Prim(PrimitiveType.Cube, root, new Vector3(0f, 1.06f, 0f), new Vector3(1.7f, 0.12f, 1.3f), gold, "Roof");
            Mats.Prim(PrimitiveType.Cube, root, new Vector3(0f, 1.3f, 0.1f), new Vector3(0.9f, 0.36f, 0.6f), red, "Tower");
            Mats.Prim(PrimitiveType.Cube, root, new Vector3(0f, 0.32f, 0.56f), new Vector3(0.42f, 0.62f, 0.04f), Mats.Lit(new Color(0.1f, 0.05f, 0.03f)), "Door");
            for (int i = -1; i <= 1; i += 2)
            {
                Mats.Prim(PrimitiveType.Cylinder, root, new Vector3(0.48f * i, 0.5f, 0.62f), new Vector3(0.12f, 0.5f, 0.12f), gold, "Column");
                Mats.Prim(PrimitiveType.Sphere, root, new Vector3(0.48f * i, 1.55f, 0.1f), Vector3.one * 0.18f, Mats.Emissive(new Color(1f, 0.2f, 0.25f), 2f), "Bulb");
            }
            // Walkway to the tile
            Vector3 walkMid = (p + c) * 0.5f + Vector3.down * 0.08f;
            var walk = Mats.Prim(PrimitiveType.Cube, parent, walkMid, new Vector3(0.45f, 0.08f, Vector3.Distance(p, c)), gold, "Walkway");
            walk.rotation = Quaternion.LookRotation(c - p);

            // Dollar sign above, facing the camera
            var dollar = MakeText(parent, "$", c + Vector3.up * 1.95f, Quaternion.Euler(50f, 0f, 0f), 0.11f, new Color(1f, 0.85f, 0.3f));
            dollar.name = "Dollar";
            // Name painted on the ground below the building (towards the bottom of the screen)
            var label = MakeText(parent, "KASYNO", c + new Vector3(0f, -0.17f, -1.05f), Quaternion.Euler(90f, 0f, 0f), 0.045f, new Color(1f, 0.85f, 0.3f));
            label.name = "CasinoLabel";
        }

        static GameObject MakeText(Transform parent, string value, Vector3 pos, Quaternion rot, float size, Color color)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = rot;
            var text = go.AddComponent<TextMesh>();
            text.text = value;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.GetComponent<MeshRenderer>().sharedMaterial = text.font.material;
            text.fontSize = 64;
            text.characterSize = size;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.fontStyle = FontStyle.Bold;
            text.color = color;
            return go;
        }

        void BuildGround(Bounds b)
        {
            var root = new GameObject("Environment").transform;
            root.SetParent(transform, false);
            // Island and water
            Mats.Prim(PrimitiveType.Cube, root, new Vector3(b.center.x, -0.6f, b.center.z),
                new Vector3(b.size.x, 0.8f, b.size.z), Mats.Lit(new Color(0.33f, 0.55f, 0.27f), 0.05f), "Island");
            Mats.Prim(PrimitiveType.Cube, root, new Vector3(b.center.x, -1.2f, b.center.z),
                new Vector3(b.size.x + 0.6f, 0.8f, b.size.z + 0.6f), Mats.Lit(new Color(0.45f, 0.36f, 0.25f)), "Cliff");
            Mats.Prim(PrimitiveType.Plane, root, new Vector3(b.center.x, -1.3f, b.center.z),
                new Vector3(b.size.x, 1f, b.size.z) * 0.6f, Mats.Lit(new Color(0.16f, 0.42f, 0.62f), 0.85f), "Water");

            // Decorations
            var rng = new System.Random(decorationSeed);
            var trunk = Mats.Lit(new Color(0.42f, 0.28f, 0.16f));
            var leaves = new[] { Mats.Lit(new Color(0.16f, 0.45f, 0.2f)), Mats.Lit(new Color(0.22f, 0.55f, 0.24f)), Mats.Lit(new Color(0.12f, 0.38f, 0.22f)) };
            var rock = Mats.Lit(new Color(0.55f, 0.55f, 0.58f), 0.3f);
            int placed = 0;
            for (int attempt = 0; attempt < 1500 && placed < 140; attempt++)
            {
                var p = new Vector3(
                    Mathf.Lerp(b.min.x + 0.8f, b.max.x - 0.8f, (float)rng.NextDouble()), -0.2f,
                    Mathf.Lerp(b.min.z + 0.8f, b.max.z - 0.8f, (float)rng.NextDouble()));
                if (DistanceToPath(p) < 1.6f) continue;
                bool nearCasino = false;
                foreach (var cs in casinoSpots) if (Vector3.Distance(new Vector3(p.x, 0f, p.z), new Vector3(cs.x, 0f, cs.z)) < 1.8f) nearCasino = true;
                if (nearCasino) continue;
                placed++;
                float s = 0.7f + (float)rng.NextDouble() * 0.7f;
                if (rng.NextDouble() < 0.78)
                {
                    var tree = new GameObject("Tree").transform;
                    tree.SetParent(root, false);
                    tree.position = p;
                    Mats.Prim(PrimitiveType.Cylinder, tree, Vector3.up * 0.4f * s, new Vector3(0.22f, 0.4f, 0.22f) * s, trunk);
                    var mat = leaves[rng.Next(leaves.Length)];
                    Mats.Prim(PrimitiveType.Sphere, tree, Vector3.up * 1.15f * s, new Vector3(1.1f, 1.0f, 1.1f) * s, mat);
                    Mats.Prim(PrimitiveType.Sphere, tree, Vector3.up * 1.65f * s, new Vector3(0.75f, 0.7f, 0.75f) * s, mat);
                }
                else
                {
                    var r = Mats.Prim(PrimitiveType.Sphere, root, p + Vector3.up * 0.1f, new Vector3(0.7f, 0.45f, 0.6f) * s, rock, "Rock");
                    r.rotation = Quaternion.Euler(0, rng.Next(360), 0);
                }
            }
        }

        float DistanceToPath(Vector3 p)
        {
            float best = float.MaxValue;
            p.y = 0;
            foreach (var t in Data.tiles)
            {
                Vector3 a = TilePos(t); a.y = 0;
                foreach (int n in t.next)
                {
                    Vector3 c = TilePos(Data.tiles[n]); c.y = 0;
                    Vector3 ab = c - a;
                    float k = Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude);
                    best = Mathf.Min(best, Vector3.Distance(p, a + ab * k));
                }
            }
            return best;
        }

        public TileDef GetTile(int id) => Data.tiles[id];
        public CategoryDef GetCategoryOf(int tileId) => Data.GetCategory(Data.tiles[tileId].type);

        public Vector3 GetTileTop(int id) => tileObjects[id].position + Vector3.up * (tileHeight * 0.5f);

        public Vector3 Center => Bounds.center;

        public void SetHighlighted(IEnumerable<int> ids)
        {
            highlighted.Clear();
            if (ids != null) foreach (var id in ids) highlighted.Add(id);
        }

        void Update()
        {
            // Pulse fork options
            float pulse = 1f + 0.15f * (0.5f + 0.5f * Mathf.Sin(Time.time * 8f));
            for (int i = 0; i < tileObjects.Count; i++)
            {
                var s = baseScales[i];
                tileObjects[i].localScale = highlighted.Contains(i)
                    ? new Vector3(s.x * pulse, s.y * 2f, s.z * pulse)
                    : s;
            }
        }
    }
}
