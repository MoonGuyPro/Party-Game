"""Generates Party Game/Assets/StreamingAssets/Content/board.json. Run: python tools/generate_board.py"""
import json, random, os
from collections import Counter

CATEGORIES = [
    # id, display name, color, kind
    ("start",      "Start",        "#F5F5F5", "start"),
    ("ktoWiecej",  "Kto więcej",   "#FF8C1A", "common"),
    ("pubQuiz",    "Pub quiz",     "#2F80ED", "off"),  # not on the board for now; "category" brings it back
    ("kalambury",  "Kalambury",    "#27AE60", "category"),
    ("tabu",       "Tabu",         "#EB5757", "category"),
    ("znaneOsoby", "Znane osoby",  "#9B51E0", "category"),
    ("piosenki",   "Piosenki",     "#FF5FA2", "common"),
    ("hitster",    "Hitster",      "#17C3B2", "category"),
    ("film",       "Film",         "#8B5A2B", "category"),
    ("quiz2026",   "Quiz 2026",    "#F2C94C", "category"),
    ("kielon",     "Kielon",       "#B6E33A", "drink"),
    ("wyzwanie",   "Wyzwanie",     "#8E1B3A", "off"),  # not in the game for now
    ("znakZapytania", "?",          "#4B4B5C", "mystery"),
    ("gambling",   "Black Jack",   "#1F1F1F", "common"),
    ("poker",      "Poker",        "#0B6E3A", "common"),
    ("familiada",  "Familiada",    "#5C6BC0", "common"),
    ("theFloor",   "The Floor",    "#E65100", "common"),
    ("ruletka",    "Ruletka",      "#B71C1C", "common"),
]
# Tiles per category (100 without the start); the menu shows them as default percentages.
# The game covers up to 20 of them with "?" (around the crown and at random), so about 80% stay visible
TILE_COUNTS = {"quiz2026": 25, "kalambury": 17, "znaneOsoby": 17, "hitster": 17, "film": 12, "tabu": 12}
CAT_IDS = [c[0] for c in CATEGORIES if c[3] == "category"]


def walk(waypoints):
    out = []
    for (x0, z0), (x1, z1) in zip(waypoints, waypoints[1:]):
        assert x0 == x1 or z0 == z1, "tylko odcinki proste"
        n = abs(x1 - x0) + abs(z1 - z0)
        dx, dz = (x1 > x0) - (x1 < x0), (z1 > z0) - (z1 < z0)
        out += [(x0 + dx * i, z0 + dz * i) for i in range(n)]
    return out


# Main loop (movement direction), start at (0,0)
MAIN = [(0, 0), (8, 0), (8, -3), (14, -3), (14, 2), (18, 2), (18, 10),
        (12, 10), (12, 14), (4, 14), (4, 10), (0, 10), (0, 0)]
# Branches: fork tile, waypoints..., join tile
BRANCHES = [
    ("Skrót przez środek", [(8, 0), (8, 6), (12, 6), (12, 10)]),
    ("Trasa zachodnia",    [(4, 10), (4, 4), (0, 4)]),
    ("Pętla widokowa",     [(18, 6), (21, 6), (21, 10), (18, 10)]),
]

loop = walk(MAIN)
pos = list(loop)
idx = {p: i for i, p in enumerate(pos)}
assert len(idx) == len(pos), "petla przecina sama siebie"
n_loop = len(loop)
nxt = {i: [(i + 1) % n_loop] for i in range(n_loop)}

branch_tiles = []
for name, wps in BRANCHES:
    fork, join = idx[wps[0]], idx[wps[-1]]
    tiles = walk(wps)[1:]
    ids = []
    for p in tiles:
        assert p not in idx, f"odnoga '{name}' nachodzi na pole {p}"
        idx[p] = len(pos); pos.append(p); ids.append(idx[p])
    nxt[fork] = nxt[fork] + [ids[0]]
    for a, b in zip(ids, ids[1:]):
        nxt[a] = [b]
    nxt[ids[-1]] = [join]
    branch_tiles.append(ids)

forks = {i for i, n in nxt.items() if len(n) > 1}
joins = {idx[wps[-1]] for _, wps in BRANCHES}
edges = [(a, b) for a, bs in nxt.items() for b in bs]

# Crown spots
special_block = forks | joins | {0, 1, n_loop - 1}
crown_spots = set()
for k in range(1, 7):
    i = round(k * n_loop / 7)
    while i in special_block: i += 1
    crown_spots.add(i)
for ids in branch_tiles:
    crown_spots.add(ids[len(ids) // 2])

def forward_distances(start):
    dist, queue = {start: 0}, [start]
    for a in queue:
        for b in nxt[a]:
            if b not in dist:
                dist[b] = dist[a] + 1
                queue.append(b)
    return dist

# Drop the two crown spots closest to start
start_dist = forward_distances(0)
for spot in sorted(crown_spots, key=lambda s: start_dist[s])[:2]:
    crown_spots.discard(spot)

# Casinos: one on each side branch, away from its crown spot, so going there is a choice at the fork
casino_spots = set()
for ids in branch_tiles:
    for i in (ids[2], ids[1], ids[3]):
        if i not in crown_spots:
            casino_spots.add(i)
            break
assert len(casino_spots) == 3

# Shops: four spots on the main loop, away from forks, crowns and start
shop_spots = set()
for target in (13, 27, 45, 63):
    i = target
    while i in special_block or i in crown_spots or (i - 1) in crown_spots or (i + 1) in crown_spots:
        i += 1
    shop_spots.add(i)
assert len(shop_spots) == 4

rng = random.Random(11)
pool = [i for i in range(len(pos)) if i != 0]
neighbours = {i: set() for i in range(len(pos))}
for a, b in edges:
    neighbours[a].add(b); neighbours[b].add(a)

def clashes(types, i):
    return sum(types[n] == types[i] for n in neighbours[i])

# Balanced shuffle, then swap tiles until no neighbours share a category
types = {0: "start"}
assert set(TILE_COUNTS) == set(CAT_IDS) and sum(TILE_COUNTS.values()) == len(pool), "TILE_COUNTS nie pasuje do kategorii i liczby pol"
bag = [c for c in CAT_IDS for _ in range(TILE_COUNTS[c])]
rng.shuffle(bag)
types.update(zip(pool, bag))
for _ in range(200000):
    bad = [i for i in pool if clashes(types, i)]
    if not bad:
        break
    a, b = rng.choice(bad), rng.choice(pool)
    before = clashes(types, a) + clashes(types, b)
    types[a], types[b] = types[b], types[a]
    if clashes(types, a) + clashes(types, b) > before:
        types[a], types[b] = types[b], types[a]
else:
    raise SystemExit("nie udalo sie rozlozyc kategorii")

data = {
    "tileSpacing": 2.0,
    "categories": [{"id": c[0], "name": c[1], "color": c[2], "kind": c[3]} for c in CATEGORIES],
    "tiles": [{"id": i, "type": types[i], "x": p[0], "z": p[1], "next": nxt[i],
               "crownSpot": i in crown_spots, "casino": i in casino_spots, "shop": i in shop_spots} for i, p in enumerate(pos)],
}
out = os.path.join(os.path.dirname(__file__), "..", "Party Game", "Assets", "StreamingAssets", "Content", "board.json")
with open(out, "w", encoding="utf-8") as f:
    json.dump(data, f, ensure_ascii=False, indent=1)
print(len(pos), "pol | rozwidlenia:", sorted(forks), "| cokoly korony:", sorted(crown_spots), "| kasyna:", sorted(casino_spots), "| sklepy:", sorted(shop_spots))
print(Counter(types.values()))
