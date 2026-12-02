"""Source of truth for the simplified plate model.

Run:  python3 Tools/plates_src.py            -> writes Assets/Warper/Resources/Data/plates.json
      python3 Tools/plates_src.py preview    -> also renders Tools/preview.png (equirectangular maps per era)

Coordinates are (lat, lon) in degrees, modern positions. Rotations are right-handed about
Earth's centre (positive = counter-clockwise seen from above the pole), the usual convention for
Euler poles in plate reconstructions.

Keyframe kinds:
  ["pole", t, poleLat, poleLon, angle]      finite rotation relative to the parent plate
  ["to",   t, lat, lon, spin]               move the plate's reference point to (lat, lon), then spin about it

The model is deliberately coarse (a handful of rigid plates) - good enough to show Pangaea
assembling and breaking apart on a hologram, not a research-grade reconstruction.
"""
import json, math, os, sys, struct, zlib

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "Assets", "Warper", "Resources", "Data", "plates.json")

PLATES = [
    {
        "id": "africa", "name": "African Plate", "parent": "", "color": [0.95, 0.62, 0.25],
        "ref": [5, 20],
        "polygons": {
            "Africa": [(35.8,-5.9),(35.2,-2),(36.8,3),(37,10),(33.5,10.5),(32.5,15),(30.5,19),(32.8,21.5),(31.5,25),(31.2,29.8),(31.2,32.3),(29.9,32.5),(27,34),(22,36.8),(18,38.5),(15,39.5),(12.5,43.3),(11.5,44),(11.8,51.2),(4,48),(-1.5,42),(-6,39),(-10.5,40.5),(-15,40.7),(-20,35),(-25,33),(-26,32.8),(-30,31),(-34,25.5),(-34.8,20),(-34,18.4),(-31,17.5),(-28.6,16.4),(-22,14.4),(-17,11.7),(-12,13.7),(-6,12.2),(-1,9),(4,9.5),(4.5,6),(6.3,2),(5,-2),(4.3,-7.5),(6.5,-11),(9.5,-13.5),(12,-16.7),(14.7,-17.5),(21,-17),(26,-14.5),(28.5,-11),(32,-9.3)],
            "Madagascar": [(-12,49.3),(-16,50.3),(-25,47),(-25.5,45),(-21,43.5),(-16,44.5)],
            "Arabia": [(29.5,34.9),(27,35.5),(22,39),(16,42.8),(12.6,43.5),(13,45),(15,49),(17,52),(18.5,56.5),(22.5,59.8),(24.5,57),(26.5,56.3),(24,54),(24.5,51.5),(27,50),(30,48),(31,47),(33,44),(35,40),(37,36.5),(35,35.9),(33,35),(31,34.5)],
        },
        "keys": [["to",0,5,20,0],["to",3,5,20,0],["to",50,1,17,-4],["to",150,-12,12,-15],["to",230,-18,12,-20],["to",300,-35,15,-25]],
    },
    {
        "id": "samerica", "name": "South American Plate", "parent": "africa", "color": [0.45, 0.85, 0.4],
        "ref": [-15, -60],
        "polygons": {
            "South America": [(12,-72),(11,-64),(10,-61),(7,-58),(5,-52),(2,-50),(0,-50),(-2,-44),(-5,-36),(-8,-35),(-13,-38.5),(-18,-39.5),(-23,-42),(-25,-48),(-29,-49),(-34,-53),(-36,-57),(-39,-62),(-42,-64),(-46,-67),(-50,-68),(-53,-69),(-55,-67),(-55,-71),(-52,-75),(-45,-74),(-40,-73.7),(-33,-71.6),(-27,-70.9),(-18,-70.3),(-15,-75.5),(-6,-81),(-3,-80.5),(1,-80),(4,-77.5),(8,-77),(9,-76),(11,-75)],
        },
        "keys": [["pole",0,44,-30.6,0],["pole",50,44,-30.6,20],["pole",84,44,-30.6,34],["pole",120,44,-30.6,54],["pole",130,44,-30.6,57],["pole",300,44,-30.6,57]],
    },
    {
        "id": "namerica", "name": "North American Plate", "parent": "africa", "color": [0.35, 0.6, 1.0],
        "ref": [45, -100],
        "polygons": {
            "North America": [(65,-168),(71,-157),(70,-141),(69,-130),(68,-115),(69,-100),(71,-90),(68,-82),(62,-78),(60,-70),(58,-62),(52,-56),(47,-53),(45,-62),(43,-70),(41,-72),(38,-76),(35,-76),(31,-81),(27,-80),(25,-80.5),(27,-82.5),(30,-84),(30,-89),(29,-94),(26,-97),(21,-97),(19,-96),(18,-94),(21,-90),(21,-87),(16,-88),(15,-84),(11,-83.5),(9,-79),(8,-77),(7,-78),(8,-82),(13,-88),(16,-95),(20,-105),(23,-106),(31,-113),(29,-113),(23,-110),(28,-115),(32,-117),(35,-121),(40,-124),(48,-125),(55,-131),(59,-139),(60,-146),(59,-152),(57,-158),(55,-164),(60,-162),(63,-165)],
            "Greenland": [(60,-43),(65,-40),(70,-22),(76,-19),(81,-12),(83,-30),(82,-55),(78,-72),(76,-68),(70,-54),(65,-52)],
            "Canadian Arctic": [(70,-120),(73,-125),(77,-118),(80,-95),(83,-70),(80,-65),(76,-78),(74,-90),(72,-95),(70,-105)],
        },
        "keys": [["pole",0,67,-13,0],["pole",50,67,-13,18],["pole",84,67,-13,30],["pole",120,67,-13,50],["pole",150,67,-13,60],["pole",175,67,-13,72],["pole",195,67,-13,75.5],["pole",300,67,-13,75.5]],
    },
    {
        "id": "eurasia", "name": "Eurasian Plate", "parent": "namerica", "color": [0.85, 0.4, 0.85],
        "ref": [55, 90],
        "polygons": {
            "Eurasia": [(36,-6),(37,-9),(43,-9),(43.5,-2),(46,-1.5),(48,-4.7),(49.5,0),(51,2),(53.5,6),(55,8.2),(57.5,10),(56,12),(54.5,14),(54.5,19),(57,21.5),(59.5,23),(60.5,28),(61,21.5),(65.5,22.5),(63,19),(60,18),(56,16),(58.5,11),(59,6),(62,5),(65,12),(69,16),(71,25),(70,31),(69,36),(66.5,41),(68,44),(68.5,54),(70,60),(72,69),(73,80),(75,90),(77.7,104),(76,112),(73.5,128),(72,140),(71,152),(70,160),(69.5,170),(66,188),(64,187),(62,180),(60,170),(59.5,163),(56,162),(51,156.5),(56,155.5),(59.5,155),(59,143),(54,137),(53,141),(48.5,140.5),(43,132),(39,127.5),(37.5,129.4),(35,129),(34.7,126.5),(37.6,126.6),(39.5,125),(40.5,121.8),(39,118),(37,122.5),(35,119.5),(31,122),(27,120),(23,117),(21.5,111),(21.5,108),(19,105.7),(16,108),(11,109),(10.3,106),(8.6,104.8),(10.5,104.5),(13.5,100.5),(12,99.2),(7,100.3),(1.3,103.8),(2.5,101.5),(7,98.3),(12,98.6),(16.5,97.5),(16,94.3),(20,93),(22.5,91.8),(26.5,92),(27.5,88),(30.5,81),(35,74),(33,70),(30,67),(28,66.5),(25.3,66.5),(25.3,61.5),(26.5,57),(27,56.3),(27,54),(30,50),(30.5,48.5),(33,46),(37,42),(37,36.5),(36.2,36),(36.6,30.5),(37,27.5),(40.5,26.2),(40.8,23),(38,24),(37,22),(38.5,21),(40,19.5),(42,19),(45.5,13.5),(44,12.5),(41.5,13),(40,15.5),(38,15.6),(38.9,16.5),(40.2,18.5),(41.5,16),(42.5,14),(44.2,12.3),(44.4,8.8),(43.2,6),(43.3,3.2),(41.5,2.2),(39.5,-0.3),(38.8,0.2),(37.5,-1),(36.7,-4.4)],
            "British Isles": [(50,-5.5),(51.5,1.5),(53,1.7),(55.5,-1.5),(58.6,-3),(58.5,-5),(56.5,-6),(55,-5),(53.4,-3),(51.6,-5)],
            "Ireland": [(51.5,-10),(55.3,-7.5),(54,-6),(52,-6.3)],
            "Japan": [(31,130.5),(33.5,130.5),(35.5,133),(36,136),(38,139),(41,140),(43,141.5),(45.5,142),(43,145.5),(41.5,141),(39,142),(35,140.5),(34.5,137),(33.5,135.5),(33,132)],
            "Sumatra": [(5.5,95.3),(1,104),(-6,106),(-4,102),(0,99)],
            "Java": [(-6,106),(-7,114.5),(-8.7,114.5),(-7.7,106)],
            "Borneo": [(7,117),(1,119),(-4,116),(-3,110),(1.5,109),(4.5,114)],
        },
        "keys": [["pole",0,88.5,27.7,0],["pole",20,88.5,27.7,-5],["pole",50,88.5,27.7,-12],["pole",84,88.5,27.7,-20],["pole",120,88.5,27.7,-30],["pole",150,88.5,27.7,-35],["pole",200,88.5,27.7,-38],["pole",300,88.5,27.7,-38]],
    },
    {
        "id": "india", "name": "Indian Plate", "parent": "africa", "color": [1.0, 0.85, 0.3],
        "ref": [22, 79],
        "polygons": {
            "India": [(35,74),(30.5,81),(27.5,88),(27.3,92),(24,92.5),(22,90),(21.5,87),(19.5,85),(16,82),(13.5,80.2),(10,79.8),(8.1,77.5),(10,76.2),(15,74),(19,72.8),(21,72.7),(22.5,69),(24.5,67.5),(25.5,66.5),(28,66.5),(30,67),(33,70)],
        },
        "keys": [["to",0,22,79,0],["to",20,19,79,-4],["to",50,8,78,-12],["to",70,-8,72,-25],["to",90,-18,64,-38],["to",120,-25,58,-47],["to",140,-28,56,-50],["to",300,-28,56,-50]],
    },
    {
        "id": "antarctica", "name": "Antarctic Plate", "parent": "africa", "color": [0.85, 0.95, 1.0],
        "ref": [-80, 30],
        "polygons": {
            "Antarctica": [(-63,-57),(-65.5,-64),(-68.5,-67.5),(-73,-75),(-73,-100),(-75,-110),(-74,-130),(-77,-150),(-78,-165),(-77,175),(-72,170),(-70,163),(-67,145),(-66.5,120),(-66,100),(-67,80),(-69,70),(-67.5,60),(-67,45),(-69.5,35),(-70,20),(-70,0),(-71,-12),(-73,-20),(-76,-28),(-78,-36),(-77.5,-45),(-74,-61),(-70,-61),(-66,-60.5)],
        },
        "keys": [["to",0,-80,30,0],["to",50,-80,30,-8],["to",100,-62,34,-25],["to",130,-50,33,-40],["to",160,-44,33,-45],["to",300,-44,33,-45]],
    },
    {
        "id": "australia", "name": "Australian Plate", "parent": "antarctica", "color": [1.0, 0.5, 0.45],
        "ref": [-25, 134],
        "polygons": {
            "Australia": [(-10.7,142.5),(-16,145.5),(-19,146.5),(-23,150.7),(-28,153.5),(-33,151.5),(-37.5,150),(-38.5,146),(-38,140.5),(-35.5,138.5),(-32.5,137.8),(-35,136),(-32,133.5),(-31.5,128),(-34,123),(-35,117.5),(-33,115),(-31,115.3),(-26,113.5),(-22,114),(-20,119),(-17,122.5),(-14,126),(-15,129.5),(-12,131),(-11.2,132.5),(-12.3,136.6),(-15,135.5),(-17.5,140.8),(-12,141.8)],
            "Tasmania": [(-40.8,144.7),(-41,148.3),(-43.5,146.8),(-42,145.3)],
            "New Guinea": [(-1.5,131),(-5,138),(-8,143),(-10.5,150.5),(-6,147.5),(-3,141),(-2.5,134)],
            "New Zealand": [(-34.4,172.7),(-37.5,178.5),(-41.5,175.5),(-46.6,169),(-46,166.5),(-43.5,170),(-40.5,172.5),(-38,174.5)],
        },
        "keys": [["to",0,-25,134,0],["to",20,-33,132,0],["to",50,-50,131,-2],["to",85,-61,132,-5],["to",300,-61,132,-5]],
    },
]


