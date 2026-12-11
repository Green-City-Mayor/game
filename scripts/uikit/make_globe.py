# Low-poly globe for the main menu: ocean, raised land, a few snowy mountains, four clouds, a lighthouse and a
# pier. Writes over Assets/_/Art/Models/Globe/World/earth.obj (+ .mtl) and keeps the old material names, which
# DesalinationPlant.prefab refers to.
import numpy as np

DST = "Assets/_/Art/Models/Globe/World/"
rng = np.random.default_rng(7)
MATS = {
    "Blue": (0.078, 0.303, 0.374), "Brown": (0.067, 0.028, 0.013), "DarkGreen": (0.016, 0.130, 0.010),
    "Green": (0.023, 0.225, 0.013), "LightBrown": (0.197, 0.083, 0.048), "Red": (0.640, 0.007, 0.0),
    "Snow": (0.511, 0.511, 0.511), "White": (0.640, 0.640, 0.640),
}
tris = {m: [] for m in MATS}


def icosphere(n):
    t = (1 + 5 ** 0.5) / 2
    v = [(-1, t, 0), (1, t, 0), (-1, -t, 0), (1, -t, 0), (0, -1, t), (0, 1, t), (0, -1, -t), (0, 1, -t),
         (t, 0, -1), (t, 0, 1), (-t, 0, -1), (-t, 0, 1)]
    f = [(0, 11, 5), (0, 5, 1), (0, 1, 7), (0, 7, 10), (0, 10, 11), (1, 5, 9), (5, 11, 4), (11, 10, 2), (10, 7, 6),
         (7, 1, 8), (3, 9, 4), (3, 4, 2), (3, 2, 6), (3, 6, 8), (3, 8, 9), (4, 9, 5), (2, 4, 11), (6, 2, 10),
         (8, 6, 7), (9, 8, 1)]
    v = [np.array(p, float) / np.linalg.norm(p) for p in v]
    for _ in range(n):
        cache, nf = {}, []
        def mid(a, b):
            k = (min(a, b), max(a, b))
            if k not in cache:
                p = v[a] + v[b]
                v.append(p / np.linalg.norm(p))
                cache[k] = len(v) - 1
            return cache[k]
        for a, b, c in f:
            ab, bc, ca = mid(a, b), mid(b, c), mid(c, a)
            nf += [(a, ab, ca), (b, bc, ab), (c, ca, bc), (ab, bc, ca)]
        f = nf
    return np.array(v), f


def add(mat, a, b, c, centre=np.zeros(3)):
    tris[mat].append((a, b, c, centre))


unit = lambda p: np.asarray(p, float) / np.linalg.norm(p)
away = lambda p, q: unit(np.dot(q, p) * p - q)
turn = lambda p, t, deg: unit(p * np.cos(np.radians(deg)) + t * np.sin(np.radians(deg)))

# The level pins on Globe.prefab, in this file's coordinates (Unity mirrors x when it imports an OBJ). Level 1 is inland; the others are on a coast
# that faces away from Level 1.
PINS = {k: unit(p) for k, p in {
    "Tutorial": (0.262, 0.649, -0.796), "Level1": (0.568, 0.069, -0.933), "Level2": (1.045, 0.127, -0.184),
    "Level3": (-1.045, 0.083, -0.217), "Level4": (0.474, -0.667, -0.705)}.items()}
caps = [(PINS["Level1"], 28)]
sea = {}
for name, p in PINS.items():
    if name == "Level1":
        continue
    sea[name] = away(p, PINS["Level1"])
    caps.append((turn(p, -sea[name], 14), 20))
while len(caps) < 14:
    d = unit(rng.normal(size=3))
    if min(np.degrees(np.arccos(np.clip(np.dot(d, p), -1, 1))) for p in PINS.values()) > 36:
        caps.append((d, 11 + 7 * rng.random()))

# Ocean and land: land faces are lifted and get side walls where they meet the sea.
v, f = icosphere(3)
land = lambda p: any(np.dot(unit(p), c) > np.cos(np.radians(r)) for c, r in caps)
is_land = [land((v[a] + v[b] + v[c]) / 3) for a, b, c in f]
centres = np.array([unit(v[a] + v[b] + v[c]) for a, b, c in f])
for name, p in PINS.items():
    ang = np.degrees(np.arccos(np.clip(centres @ p, -1, 1)))
    under = is_land[int(np.argmin(ang))]
    nearest_sea = min((a for a, l in zip(ang, is_land) if not l), default=180)
    print(f"{name}: on land {under}, nearest sea {nearest_sea:.0f} deg")
    assert under and (nearest_sea > 15 if name == "Level1" else nearest_sea < 12)
edges = {}
for i, (a, b, c) in enumerate(f):
    for e in ((a, b), (b, c), (c, a)):
        edges[e] = i
for i, (a, b, c) in enumerate(f):
    if not is_land[i]:
        add("Blue", v[a], v[b], v[c])
        continue
    up = 1.06
    add("Green", v[a] * up, v[b] * up, v[c] * up)
    for p, q in ((a, b), (b, c), (c, a)):
        if not is_land[edges[(q, p)]]:
            for w in ((v[p] * up, v[p], v[q]), (v[p] * up, v[q], v[q] * up)):
                add("DarkGreen", *w)
                add("DarkGreen", w[0], w[2], w[1])


