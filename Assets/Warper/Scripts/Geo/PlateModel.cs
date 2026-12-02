using System;
using System.Collections.Generic;
using UnityEngine;

namespace Warper.Geo
{
    /// <summary>
    /// Simplified rigid-plate reconstruction (source: Tools/plates_src.py -> Resources/Data/plates.json).
    /// Plates carry modern outlines and keyframed finite rotations; a plate's absolute rotation is its
    /// parent's rotation composed with its own. The same maths runs in the Python preview tool.
    /// </summary>
    public class PlateModel
    {
        [Serializable] class FileJson { public PlateJson[] plates; public ScenarioJson[] scenarios; }
        [Serializable] class ScenarioJson { public string id, name, blurb; public ScenarioPlateJson[] plates; }
        [Serializable] class ScenarioPlateJson { public string id; public KeyJson[] keys; }

        /// <summary>A future-supercontinent hypothesis: absolute plate targets at negative times (Myr from now).</summary>
        public class Scenario
        {
            public string Id, Name, Blurb;
            public readonly Dictionary<string, List<(double t, QuatD q)>> Keys = new Dictionary<string, List<(double, QuatD)>>();
        }

        public readonly List<Scenario> Scenarios = new List<Scenario>();
        public Scenario ActiveScenario;
        public Scenario GetScenario(string id) => Scenarios.Find(s => s.Id == id);
        [Serializable] class PlateJson { public string id, name, parent; public float[] color; public float refLat, refLon; public PolyJson[] polygons; public KeyJson[] keys; }
        [Serializable] class PolyJson { public string name; public float[] pts; }
        [Serializable] class KeyJson { public string kind; public float t, a, b, c; }

        public class Polygon
        {
            public string Name;
            public Vector2[] Projected;   // azimuthal-equidistant about the plate reference point
            public Rect Bounds;
            public List<Vector2> LatLon = new List<Vector2>();
        }

        public class Plate
        {
            public string Id, Name, ParentId;
            public Plate Parent;
            public PlateModel Model;
            public Color Color;
            public Vec3d Ref;
            public List<Polygon> Polygons = new List<Polygon>();
            public List<(double t, QuatD q)> Keys = new List<(double, QuatD)>();

            public QuatD Relative(double ma)
            {
                if (ma <= Keys[0].t) return Keys[0].q;
                for (int i = 0; i < Keys.Count - 1; i++)
                {
                    if (ma <= Keys[i + 1].t)
                    {
                        double f = (ma - Keys[i].t) / (Keys[i + 1].t - Keys[i].t);
                        return QuatD.Slerp(Keys[i].q, Keys[i + 1].q, f);
                    }
                }
                return Keys[Keys.Count - 1].q;
            }

            public QuatD Absolute(double ma)
            {
                if (ma < 0)
                {
                    var q0 = Absolute(0);
                    var sc = Model?.ActiveScenario;
                    if (sc == null || !sc.Keys.TryGetValue(Id, out var keys)) return q0;
                    double ta = 0; var qa = q0;
                    foreach (var (tb, qb) in keys)
                    {
                        if (ma >= tb) return QuatD.Slerp(qa, qb, (ma - ta) / (tb - ta));
                        ta = tb; qa = qb;
                    }
                    return qa;
                }
                return Parent != null ? Parent.Absolute(ma) * Relative(ma) : Relative(ma);
            }

            /// <summary>Polygon containing a modern-frame unit vector, or null.</summary>
            public Polygon Find(Vec3d modern)
            {
                if (Vec3d.Dot(modern, Ref) < -0.2) return null;
                var p = Project(Ref, modern);
                foreach (var poly in Polygons)
                    if (poly.Bounds.Contains(p) && Inside(p, poly.Projected)) return poly;
                return null;
            }
        }

        public readonly List<Plate> Plates = new List<Plate>();
        readonly Dictionary<string, Plate> byId = new Dictionary<string, Plate>();

        static PlateModel instance;
        public static PlateModel Instance => instance ??= Load();

        public Plate Get(string id) => byId.TryGetValue(id, out var p) ? p : null;