# Future scenarios: ABSOLUTE "to" keys (ref point -> target, spin) at negative times (= Myr in the future).
# Illustrative schematics of published hypotheses, not predictions:
#   Pangaea Proxima (Scotese): Atlantic closes, Americas return to Africa/Europe.
#   Novopangaea (Nield 2007): Pacific closes, Americas meet East Asia & Australia.
#   Amasia (Mitchell et al. 2012): Americas and Asia converge over the Arctic.
FUTURE = {
    "proxima": {"name": "Pangaea Proxima", "blurb": "The Atlantic closes and the Americas swing back into Africa and Europe.",
        "keys": {
            "africa":     [["to",-250,18,12,15]],
            "eurasia":    [["to",-250,52,78,-8]],
            "namerica":   [["to",-250,35,-62,-30]],
            "samerica":   [["to",-250,-22,-28,-65]],
            "india":      [["to",-250,32,70,10]],
            "australia":  [["to",-250,5,120,-30]],
            "antarctica": [["to",-250,-70,20,-10]],
        }},
    "novopangaea": {"name": "Novopangaea", "blurb": "The Atlantic keeps widening; the Pacific closes as the Americas meet Asia and Australia.",
        "keys": {
            "africa":     [["to",-250,15,30,5]],
            "eurasia":    [["to",-250,52,100,5]],
            "namerica":   [["to",-250,48,-165,45]],
            "samerica":   [["to",-250,-12,-160,40]],
            "india":      [["to",-250,30,85,0]],
            "australia":  [["to",-250,12,150,-20]],
            "antarctica": [["to",-250,-40,135,30]],
        }},
    "amasia": {"name": "Amasia", "blurb": "The Arctic Ocean closes as the Americas and Asia converge near the North Pole.",
        "keys": {
            "africa":     [["to",-250,32,35,10]],
            "eurasia":    [["to",-250,62,115,20]],
            "namerica":   [["to",-250,68,-150,-30]],
            "samerica":   [["to",-250,25,-150,-20]],
            "india":      [["to",-250,40,85,5]],
            "australia":  [["to",-250,25,140,0]],
            "antarctica": [["to",-250,-50,40,0]],
        }},
}
SCENARIO = None

