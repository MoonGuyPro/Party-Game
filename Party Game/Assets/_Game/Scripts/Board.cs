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
        /// <summary>Goes up every time the board is rebuilt.</summary>
        public int Version { get; private set; }
        /// <summary>Text painted on the ground by each shop (set before Build).</summary>
        public string ShopSign { get; set; } = "Sklep";

        static readonly Color Gold = new(1f, 0.78f, 0.2f);

        readonly List<Transform> tileObjects = new();
        readonly List<Vector3> baseScales = new();
        readonly List<Renderer> icons = new(); // per tile, null when it has none
        readonly HashSet<int> highlighted = new();
        readonly List<Vector3> casinoSpots = new(); // also shops: kept free of trees
        readonly Dictionary<int, Transform> shopkeepers = new();

        public void Build(BoardData data)
        {
            Data = data;
            Version++;
            foreach (Transform child in transform) Destroy(child.gameObject);
            tileObjects.Clear();
            baseScales.Clear();
            icons.Clear();
            casinoSpots.Clear();
            shopkeepers.Clear();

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
                icons.Add(BuildIcon(tile, p, d, IconId(cat, t.type)));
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
            foreach (var t in data.tiles)
                if (t.shop) BuildShop(casinoRoot, t);

            b.Expand(new Vector3(6f, 0f, 6f));
            Bounds = b;
            BuildGround(b);
        }

        Vector3 TilePos(TileDef t) => transform.position + new Vector3(t.x * Data.tileSpacing, 0f, t.z * Data.tileSpacing);

        static string IconId(CategoryDef cat, string type) => cat?.Kind == TileKind.Mystery ? TileIcons.QuestionMarkId : type;

        /// <summary>
        /// Chooses the "?" tiles again; the others get their own category back. "?" are: all tiles up to distance
        /// from the crown, then random ones until there are total of them. The gap tiles right behind the crown's
        /// ones are never "?". crown -1 = no crown on the board.
        /// </summary>
        public void UpdateMystery(int crown, int distance, int gap, int total, int maxSteps)
        {
            string mystery = Data.categories.Find(c => c.Kind == TileKind.Mystery)?.id;
            if (mystery == null) return;
            var chosen = new HashSet<int>();
            var dist = crown >= 0 && distance > 0 ? Data.Distances(crown) : null;

            var others = new List<int>();
            foreach (var t in Data.tiles)
            {
                if (Data.GetCategory(t.OwnType)?.Kind == TileKind.Start) continue;
                if (dist != null && dist[t.id] <= distance) chosen.Add(t.id);
                else if (dist == null || dist[t.id] > distance + gap) others.Add(t.id);
            }
            for (int i = others.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (others[i], others[j]) = (others[j], others[i]);
            }
            // Not next to each other, and not both ways from a fork, as long as there is room
            var rivals = new Dictionary<int, List<int>>();
            foreach (var pair in Data.ChoicePairs(maxSteps))
            {
                if (pair.Value < 0.5f) continue;
                foreach (var (a, b) in new[] { (pair.Key.a, pair.Key.b), (pair.Key.b, pair.Key.a) })
                {
                    if (!rivals.TryGetValue(a, out var list)) rivals[a] = list = new List<int>();
                    list.Add(b);
                }
            }
            foreach (bool spread in new[] { true, false })
                foreach (int id in others)
                {
                    if (chosen.Count >= total) break;
                    if (spread && System.Linq.Enumerable.Any(Data.Neighbours(id), chosen.Contains)) continue;
                    if (spread && rivals.TryGetValue(id, out var same) && same.Exists(chosen.Contains)) continue;
                    chosen.Add(id);
                }

            foreach (var t in Data.tiles)
            {
                string own = t.OwnType;
                bool hidden = chosen.Contains(t.id);
                string type = hidden ? mystery : own;
                t.baseType = hidden ? own : null;
                if (type == t.type) continue;
                t.type = type;
                if (t.id >= tileObjects.Count) continue;
                var cat = Data.GetCategory(type);
                tileObjects[t.id].GetComponent<Renderer>().sharedMaterial = Mats.Lit(cat?.UnityColor ?? Color.magenta, 0.35f);
                var tex = TileIcons.Get(IconId(cat, type));
                if (icons[t.id] != null && tex != null) icons[t.id].sharedMaterial = Mats.Decal(tex);
            }
            Version++; // phones load the map again
        }

        Renderer BuildIcon(Transform tile, Vector3 p, float d, string categoryId)
        {
            var tex = TileIcons.Get(categoryId);
            if (tex == null) return null;
            var icon = Mats.Prim(PrimitiveType.Quad, tile.parent, p + Vector3.up * (tileHeight * 0.5f + 0.015f),
                Vector3.one * d * 0.68f, Mats.Decal(tex), "Icon");
            icon.rotation = Quaternion.Euler(90f, 0f, 0f);
            var r = icon.GetComponent<Renderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return r;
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

        static readonly Color ShopBlue = new(0.18f, 0.45f, 0.75f);

        void BuildShop(Transform parent, TileDef t)
        {
            Vector3 p = TilePos(t);
            Vector3 dir = (TilePos(Data.tiles[t.next[0]]) - p).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, dir);
            float off = Data.tileSpacing * 0.95f;
            if (DistanceToPath(p - side * off) > DistanceToPath(p + side * off)) side = -side;
            Vector3 c = p + side * off;
            casinoSpots.Add(c);

            Mats.Prim(PrimitiveType.Cylinder, parent, p + Vector3.down * 0.05f, new Vector3(tileDiameter * 1.3f, 0.1f, tileDiameter * 1.3f), Mats.Emissive(ShopBlue, 1.2f), $"ShopRing_{t.id:000}");

            // Kiosk
            var root = new GameObject($"Shop_{t.id:000}").transform;
            root.SetParent(parent, false);
            root.position = c;
            root.rotation = Quaternion.LookRotation(-side);
            var wall = Mats.Lit(new Color(0.92f, 0.9f, 0.84f), 0.2f);
            var blue = Mats.Lit(ShopBlue, 0.3f);
            Mats.Prim(PrimitiveType.Cube, root, new Vector3(0f, 0.45f, 0f), new Vector3(1.3f, 0.9f, 1.0f), wall, "Kiosk");
            Mats.Prim(PrimitiveType.Cube, root, new Vector3(0f, 0.95f, 0f), new Vector3(1.4f, 0.1f, 1.1f), blue, "Roof");
            Mats.Prim(PrimitiveType.Cube, root, new Vector3(0f, 0.55f, 0.51f), new Vector3(0.9f, 0.4f, 0.03f), Mats.Lit(new Color(0.55f, 0.8f, 0.95f), 0.9f), "Window");
            for (int i = 0; i < 5; i++)
            {
                var stripe = i % 2 == 0 ? Mats.Lit(new Color(0.85f, 0.15f, 0.15f)) : Mats.Lit(Color.white);
                var a = Mats.Prim(PrimitiveType.Cube, root, new Vector3(-0.56f + i * 0.28f, 0.86f, 0.68f), new Vector3(0.28f, 0.04f, 0.4f), stripe, "Awning");
                a.localRotation = Quaternion.Euler(-20f, 0f, 0f);
            }
            Mats.Prim(PrimitiveType.Cube, root, new Vector3(0f, 0.18f, 0.62f), new Vector3(1.0f, 0.36f, 0.22f), Mats.Lit(new Color(0.45f, 0.3f, 0.18f)), "Counter");

            // Shopkeeper stands on the tile's edge, towards the kiosk
            var man = new GameObject($"Shopkeeper_{t.id:000}").transform;
            man.SetParent(parent, false);
            man.position = p + side * (tileDiameter * 0.36f) + Vector3.up * (tileHeight * 0.5f);
            man.rotation = Quaternion.Euler(0f, 180f, 0f); // faces the camera
            var trousers = Mats.Lit(new Color(0.2f, 0.22f, 0.28f));
            var shirt = Mats.Lit(new Color(0.85f, 0.55f, 0.2f));
            var apron = Mats.Lit(new Color(0.15f, 0.5f, 0.3f));
            var skin = Mats.Lit(new Color(0.95f, 0.75f, 0.6f));
            var hair = Mats.Lit(new Color(0.35f, 0.22f, 0.12f));
            for (int i = -1; i <= 1; i += 2)
                Mats.Prim(PrimitiveType.Cylinder, man, new Vector3(0.07f * i, 0.16f, 0f), new Vector3(0.09f, 0.16f, 0.09f), trousers, "Leg");
            Mats.Prim(PrimitiveType.Capsule, man, new Vector3(0f, 0.48f, 0f), new Vector3(0.3f, 0.22f, 0.24f), shirt, "Body");
            Mats.Prim(PrimitiveType.Cube, man, new Vector3(0f, 0.42f, -0.115f), new Vector3(0.22f, 0.3f, 0.02f), apron, "Apron");
            for (int i = -1; i <= 1; i += 2)
                Mats.Prim(PrimitiveType.Capsule, man, new Vector3(0.18f * i, 0.5f, 0f), new Vector3(0.08f, 0.14f, 0.08f), shirt, "Arm");
            Mats.Prim(PrimitiveType.Sphere, man, new Vector3(0f, 0.8f, 0f), Vector3.one * 0.22f, skin, "Head");
            Mats.Prim(PrimitiveType.Cube, man, new Vector3(0f, 0.765f, -0.1f), new Vector3(0.12f, 0.025f, 0.03f), hair, "Mustache");
            Mats.Prim(PrimitiveType.Cylinder, man, new Vector3(0f, 0.9f, 0f), new Vector3(0.24f, 0.03f, 0.24f), Mats.Lit(new Color(0.25f, 0.25f, 0.3f)), "Cap");
            Mats.Prim(PrimitiveType.Cube, man, new Vector3(0f, 0.9f, -0.13f), new Vector3(0.16f, 0.02f, 0.1f), Mats.Lit(new Color(0.25f, 0.25f, 0.3f)), "Visor");
            shopkeepers[t.id] = man;

            // Sign below the kiosk on screen, or above it when the tile is below
            Vector3 signDir = side.z > 0.5f ? side : Vector3.back;
            string sign = ShopSign.ToUpper();
            int space = sign.IndexOf(' ');
            if (sign.Length > 10 && space > 0) sign = sign.Substring(0, space) + "\n" + sign.Substring(space + 1);
            var label = MakeText(parent, sign, c + signDir * 1.15f + Vector3.down * 0.17f, Quaternion.Euler(90f, 0f, 0f), 0.034f, new Color(0.6f, 0.85f, 1f));
            label.name = "ShopLabel";
        }

        /// <summary>Point above the shopkeeper's head (for the speech bubble).</summary>
        public Vector3? GetShopkeeperHead(int tileId) =>
            shopkeepers.TryGetValue(tileId, out var man) && man != null ? man.position + Vector3.up * 1.1f : null;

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
