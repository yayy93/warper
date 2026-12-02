using System.Collections.Generic;
using UnityEngine;
using Warper.Rendering;

namespace Warper.Geo
{
    /// <summary>
    /// A globe whose continents move with the plate model. Used for the station hologram, the view of
    /// Earth outside the window, the Temporal Anchor's mini-globe and the simulations.
    /// Markers attached to a plate travel with it - "follow the same crust".
    /// </summary>
    public class GlobeView : MonoBehaviour
    {
        public enum Style { Hologram, Realistic }

        public float Radius { get; private set; }
        public float Ma { get; private set; } = float.NaN;
        public Transform Spin { get; private set; }
        public Style Look { get; private set; }

        readonly Dictionary<string, Transform> plateTf = new Dictionary<string, Transform>();
        readonly List<Belt> belts = new List<Belt>();
        Material landMat;
        LineRenderer trail;
        (double lat, double lon)? trailSite;

        class Belt
        {
            public MountainBelt Def;
            public Mesh Mesh;
            public Vector3[] Base, Radial, Work;
            public float Height = -1;
        }

        static readonly Dictionary<(int, Style, string), Mesh> meshCache = new Dictionary<(int, Style, string), Mesh>();

        public static GlobeView Create(Transform parent, float radius, Style style, int cellDeg = 1, bool withBelts = true, bool withGrid = true, WarpSlot slot = WarpSlot.None)
        {
            var go = new GameObject("Globe");
            go.transform.SetParent(parent, false);
            var g = go.AddComponent<GlobeView>();
            g.Build(radius, style, cellDeg, withBelts, withGrid, slot);
            return g;
        }