# ---------------------------------------------------------------- math

def vec(lat, lon):
    la, lo = math.radians(lat), math.radians(lon)
    return (math.cos(la) * math.cos(lo), math.cos(la) * math.sin(lo), math.sin(la))

def latlon(v):
    x, y, z = v
    return math.degrees(math.asin(max(-1, min(1, z)))), math.degrees(math.atan2(y, x))

def qaxis(axis, deg):
    h = math.radians(deg) / 2
    s = math.sin(h)
    return (math.cos(h), axis[0] * s, axis[1] * s, axis[2] * s)

def qmul(a, b):
    aw, ax, ay, az = a; bw, bx, by, bz = b
    return (aw*bw - ax*bx - ay*by - az*bz, aw*bx + ax*bw + ay*bz - az*by,
            aw*by - ax*bz + ay*bw + az*bx, aw*bz + ax*by - ay*bx + az*bw)

def qconj(q): return (q[0], -q[1], -q[2], -q[3])

def qrot(q, v):
    p = qmul(qmul(q, (0, v[0], v[1], v[2])), qconj(q))
    return (p[1], p[2], p[3])

def cross(a, b): return (a[1]*b[2]-a[2]*b[1], a[2]*b[0]-a[0]*b[2], a[0]*b[1]-a[1]*b[0])
def dot(a, b): return a[0]*b[0]+a[1]*b[1]+a[2]*b[2]
def norm(a):
    l = math.sqrt(dot(a, a)); return (a[0]/l, a[1]/l, a[2]/l)