def frame(n):
    n = n / np.linalg.norm(n)
    t = np.cross(n, [0, 1, 0] if abs(n[1]) < 0.9 else [1, 0, 0])
    t /= np.linalg.norm(t)
    return n, t, np.cross(n, t)


def prism(mat, at, n, r0, r1, h0, h1, sides=6, top=None):
    n, t, b = frame(n)
    ring = lambda r, h: [at + n * h + (t * np.cos(k * 2 * np.pi / sides) + b * np.sin(k * 2 * np.pi / sides)) * r for k in range(sides)]
    lo, hi = ring(r0, h0), ring(r1, h1)
    for k in range(sides):
        j = (k + 1) % sides
        mid = at + n * (h0 + h1) / 2
        add(mat, lo[k], lo[j], hi[j], mid)
        add(mat, lo[k], hi[j], hi[k], mid)
        if r1 > 0:
            add(top or mat, hi[k], hi[j], at + n * h1, at)


# Mountains inland, clear of the pins.
for d in (turn(PINS["Level1"], away(PINS["Level1"], PINS["Tutorial"]), 17), turn(PINS["Level2"], -sea["Level2"], 20),
          turn(PINS["Level3"], -sea["Level3"], 20)):
    prism("Brown", d * 1.05, d, 0.16, 0.11, 0, 0.08, 5)
    prism("Snow", d * 1.05, d, 0.11, 0.0, 0.08, 0.3, 5)
# Smaller peaks and brown hills on the bigger islands.
for c, r in caps[5:]:
    if r > 15:
        prism("Brown", c * 1.05, c, 0.1, 0.07, 0, 0.05, 5)
        prism("Snow", c * 1.05, c, 0.07, 0.0, 0.05, 0.18, 5)
    else:
        prism("LightBrown", c * 1.05, c, 0.07, 0.0, 0, 0.07, 5)
# Lighthouse on the Level 4 coast, beside the pin.
light = turn(PINS["Level4"], np.cross(PINS["Level4"], sea["Level4"]), 9)
for k in range(4):
    prism("Red" if k % 2 == 0 else "White", light * 1.06, light, 0.05 - 0.005 * k, 0.045 - 0.005 * k, 0.05 * k, 0.05 * (k + 1), 8)
prism("Red", light * 1.06, light, 0.04, 0.0, 0.2, 0.26, 8)
# Wooden pier on the far coast of the Level 3 land.
pier = turn(PINS["Level3"], -sea["Level3"], 32)
n, t, b = frame(pier)
for k in range(5):
    at = pier * 1.03 + t * (0.05 * k - 0.1)
    prism("LightBrown", at, pier, 0.03, 0.03, 0, 0.02, 4)
# Clouds: a row of flattened puffs, biggest in the middle, sharing a flat underside.
cv, cf = icosphere(1)
for d in np.array([(1, 1, 1), (1, -1, -1), (-1, 1, -1), (-1, -1, 1)]) / 3 ** 0.5:
    n, t, b = frame(d)
    t = turn(t, b, 180 * rng.random())
    b = np.cross(n, t)
    size = 0.8 + 0.4 * rng.random()
    count = int(rng.integers(4, 7))
    for k in range(count):
        x = 2 * k / (count - 1) - 1
        r = 0.09 * size * (1 - 0.45 * x * x) * (0.85 + 0.3 * rng.random())
        at = d * 1.45 + t * x * 0.17 * size + b * 0.03 * rng.normal() + n * r * 0.3
        puff = lambda q: at + r * (n * max(0.75 * q[0], -0.3) + t * 1.1 * q[1] + b * q[2])
        for a, b2, c in cf:
            add("White", puff(cv[a]), puff(cv[b2]), puff(cv[c]), at)

with open(DST + "earth.mtl", "w") as m:
    for name, (r, g, b3) in MATS.items():
        m.write(f"newmtl {name}\nKd {r:.6f} {g:.6f} {b3:.6f}\nKs 0.5 0.5 0.5\nNs 96\nd 1\nillum 2\n\n")
with open(DST + "earth.obj", "w") as o:
    o.write("mtllib earth.mtl\no Globe\n")
    vi = 1
    for name, ts in tris.items():
        o.write(f"usemtl {name}\n")
        for a, b2, c, c0 in ts:
            nrm = np.cross(b2 - a, c - a)
            nrm /= np.linalg.norm(nrm) + 1e-12
            if np.dot(nrm, (a + b2 + c) / 3 - c0) < 0 and name != "DarkGreen":
                b2, c = c, b2
                nrm = -nrm
            for p in (a, b2, c):
                o.write(f"v {p[0]:.5f} {p[1]:.5f} {p[2]:.5f}\n")
            o.write(f"vn {nrm[0]:.4f} {nrm[1]:.4f} {nrm[2]:.4f}\n")
            o.write(f"f {vi}//{vi // 3 + 1} {vi + 1}//{vi // 3 + 1} {vi + 2}//{vi // 3 + 1}\n")
            vi += 3
print({k: len(x) for k, x in tris.items()})