        static PlateModel Load()
        {
            var model = new PlateModel();
            var asset = Resources.Load<TextAsset>("Data/plates");
            if (asset == null) { Debug.LogError("Warper: plates.json missing"); return model; }
            var file = JsonUtility.FromJson<FileJson>(asset.text);
            foreach (var pj in file.plates)
            {
                var plate = new Plate
                {
                    Model = model,
                    Id = pj.id, Name = pj.name, ParentId = pj.parent,
                    Color = new Color(pj.color[0], pj.color[1], pj.color[2]),
                    Ref = Vec3d.FromLatLon(pj.refLat, pj.refLon)
                };
                foreach (var poly in pj.polygons)
                {
                    var pg = new Polygon { Name = poly.name };
                    var proj = new List<Vector2>();
                    for (int i = 0; i + 1 < poly.pts.Length; i += 2)
                    {
                        pg.LatLon.Add(new Vector2(poly.pts[i], poly.pts[i + 1]));
                        proj.Add(Project(plate.Ref, Vec3d.FromLatLon(poly.pts[i], poly.pts[i + 1])));
                    }
                    pg.Projected = proj.ToArray();
                    float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
                    foreach (var v in proj) { minX = Mathf.Min(minX, v.x); minY = Mathf.Min(minY, v.y); maxX = Mathf.Max(maxX, v.x); maxY = Mathf.Max(maxY, v.y); }
                    pg.Bounds = Rect.MinMaxRect(minX, minY, maxX, maxY);
                    plate.Polygons.Add(pg);
                }
                foreach (var k in pj.keys) plate.Keys.Add((k.t, KeyQuat(plate, k)));
                model.Plates.Add(plate);
                model.byId[plate.Id] = plate;
            }
            foreach (var p in model.Plates)
                if (!string.IsNullOrEmpty(p.ParentId)) p.Parent = model.Get(p.ParentId);
            if (file.scenarios != null)
                foreach (var sj in file.scenarios)
                {
                    var sc = new Scenario { Id = sj.id, Name = sj.name, Blurb = sj.blurb };
                    foreach (var sp in sj.plates)
                    {
                        var plate = model.Get(sp.id);
                        if (plate == null) continue;
                        var list = new List<(double, QuatD)>();
                        foreach (var k in sp.keys) list.Add((k.t, KeyQuat(plate, k)));
                        list.Sort((a, b) => b.Item1.CompareTo(a.Item1)); // 0, -50, ... -250
                        sc.Keys[sp.id] = list;
                    }
                    model.Scenarios.Add(sc);
                }
            model.ActiveScenario = model.Scenarios.Count > 0 ? model.Scenarios[0] : null;
            return model;
        }

        static QuatD KeyQuat(Plate plate, KeyJson k)
        {
            if (k.kind == "pole") return QuatD.AxisAngle(Vec3d.FromLatLon(k.a, k.b), k.c);
            var tgt = Vec3d.FromLatLon(k.a, k.b);
            return QuatD.AxisAngle(tgt, k.c) * QuatD.FromTo(plate.Ref, tgt);
        }

        /// <summary>Which plate and landmass holds a modern-day location?</summary>
        public Plate PlateAtModern(double lat, double lon, out Polygon polygon)
        {
            var v = Vec3d.FromLatLon(lat, lon);
            foreach (var p in Plates)
            {
                polygon = p.Find(v);
                if (polygon != null) return p;
            }
            polygon = null;
            return null;
        }

        /// <summary>Follows a piece of crust (given by its modern position) back to a past time.</summary>
        public bool PaleoPosition(double lat, double lon, double ma, out double paleoLat, out double paleoLon)
        {
            var plate = PlateAtModern(lat, lon, out _);
            var v = Vec3d.FromLatLon(lat, lon);
            if (plate != null) v = plate.Absolute(ma).Rotate(v);
            v.ToLatLon(out paleoLat, out paleoLon);
            return plate != null;
        }