def qfromto(a, b):
    c = cross(a, b); d = dot(a, b)
    if d > 0.999999: return (1, 0, 0, 0)
    ang = math.degrees(math.acos(max(-1, min(1, d))))
    return qaxis(norm(c), ang)

def qslerp(a, b, t):
    d = sum(x*y for x, y in zip(a, b))
    if d < 0: b = tuple(-x for x in b); d = -d
    if d > 0.9995:
        r = tuple(x + (y - x) * t for x, y in zip(a, b))
    else:
        th = math.acos(d); s = math.sin(th)
        wa, wb = math.sin((1 - t) * th) / s, math.sin(t * th) / s
        r = tuple(wa*x + wb*y for x, y in zip(a, b))
    l = math.sqrt(sum(x*x for x in r))
    return tuple(x / l for x in r)

def key_quat(plate, k):
    kind = k[0]
    if kind == "pole":
        return qaxis(vec(k[2], k[3]), k[4])
    ref = vec(*plate["ref"]); tgt = vec(k[2], k[3])
    return qmul(qaxis(tgt, k[4]), qfromto(ref, tgt))

BYID = {p["id"]: p for p in PLATES}

def rel_quat(p, t):
    keys = p["keys"]
    if t <= keys[0][1]: return key_quat(p, keys[0])
    for a, b in zip(keys, keys[1:]):
        if t <= b[1]:
            f = (t - a[1]) / (b[1] - a[1])
            return qslerp(key_quat(p, a), key_quat(p, b), f)
    return key_quat(p, keys[-1])