        void Build(float radius, Style style, int cellDeg, bool withBelts, bool withGrid, WarpSlot slot)
        {
            Radius = radius; Look = style;
            Spin = new GameObject("Spin").transform;
            Spin.SetParent(transform, false);
            var model = PlateModel.Instance;

            // ocean
            var ok = new MeshKit();
            ok.Ellipsoid(Vector3.zero, Vector3.one * 0.995f, style == Style.Hologram ? new Color(0.05f, 0.25f, 0.45f, 0.5f) : new Color(0.04f, 0.12f, 0.3f), 48, 32);
            var ocean = MeshKit.Spawn("Ocean", ok.Build("Ocean"), style == Style.Hologram ? Materials.Get(MatKind.HoloAlpha, slot) : Materials.Get(MatKind.Prop, slot), Spin, false);
            ocean.transform.localScale = Vector3.one * radius;

            landMat = style == Style.Hologram ? Materials.Instance(MatKind.Holo, slot, Color.white) : Materials.Get(MatKind.Prop, slot);
            if (style == Style.Hologram) { landMat.SetFloat("_Fresnel", 0.25f); landMat.SetFloat("_Scan", 0.35f); }
            foreach (var p in model.Plates)
            {
                var pt = new GameObject(p.Name).transform;
                pt.SetParent(Spin, false);
                pt.localScale = Vector3.one * radius;
                plateTf[p.Id] = pt;
                var mesh = PlateMesh(p, cellDeg, style);
                var r = MeshKit.Spawn("Land", mesh, landMat, pt, false);
                r.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            if (withGrid && style == Style.Hologram) BuildGrid(slot);
            if (withBelts) foreach (var b in MountainBelt.All) BuildBelt(b, slot);
            if (style == Style.Realistic)
            {
                var ak = new MeshKit();
                ak.Ellipsoid(Vector3.zero, Vector3.one * 1.025f, new Color(0.35f, 0.6f, 1f, 0.8f), 40, 24);
                var atm = Materials.Instance(MatKind.Holo, slot, new Color(0.5f, 0.75f, 1f));
                atm.SetFloat("_Fresnel", 1f); atm.SetFloat("_Scan", 0f);
                MeshKit.Spawn("Atmosphere", ak.Build(), atm, Spin, false).transform.localScale = Vector3.one * radius;
            }
            SetTime(0);
        }

        // ------------------------------------------------------------------ meshes

        static Mesh PlateMesh(PlateModel.Plate p, int cellDeg, Style style)
        {
            var key = (cellDeg, style, p.Id);
            if (meshCache.TryGetValue(key, out var cached) && cached != null) return cached;
            int nLat = 180 / cellDeg, nLon = 360 / cellDeg;
            var inside = new bool[nLat, nLon];
            var poly = new PlateModel.Polygon[nLat, nLon];
            for (int i = 0; i < nLat; i++)
                for (int j = 0; j < nLon; j++)
                {
                    double lat = -90 + (i + 0.5) * cellDeg, lon = -180 + (j + 0.5) * cellDeg;
                    var pg = p.Find(Vec3d.FromLatLon(lat, lon));
                    inside[i, j] = pg != null; poly[i, j] = pg;
                }
            var kit = new MeshKit();
            float lift = style == Style.Hologram ? 1.004f : 1.0f;
            for (int i = 0; i < nLat; i++)
                for (int j = 0; j < nLon; j++)
                {
                    if (!inside[i, j]) continue;
                    bool coast = !inside[Mathf.Max(0, i - 1), j] || !inside[Mathf.Min(nLat - 1, i + 1), j] || !inside[i, (j + 1) % nLon] || !inside[i, (j + nLon - 1) % nLon];
                    double lat0 = -90 + i * cellDeg, lon0 = -180 + j * cellDeg;
                    Color c = style == Style.Hologram ? HoloColor(p, coast) : RealColor(lat0 + cellDeg * 0.5, lon0, coast);
                    var a = Vec3d.FromLatLon(lat0, lon0).ToUnity() * lift;
                    var b = Vec3d.FromLatLon(lat0, lon0 + cellDeg).ToUnity() * lift;
                    var cc = Vec3d.FromLatLon(lat0 + cellDeg, lon0 + cellDeg).ToUnity() * lift;
                    var d = Vec3d.FromLatLon(lat0 + cellDeg, lon0).ToUnity() * lift;
                    int s = kit.Add(a, a.normalized, c); kit.Add(b, b.normalized, c); kit.Add(cc, cc.normalized, c); kit.Add(d, d.normalized, c);
                    kit.Tri(s, s + 2, s + 1); kit.Tri(s, s + 3, s + 2);
                }
            var mesh = kit.Build(p.Id);
            mesh.RecalculateBounds();
            meshCache[key] = mesh;
            return mesh;
        }

        static Color HoloColor(PlateModel.Plate p, bool coast)
        {
            var baseC = Color.Lerp(new Color(0.25f, 0.75f, 0.9f), p.Color, 0.35f);
            return coast ? baseC * 1.6f : baseC * 0.55f;
        }

        static Color RealColor(double lat, double lon, bool coast)
        {
            double a = System.Math.Abs(lat);
            float n = Mathf.PerlinNoise((float)lon * 0.08f, (float)lat * 0.08f);
            Color c;
            if (a > 66) c = new Color(0.92f, 0.94f, 0.97f);
            else if (a > 55) c = Color.Lerp(new Color(0.3f, 0.38f, 0.25f), new Color(0.45f, 0.45f, 0.38f), n);
            else if (a > 35) c = Color.Lerp(new Color(0.28f, 0.42f, 0.2f), new Color(0.55f, 0.5f, 0.35f), n);
            else if (a > 15) c = Color.Lerp(new Color(0.78f, 0.66f, 0.45f), new Color(0.5f, 0.48f, 0.3f), n * 0.7f);
            else c = Color.Lerp(new Color(0.15f, 0.35f, 0.12f), new Color(0.3f, 0.42f, 0.2f), n);
            if (coast) c *= 0.9f;
            return c;
        }

        void BuildGrid(WarpSlot slot)
        {
            var kit = new MeshKit();
            var col = new Color(0.2f, 0.5f, 0.7f, 0.25f);
            for (int lat = -60; lat <= 60; lat += 30)
                for (int i = 0; i < 72; i++)
                {
                    var a = Vec3d.FromLatLon(lat, i * 5).ToUnity() * 1.012f;
                    var b = Vec3d.FromLatLon(lat, (i + 1) * 5).ToUnity() * 1.012f;
                    kit.Cylinder(a, b, lat == 0 ? 0.004f : 0.002f, lat == 0 ? 0.004f : 0.002f, lat == 0 ? col * 2f : col, 3, false);
                }
            for (int lon = 0; lon < 360; lon += 30)
                for (int i = 0; i < 36; i++)
                {
                    var a = Vec3d.FromLatLon(-90 + i * 5, lon).ToUnity() * 1.012f;
                    var b = Vec3d.FromLatLon(-90 + (i + 1) * 5, lon).ToUnity() * 1.012f;
                    kit.Cylinder(a, b, 0.002f, 0.002f, col, 3, false);
                }
            // the grid is paleo-lat/lon: it stays fixed while the plates move beneath it
            MeshKit.Spawn("Graticule", kit.Build(), Materials.Get(MatKind.Holo, slot), Spin, false).transform.localScale = Vector3.one * Radius;
        }

        void BuildBelt(MountainBelt def, WarpSlot slot)
        {
            if (!plateTf.TryGetValue(def.PlateId, out var parent)) return;
            var kit = new MeshKit();
            var baseList = new List<Vector3>(); var radial = new List<Vector3>();
            var col = Look == Style.Hologram ? new Color(1f, 0.85f, 0.5f) : new Color(0.5f, 0.45f, 0.4f);
            for (int s = 0; s < def.Path.Length - 1; s++)
            {
                var a = Vec3d.FromLatLon(def.Path[s].x, def.Path[s].y);
                var b = Vec3d.FromLatLon(def.Path[s + 1].x, def.Path[s + 1].y);
                int steps = Mathf.Max(1, Mathf.RoundToInt((float)(System.Math.Acos(System.Math.Min(1, Vec3d.Dot(a, b))) * 180 / System.Math.PI) / 1.6f));
                for (int k = 0; k < steps; k++)
                {
                    var p = (a * (1 - k / (double)steps) + b * (k / (double)steps)).Normalized.ToUnity();
                    var t1 = Vector3.Cross(p, Vector3.up).normalized; if (t1.sqrMagnitude < 0.1f) t1 = Vector3.right;
                    var t2 = Vector3.Cross(p, t1);
                    float w = 0.012f;
                    int tip = kit.Add(p * 1.004f, p, col * 1.5f);
                    baseList.Add(p * 1.004f); radial.Add(p);
                    for (int i = 0; i < 4; i++)
                    {
                        float ang = i * Mathf.PI * 0.5f + 0.4f;
                        var q = p * 1.004f + (t1 * Mathf.Cos(ang) + t2 * Mathf.Sin(ang)) * w;
                        kit.Add(q, q.normalized, col * 0.6f);
                        baseList.Add(q); radial.Add(Vector3.zero);
                    }
                    for (int i = 0; i < 4; i++) kit.Tri(tip, tip + 1 + i, tip + 1 + (i + 1) % 4);
                }
            }
            var mesh = kit.Build("Belt " + def.Name);
            mesh.MarkDynamic();
            var go = MeshKit.Spawn("Belt " + def.Name, mesh, Materials.Get(Look == Style.Hologram ? MatKind.Holo : MatKind.Prop, slot), parent, false);
            belts.Add(new Belt { Def = def, Mesh = mesh, Base = baseList.ToArray(), Radial = radial.ToArray(), Work = baseList.ToArray() });
        }

        // ------------------------------------------------------------------ time

        public void SetTime(float ma)
        {
            if (Mathf.Abs(ma - Ma) < 0.0001f) return;
            Ma = ma;
            var model = PlateModel.Instance;
            foreach (var p in model.Plates)
                if (plateTf.TryGetValue(p.Id, out var t)) t.localRotation = p.Absolute(ma).ToUnity();
            foreach (var b in belts)
            {
                float h = b.Def.HeightAt(ma);
                if (Mathf.Abs(h - b.Height) < 0.01f) continue;
                b.Height = h;
                for (int i = 0; i < b.Base.Length; i++) b.Work[i] = b.Base[i] + b.Radial[i] * (0.045f * h);
                b.Mesh.vertices = b.Work;
                b.Mesh.RecalculateBounds();
            }
            if (landMat != null && Look == Style.Hologram)
            {
                // reconstructions get less certain further from the present: show it as flicker
                float u = ma >= 0 ? Mathf.Clamp01(ma / 300f) * 0.35f : Mathf.Clamp01(-ma / 250f) * 0.7f;
                landMat.SetFloat("_Flicker", u);
            }
            if (trailSite.HasValue && trailDot) trailDot.localPosition = LocalPoint(trailSite.Value.lat, trailSite.Value.lon, ma) * 1.03f;
        }

        /// <summary>Position (in Spin-local space, radius applied) of a modern location at time ma.</summary>
        public Vector3 LocalPoint(double lat, double lon, float ma)
        {
            var model = PlateModel.Instance;
            var plate = model.PlateAtModern(lat, lon, out _);
            var v = Vec3d.FromLatLon(lat, lon);
            if (plate != null) v = plate.Absolute(ma).Rotate(v);
            return v.ToUnity() * Radius;
        }

        /// <summary>Adds a marker that rides on whichever plate holds this modern location.</summary>
        public Transform AddMarker(double lat, double lon, Color color, float size, string name = "Marker", WarpSlot slot = WarpSlot.None)
        {
            var plate = PlateModel.Instance.PlateAtModern(lat, lon, out _);
            var parent = plate != null ? plateTf[plate.Id] : Spin;
            var m = new GameObject(name).transform;
            m.SetParent(parent, false);
            var v = Vec3d.FromLatLon(lat, lon).ToUnity();
            m.localPosition = v * 1.01f * (plate != null ? 1f : Radius);
            m.localRotation = Quaternion.FromToRotation(Vector3.up, v);
            m.localScale = Vector3.one * size / (plate != null ? Radius : 1f);
            var k = new MeshKit();
            k.Cylinder(Vector3.zero, new Vector3(0, 1.4f, 0), 0.12f, 0.08f, color, 6, false);
            k.Ellipsoid(new Vector3(0, 1.6f, 0), Vector3.one * 0.35f, color, 10, 6);
            MeshKit.Spawn("Pin", k.Build(), Materials.Get(MatKind.Holo, slot), m, false);
            return m;
        }

        Transform trailDot, todayDot;

        /// <summary>Draws the path a piece of crust takes through time, plus where it is today.</summary>
        public void ShowTrail(double lat, double lon, Color color, float fromMa = 300f, float toMa = 0f)
        {
            trailSite = (lat, lon);
            if (trail == null)
            {
                trail = new GameObject("Crust trail").AddComponent<LineRenderer>();
                trail.transform.SetParent(Spin, false);
                trail.useWorldSpace = false;
                trail.sharedMaterial = Materials.Get(MatKind.Holo);
                trail.widthMultiplier = Radius * 0.012f;
                var dk = new MeshKit(); dk.Ellipsoid(Vector3.zero, Vector3.one, Color.white, 10, 6);
                var mesh = dk.Build();
                trailDot = MeshKit.Spawn("Now dot", mesh, Materials.Get(MatKind.Holo), Spin, false).transform;
                todayDot = MeshKit.Spawn("Today dot", mesh, Materials.Get(MatKind.Holo), Spin, false).transform;
            }
            trail.gameObject.SetActive(true); trailDot.gameObject.SetActive(true); todayDot.gameObject.SetActive(true);
            var pts = new List<Vector3>();
            for (float t = fromMa; t >= toMa - 0.01f; t -= 4f) pts.Add(LocalPoint(lat, lon, t) * 1.025f);
            trail.positionCount = pts.Count;
            trail.SetPositions(pts.ToArray());
            trail.startColor = new Color(color.r, color.g, color.b, 0.15f);
            trail.endColor = color;
            trailDot.localScale = Vector3.one * Radius * 0.035f;
            todayDot.localScale = Vector3.one * Radius * 0.02f;
            todayDot.localPosition = LocalPoint(lat, lon, 0) * 1.03f;
            trailDot.localPosition = LocalPoint(lat, lon, Ma) * 1.03f;
        }

        public void HideTrail()
        {
            trailSite = null;
            if (trail) { trail.gameObject.SetActive(false); trailDot.gameObject.SetActive(false); todayDot.gameObject.SetActive(false); }
        }
    }
}