        /// <summary>Inverse query: what is at a paleo position at time ma? Returns the landmass's modern location.</summary>
        public Plate LandAtPaleo(Vec3d paleo, double ma, out Polygon polygon, out Vec3d modern)
        {
            foreach (var p in Plates)
            {
                var m = p.Absolute(ma).Conjugate.Rotate(paleo);
                polygon = p.Find(m);
                if (polygon != null) { modern = m; return p; }
            }
            polygon = null;
            modern = paleo;
            return null;
        }

        public static Vector2 Project(Vec3d center, Vec3d v)
        {
            var up = Math.Abs(center.z) < 0.99 ? new Vec3d(0, 0, 1) : new Vec3d(1, 0, 0);
            var e = Vec3d.Cross(up, center).Normalized;
            var n = Vec3d.Cross(center, e);
            double ang = Math.Acos(Math.Max(-1, Math.Min(1, Vec3d.Dot(center, v))));
            double px = Vec3d.Dot(v, e), py = Vec3d.Dot(v, n);
            double l = Math.Sqrt(px * px + py * py);
            if (l < 1e-9) return Vector2.zero;
            return new Vector2((float)(px / l * ang), (float)(py / l * ang));
        }

        public static bool Inside(Vector2 p, Vector2[] poly)
        {
            bool c = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                if ((poly[i].y > p.y) != (poly[j].y > p.y) &&
                    p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                    c = !c;
            }
            return c;
        }
    }

    /// <summary>Mountain belts that rise and erode on the hologram as time passes.</summary>
    public class MountainBelt
    {
        public string Name;
        public string PlateId;
        public Vector2[] Path;      // modern lat/lon
        public float Start, Peak, End; // Ma: begins rising, fully grown, eroded away (End may be negative = still standing)
        public string Note;

        public float HeightAt(float ma)
        {
            if (ma > Start) return 0;
            if (ma > Peak) return Mathf.InverseLerp(Start, Peak, ma);
            if (End >= 0 && ma < Peak) return Mathf.Lerp(1f, 0.15f, Mathf.InverseLerp(Peak, End, ma));
            return 1;
        }

        public static readonly MountainBelt[] All =
        {
            new MountainBelt { Name = "Central Pangean Mountains (Appalachians)", PlateId = "namerica", Start = 330, Peak = 300, End = 180,
                Path = new[] { new Vector2(33f, -86f), new Vector2(36f, -82f), new Vector2(40f, -77f), new Vector2(43f, -73f), new Vector2(46f, -68f), new Vector2(49f, -58f) },
                Note = "Formed as Gondwana and Laurussia collided to build Pangaea; once Himalayan-scale, now worn down." },
            new MountainBelt { Name = "Little Atlas / Mauritanides", PlateId = "africa", Start = 330, Peak = 300, End = 180,
                Path = new[] { new Vector2(31f, -8f), new Vector2(26f, -12f), new Vector2(20f, -15f), new Vector2(15f, -13f) },
                Note = "The African side of the same collision belt as the Appalachians." },
            new MountainBelt { Name = "Caledonides", PlateId = "eurasia", Start = 430, Peak = 400, End = 200,
                Path = new[] { new Vector2(56f, -5f), new Vector2(59f, 5f), new Vector2(63f, 10f), new Vector2(68f, 16f) },
                Note = "Older than Pangaea; lines up with the Appalachians when the Atlantic is closed." },
            new MountainBelt { Name = "Ural Mountains", PlateId = "eurasia", Start = 320, Peak = 260, End = -1,
                Path = new[] { new Vector2(52f, 58f), new Vector2(57f, 59f), new Vector2(62f, 59f), new Vector2(67f, 64f) },
                Note = "Stitched Europe to Siberia during Pangaea's assembly." },
            new MountainBelt { Name = "Andes", PlateId = "samerica", Start = 200, Peak = 10, End = -1,
                Path = new[] { new Vector2(8f, -73f), new Vector2(-2f, -78f), new Vector2(-15f, -72f), new Vector2(-25f, -68f), new Vector2(-35f, -70f), new Vector2(-45f, -72f), new Vector2(-52f, -73f) },
                Note = "Built by ocean crust sinking beneath South America; most uplift in the last ~25 million years." },
            new MountainBelt { Name = "Rocky Mountains", PlateId = "namerica", Start = 80, Peak = 55, End = -1,
                Path = new[] { new Vector2(60f, -130f), new Vector2(52f, -118f), new Vector2(45f, -111f), new Vector2(38f, -106f), new Vector2(33f, -106f) },
                Note = "Laramide orogeny, about 80-55 million years ago." },
            new MountainBelt { Name = "Himalaya & Tibet", PlateId = "eurasia", Start = 50, Peak = 5, End = -1,
                Path = new[] { new Vector2(35f, 74f), new Vector2(31f, 80f), new Vector2(28.5f, 86f), new Vector2(28f, 92f), new Vector2(29f, 96f) },
                Note = "Rising since India collided with Asia ~50 million years ago - and still rising." },
            new MountainBelt { Name = "Alps", PlateId = "eurasia", Start = 40, Peak = 10, End = -1,
                Path = new[] { new Vector2(44f, 7f), new Vector2(46f, 8f), new Vector2(46.5f, 11f), new Vector2(47f, 14f) },
                Note = "Africa pushing north into Europe." },
            new MountainBelt { Name = "East African Rift highlands", PlateId = "africa", Start = 30, Peak = 2, End = -1,
                Path = new[] { new Vector2(12f, 40f), new Vector2(8f, 39f), new Vector2(3f, 37f), new Vector2(-2f, 36f), new Vector2(-8f, 34f) },
                Note = "Uplift and rifting that dried East Africa - the stage for human evolution." },
        };
    }