def abs_quat(p, t):
    if t < 0 and SCENARIO:
        keys = FUTURE[SCENARIO]["keys"].get(p["id"])
        q0 = abs_quat(p, 0)
        if not keys: return q0
        seq = [(0, q0)] + [(k[1], key_quat(p, k)) for k in keys]
        for (ta, qa), (tb, qb) in zip(seq, seq[1:]):
            if t >= tb: return qslerp(qa, qb, (t - ta) / (tb - ta))
        return seq[-1][1]
    q = rel_quat(p, t)
    if p["parent"]:
        q = qmul(abs_quat(BYID[p["parent"]], t), q)
    return q

# ------------------------------------------------------------ polygon test (azimuthal equidistant about plate ref)

def project(center, v):
    # tangent basis at centre
    up = (0, 0, 1) if abs(center[2]) < 0.99 else (1, 0, 0)
    e = norm(cross(up, center)); n = cross(center, e)
    d = max(-1, min(1, dot(center, v)))
    ang = math.acos(d)
    px, py = dot(v, e), dot(v, n)
    l = math.hypot(px, py)
    if l < 1e-9: return (0.0, 0.0)
    return (px / l * ang, py / l * ang)

def inside(pt, poly):
    x, y = pt; c = False; j = len(poly) - 1
    for i in range(len(poly)):
        xi, yi = poly[i]; xj, yj = poly[j]
        if (yi > y) != (yj > y) and x < (xj - xi) * (y - yi) / (yj - yi) + xi: c = not c
        j = i
    return c

def prepare():
    for p in PLATES:
        c = vec(*p["ref"])
        p["_c"] = c
        p["_polys"] = [[project(c, vec(la, lo)) for la, lo in pts] for pts in p["polygons"].values()]

def plate_at(v_modern_by_plate):
    pass

# ------------------------------------------------------------ export

def export():
    out = {"plates": []}
    for p in PLATES:
        out["plates"].append({
            "id": p["id"], "name": p["name"], "parent": p["parent"], "color": p["color"],
            "refLat": p["ref"][0], "refLon": p["ref"][1],
            "polygons": [{"name": n, "pts": [c for ll in pts for c in ll]} for n, pts in p["polygons"].items()],
            "keys": [{"kind": k[0], "t": k[1], "a": k[2], "b": k[3], "c": k[4]} for k in p["keys"]],
        })
    out["scenarios"] = [{"id": sid, "name": sc["name"], "blurb": sc["blurb"],
        "plates": [{"id": pid, "keys": [{"kind": k[0], "t": k[1], "a": k[2], "b": k[3], "c": k[4]} for k in keys]} for pid, keys in sc["keys"].items()]}
        for sid, sc in FUTURE.items()]
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    with open(OUT, "w") as f:
        json.dump(out, f, indent=1)
    print("wrote", os.path.normpath(OUT))

# ------------------------------------------------------------ preview

def write_png(path, w, h, rows):
    raw = b"".join(b"\x00" + bytes(r) for r in rows)
    def chunk(t, d): return struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d) & 0xffffffff)
    png = b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 2, 0, 0, 0)) + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b"")
    open(path, "wb").write(png)

def render(times, scale=2):
    prepare()
    W, H = 180 * scale, 90 * scale
    rows = []
    for t in times:
        inv = {p["id"]: qconj(abs_quat(p, t)) for p in PLATES}
        for j in range(H):
            lat = 90 - (j + 0.5) * 180 / H
            row = []
            for i in range(W):
                lon = -180 + (i + 0.5) * 360 / W
                v = vec(lat, lon)
                col = (20, 40, 80)
                if abs(lat) < 0.6 or abs(lon) < 0.6: col = (60, 70, 110)
                for p in PLATES:
                    m = qrot(inv[p["id"]], v)
                    if dot(m, p["_c"]) < -0.2: continue
                    pp = project(p["_c"], m)
                    if any(inside(pp, poly) for poly in p["_polys"]):
                        col = tuple(int(255 * c) for c in p["color"]); break
                row.extend(col)
            rows.append(row)
        rows.append([255] * (W * 3))
    write_png(os.path.join(HERE, "preview.png"), W, len(rows), rows)
    print("preview", times)

if __name__ == "__main__":
    export()
    if len(sys.argv) > 1 and sys.argv[1] == "preview":
        args = sys.argv[2:]
        if args and not args[0].lstrip("-").replace(".","").isdigit(): SCENARIO = args.pop(0)
        ts = [float(x) for x in args] or [0, 50, 150, 230, 300]
        render(ts)
