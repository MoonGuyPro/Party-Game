"""Generates Party Game/Assets/StreamingAssets/Content/board.json. Run: python tools/generate_board.py"""
import json, random, os
from collections import Counter

CATEGORIES = [
    # id, display name, color, kind
    ("start",      "Start",        "#F5F5F5", "start"),
    ("ktoWiecej",  "Kto więcej",   "#FF8C1A", "category"),
    ("pubQuiz",    "Pub quiz",     "#2F80ED", "category"),
    ("kalambury",  "Kalambury",    "#27AE60", "category"),
    ("tabu",       "Tabu",         "#EB5757", "category"),
    ("znaneOsoby", "Znane osoby",  "#9B51E0", "category"),
    ("piosenki",   "Piosenki",     "#FF5FA2", "category"),
    ("hitster",    "Hitster",      "#17C3B2", "category"),
    ("film",       "Film",         "#8B5A2B", "category"),
    ("kielon",     "Kielon",       "#B6E33A", "category"),
    ("wyzwanie",   "Wyzwanie",     "#8E1B3A", "category"),
    ("gambling",   "Gambling",     "#1F1F1F", "gambling"),
]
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

# Gambling tiles
gambling = set()
for k in range(5):
    i = round((k + 0.5) * n_loop / 5) + 2
    while i in special_block or i in crown_spots: i += 1
    gambling.add(i)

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

rng = random.Random(11)
pool = [i for i in range(len(pos)) if i != 0 and i not in gambling]
for _ in range(10000):
    types = {0: "start", **{i: "gambling" for i in gambling}}
    bag = (CAT_IDS * 20)[:len(pool)]
    rng.shuffle(bag)
    types.update(zip(pool, bag))
    if all(types[a] != types[b] for a, b in edges):
        break
else:
    raise SystemExit("nie udalo sie rozlozyc kategorii")

data = {
    "tileSpacing": 2.0,
    "categories": [{"id": c[0], "name": c[1], "color": c[2], "kind": c[3]} for c in CATEGORIES],
    "tiles": [{"id": i, "type": types[i], "x": p[0], "z": p[1], "next": nxt[i],
               "crownSpot": i in crown_spots} for i, p in enumerate(pos)],
}
out = os.path.join(os.path.dirname(__file__), "..", "Party Game", "Assets", "StreamingAssets", "Content", "board.json")
with open(out, "w", encoding="utf-8") as f:
    json.dump(data, f, ensure_ascii=False, indent=1)
print(len(pos), "pol | rozwidlenia:", sorted(forks), "| cokoly korony:", sorted(crown_spots))
print(Counter(types.values()))