    /// <summary>International Chronostratigraphic Chart periods and official colours.</summary>
    public static class GeoTimeScale
    {
        public struct Period { public string Name; public float Start, End; public Color Color; }

        public static readonly Period[] Periods =
        {
            new Period { Name = "Carboniferous", Start = 358.9f, End = 298.9f, Color = Hex(0x67A599) },
            new Period { Name = "Permian", Start = 298.9f, End = 251.9f, Color = Hex(0xF04028) },
            new Period { Name = "Triassic", Start = 251.9f, End = 201.4f, Color = Hex(0x812B92) },
            new Period { Name = "Jurassic", Start = 201.4f, End = 145f, Color = Hex(0x34B2C9) },
            new Period { Name = "Cretaceous", Start = 145f, End = 66f, Color = Hex(0x7FC64E) },
            new Period { Name = "Paleogene", Start = 66f, End = 23.03f, Color = Hex(0xFD9A52) },
            new Period { Name = "Neogene", Start = 23.03f, End = 2.58f, Color = Hex(0xFFE619) },
            new Period { Name = "Quaternary", Start = 2.58f, End = 0f, Color = Hex(0xF9F97F) },
        };

        public static Period At(float ma)
        {
            foreach (var p in Periods) if (ma <= p.Start && ma >= p.End) return p;
            return ma > 358.9f ? Periods[0] : Periods[Periods.Length - 1];
        }

        public static Color Hex(int rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);

        public struct Event { public float Ma; public string Label; }
        public static readonly Event[] Events =
        {
            new Event { Ma = 300, Label = "Coal forests & giant insects" },
            new Event { Ma = 251.9f, Label = "Great Dying (end-Permian extinction)" },
            new Event { Ma = 233, Label = "Carnian Pluvial Episode - dinosaurs diversify" },
            new Event { Ma = 201.4f, Label = "End-Triassic extinction" },
            new Event { Ma = 180, Label = "Central Atlantic opens" },
            new Event { Ma = 130, Label = "South Atlantic begins to open" },
            new Event { Ma = 66, Label = "Asteroid impact - non-bird dinosaurs vanish" },
            new Event { Ma = 50, Label = "India meets Asia; early whales" },
            new Event { Ma = 3.2f, Label = "'Lucy' (Australopithecus afarensis)" },
            new Event { Ma = 0.3f, Label = "Homo sapiens appears" },
        };
    }
}
