using System.Collections.Generic;
using UnityEngine;
using Warper.Data;
using Warper.Rendering;

namespace Warper.World
{
    /// <summary>
    /// Procedural plants for each era. Shapes follow the fossil record where it is known
    /// (e.g. Lepidodendron's diamond leaf-scar bark and forked crown, Calamites' jointed stems),
    /// colours are informed guesses. Vertex alpha = wind sway weight.
    /// </summary>
    public static class PlantFactory
    {
        public static bool IsTall(PlantKind k) => k switch
        {
            PlantKind.Lepidodendron or PlantKind.Sigillaria or PlantKind.Cordaites or PlantKind.Conifer or PlantKind.Araucaria or
            PlantKind.Ginkgo or PlantKind.Palm or PlantKind.Broadleaf or PlantKind.Acacia or PlantKind.Oak or PlantKind.Dicroidium or PlantKind.Calamites => true,
            _ => false
        };

        public static float Clearance(PlantKind k) => IsTall(k) ? 3.5f : 1.2f;

        static Color Sway(Color c, float a) { c.a = a; return c; }

        public static MeshKit Build(PlantKind kind, int seed)
        {
            var kit = new MeshKit();
            var r = new System.Random(seed);
            float R() => (float)r.NextDouble();
            switch (kind)
            {
                case PlantKind.Lepidodendron: Lepidodendron(kit, r); break;
                case PlantKind.Sigillaria: Sigillaria(kit, r); break;
                case PlantKind.Calamites: Calamites(kit, r, 7f + R() * 6f, new Color(0.35f, 0.42f, 0.2f), true); break;
                case PlantKind.Horsetail: for (int i = 0; i < 7; i++) { kit.Push(new Vector3(R() - 0.5f, 0, R() - 0.5f) * 0.8f, Quaternion.Euler(R() * 8, R() * 360, 0)); Calamites(kit, r, 0.5f + R() * 0.7f, new Color(0.4f, 0.55f, 0.25f), false); kit.Pop(); } break;
                case PlantKind.TreeFern: TreeFern(kit, r, 3f + R() * 3f, new Color(0.25f, 0.45f, 0.18f)); break;
                case PlantKind.SeedFern: Rosette(kit, r, 0.4f, 9, 2.2f, new Color(0.3f, 0.45f, 0.2f), 0.5f); break;
                case PlantKind.GroundFern: Rosette(kit, r, 0f, 7, 0.9f, new Color(0.28f, 0.5f, 0.2f), 0.6f); break;
                case PlantKind.Cordaites: Cordaites(kit, r); break;
                case PlantKind.Dicroidium: Dicroidium(kit, r); break;
                case PlantKind.Conifer: Conifer(kit, r, 9f + R() * 8f, new Color(0.18f, 0.3f, 0.16f)); break;
                case PlantKind.Araucaria: Araucaria(kit, r); break;
                case PlantKind.Cycad: Cycad(kit, r); break;
                case PlantKind.Ginkgo: Broad(kit, r, 8f + R() * 5f, new Color(0.4f, 0.55f, 0.22f), new Color(0.38f, 0.3f, 0.22f), 0.8f, 3); break;
                case PlantKind.Palm: Palm(kit, r, 7f + R() * 6f, false); break;
                case PlantKind.Nypa: Palm(kit, r, 0.3f, true); break;
                case PlantKind.Broadleaf: Broad(kit, r, 10f + R() * 8f, new Color(0.2f, 0.4f, 0.15f), new Color(0.35f, 0.28f, 0.2f), 1.2f, 4); break;
                case PlantKind.Oak: Broad(kit, r, 9f + R() * 6f, new Color(0.25f, 0.42f, 0.16f), new Color(0.3f, 0.25f, 0.2f), 1.4f, 5); break;
                case PlantKind.Acacia: Acacia(kit, r); break;
                case PlantKind.Shrub: Bush(kit, r, 0.9f + R() * 0.8f, new Color(0.3f, 0.4f, 0.18f)); break;
                case PlantKind.Thornbush: Bush(kit, r, 0.8f + R() * 0.7f, new Color(0.42f, 0.4f, 0.22f)); break;
                case PlantKind.Sagebrush: Bush(kit, r, 0.5f + R() * 0.4f, new Color(0.55f, 0.58f, 0.48f)); break;
                case PlantKind.GrassTuft: kit.Blades(Vector3.zero, 9, 0.5f + R() * 0.5f, 0.025f, new Color(0.45f, 0.42f, 0.2f), new Color(0.78f, 0.7f, 0.4f), r); break;
                case PlantKind.CropRow: kit.Blades(Vector3.zero, 6, 1.6f + R() * 0.4f, 0.04f, new Color(0.25f, 0.4f, 0.15f), new Color(0.45f, 0.6f, 0.25f), r, 0.2f); break;
                case PlantKind.Reeds: kit.Blades(Vector3.zero, 12, 1.6f + R() * 0.8f, 0.02f, new Color(0.3f, 0.4f, 0.2f), new Color(0.55f, 0.55f, 0.3f), r, 0.15f); break;
                case PlantKind.Cactus: Cactus(kit, r); break;
                case PlantKind.Lichen: kit.Rock(new Vector3(0, 0.1f, 0), new Vector3(0.8f, 0.3f, 0.7f), new Color(0.5f, 0.52f, 0.45f, 0f), seed, 0.35f); break;
            }
            return kit;
        }

        // ------------------------------------------------------------------ Carboniferous

        static void Lepidodendron(MeshKit kit, System.Random r)
        {
            float h = 18f + (float)r.NextDouble() * 12f;
            var bark = new Color(0.32f, 0.33f, 0.24f);
            // diamond-shaped leaf cushions: checker pattern in vertex colours
            kit.Paint = (p, c) => c.a < 0.01f && Mathf.Repeat(Mathf.Floor(p.y * 3f) + Mathf.Floor(Mathf.Atan2(p.z, p.x) * 4f), 2f) < 1f ? new Color(c.r * 0.8f, c.g * 0.85f, c.b * 0.75f, c.a) : c;
            var pts = new List<Vector3>(); var rr = new List<float>();
            float lean = ((float)r.NextDouble() - 0.5f) * 0.6f;
            for (int i = 0; i <= 8; i++)
            {
                float t = i / 8f;
                pts.Add(new Vector3(lean * t * t, h * t, 0));
                rr.Add(Mathf.Lerp(0.6f, 0.28f, t) * (i == 0 ? 1.35f : 1f));
            }
            kit.Tube(pts, rr, Sway(bark, 0), Sway(bark, 0.05f), 10, false);
            kit.Paint = null;
            // stigmarian root flare
            for (int i = 0; i < 5; i++)
            {
                float a = i / 5f * Mathf.PI * 2f;
                kit.Cylinder(new Vector3(0, 0.4f, 0), new Vector3(Mathf.Cos(a) * 1.4f, -0.2f, Mathf.Sin(a) * 1.4f), 0.28f, 0.1f, Sway(bark * 0.9f, 0), 5, false);
            }
            Dichotomous(kit, r, pts[8], Vector3.up, 4.2f, 0.26f, 3, bark, new Color(0.25f, 0.4f, 0.15f));
        }

        static void Dichotomous(MeshKit kit, System.Random r, Vector3 origin, Vector3 dir, float len, float rad, int depth, Color bark, Color leaf)
        {
            var end = origin + dir * len;
            kit.Cylinder(origin, end, rad, rad * 0.75f, Sway(bark, 0.2f), 6, false);
            if (depth == 0)
            {
                // tufts of long grass-like leaves
                for (int i = 0; i < 9; i++)
                {
                    var d = (dir + Random3(r) * 0.9f).normalized;
                    var side = Vector3.Cross(d, Vector3.up).normalized * 0.2f;
                    var tip = end + d * 2f + Vector3.down * 0.4f;
                    kit.DoubleQuad(end - side, end + side, tip + side * 0.2f, tip - side * 0.2f, Sway(leaf, 0.6f), Sway(leaf * 1.2f, 1f));
                }
                return;
            }
            float spread = 32f + (float)r.NextDouble() * 12f;
            var axis = Vector3.Cross(dir, Random3(r)).normalized;
            if (axis.sqrMagnitude < 0.01f) axis = Vector3.right;
            Dichotomous(kit, r, end, Quaternion.AngleAxis(spread, axis) * dir, len * 0.72f, rad * 0.7f, depth - 1, bark, leaf);
            Dichotomous(kit, r, end, Quaternion.AngleAxis(-spread, axis) * dir, len * 0.72f, rad * 0.7f, depth - 1, bark, leaf);
        }

        static Vector3 Random3(System.Random r) => new Vector3((float)r.NextDouble() - 0.5f, (float)r.NextDouble() - 0.5f, (float)r.NextDouble() - 0.5f) * 2f;

        static void Sigillaria(MeshKit kit, System.Random r)
        {
            float h = 12f + (float)r.NextDouble() * 10f;
            var bark = new Color(0.36f, 0.34f, 0.24f);
            kit.Paint = (p, c) => c.a < 0.01f && Mathf.Repeat(Mathf.Atan2(p.z, p.x) * 6f, 1f) < 0.25f ? new Color(c.r * 0.75f, c.g * 0.75f, c.b * 0.7f, c.a) : c; // vertical ribs
            kit.Cylinder(Vector3.zero, new Vector3(0, h, 0), 0.55f, 0.35f, Sway(bark, 0), 10, false);
            kit.Paint = null;
            int forks = r.NextDouble() < 0.5 ? 1 : 2;
            var leaf = new Color(0.3f, 0.45f, 0.18f);
            for (int f = 0; f < forks; f++)
            {
                var top = new Vector3(0, h, 0);
                if (forks == 2) { var d = new Vector3(f == 0 ? 1 : -1, 1.4f, 0).normalized; var e = top + d * 2.5f; kit.Cylinder(top, e, 0.33f, 0.28f, Sway(bark, 0.1f), 7, false); top = e; }
                for (int i = 0; i < 26; i++)
                {
                    float a = i / 26f * Mathf.PI * 2f, el = (float)r.NextDouble() * 1.2f - 0.2f;
                    var d = new Vector3(Mathf.Cos(a), el, Mathf.Sin(a)).normalized;
                    var s = Vector3.Cross(d, Vector3.up).normalized * 0.1f;
                    var tip = top + d * 2.2f + Vector3.down * 0.5f;
                    kit.DoubleQuad(top - s, top + s, tip + s * 0.2f, tip - s * 0.2f, Sway(leaf, 0.5f), Sway(leaf * 1.15f, 1f));
                }
            }
        }

        static void Calamites(MeshKit kit, System.Random r, float h, Color stem, bool whorls)
        {
            int nodes = Mathf.Max(3, Mathf.RoundToInt(h / (whorls ? 1.3f : 0.15f)));
            float rad = whorls ? 0.18f : 0.012f;
            for (int i = 0; i < nodes; i++)
            {
                float y0 = h * i / nodes, y1 = h * (i + 1) / nodes;
                var c = (i % 2 == 0) ? stem : stem * 0.85f;
                kit.Cylinder(new Vector3(0, y0, 0), new Vector3(0, y1, 0), rad * Mathf.Lerp(1f, 0.5f, i / (float)nodes), rad * Mathf.Lerp(1f, 0.5f, (i + 1f) / nodes), Sway(c, i / (float)nodes * 0.6f), 6, false);
                if (whorls && i > nodes / 3)
                {
                    int n = 7;
                    float len = Mathf.Lerp(1.4f, 0.5f, i / (float)nodes);
                    for (int k = 0; k < n; k++)
                    {
                        float a = (k + i * 0.5f) / n * Mathf.PI * 2f;
                        var d = new Vector3(Mathf.Cos(a), 0.35f, Mathf.Sin(a)).normalized;
                        var o = new Vector3(0, y1, 0);
                        kit.Cylinder(o, o + d * len, 0.025f, 0.01f, Sway(stem * 1.2f, 0.9f), 3, false);
                    }
                }
                else if (!whorls && i % 3 == 0)
                {
                    // dark node sheaths on modern horsetails
                    kit.Cylinder(new Vector3(0, y1 - 0.01f, 0), new Vector3(0, y1 + 0.015f, 0), rad * 1.3f, rad * 1.3f, Sway(new Color(0.15f, 0.15f, 0.1f), 0.5f), 5, false);
                }
            }
        }

        static void TreeFern(MeshKit kit, System.Random r, float h, Color leaf)
        {
            var bark = new Color(0.3f, 0.24f, 0.18f);
            kit.Cylinder(Vector3.zero, new Vector3(0, h, 0), 0.32f, 0.22f, Sway(bark, 0), 8, false);
            var top = new Vector3(0, h, 0);
            int n = 10 + r.Next(5);
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f + (float)r.NextDouble() * 0.3f;
                var d = new Vector3(Mathf.Cos(a), 0.45f, Mathf.Sin(a));
                kit.Frond(top, d, Vector3.up, 2.6f + (float)r.NextDouble(), 0.5f, 16, bark, leaf, 0.55f);
            }
        }

        static void Rosette(MeshKit kit, System.Random r, float stemH, int n, float len, Color leaf, float droop)
        {
            var o = new Vector3(0, stemH, 0);
            if (stemH > 0.05f) kit.Cylinder(Vector3.zero, o, 0.1f, 0.08f, Sway(new Color(0.3f, 0.25f, 0.18f), 0), 5, false);
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f + (float)r.NextDouble() * 0.4f;
                var d = new Vector3(Mathf.Cos(a), 0.9f + (float)r.NextDouble() * 0.5f, Mathf.Sin(a));
                kit.Frond(o, d, Vector3.up, len * (0.7f + 0.3f * (float)r.NextDouble()), len * 0.22f, 12, leaf * 0.8f, leaf, droop);
            }
        }

        static void Cordaites(MeshKit kit, System.Random r)
        {
            float h = 15f + (float)r.NextDouble() * 10f;
            var bark = new Color(0.33f, 0.27f, 0.2f);
            kit.Cylinder(Vector3.zero, new Vector3(0, h, 0), 0.45f, 0.2f, Sway(bark, 0), 8, false);
            var leaf = new Color(0.22f, 0.38f, 0.16f);
            for (int b = 0; b < 7; b++)
            {
                float y = h * (0.7f + 0.3f * (float)r.NextDouble());
                float a = (float)r.NextDouble() * Mathf.PI * 2f;
                var o = new Vector3(0, y, 0);
                var end = o + new Vector3(Mathf.Cos(a), 0.5f, Mathf.Sin(a)) * 3f;
                kit.Cylinder(o, end, 0.12f, 0.06f, Sway(bark, 0.3f), 5, false);
                for (int i = 0; i < 8; i++)
                {
                    var d = (new Vector3(Mathf.Cos(a), 0.6f, Mathf.Sin(a)) + Random3(r) * 0.7f).normalized;
                    var s = Vector3.Cross(d, Vector3.up).normalized * 0.15f;
                    var tip = end + d * 1.4f;
                    kit.DoubleQuad(end - s, end + s, tip + s * 0.5f, tip - s * 0.5f, Sway(leaf, 0.7f), Sway(leaf * 1.2f, 1f)); // strap leaves
                }
            }
        }

        // ------------------------------------------------------------------ Mesozoic

        static void Dicroidium(MeshKit kit, System.Random r)
        {
            float h = 4f + (float)r.NextDouble() * 5f;
            var bark = new Color(0.35f, 0.28f, 0.2f);
            kit.Cylinder(Vector3.zero, new Vector3(0, h * 0.6f, 0), 0.22f, 0.14f, Sway(bark, 0), 7, false);
            var leaf = new Color(0.35f, 0.47f, 0.2f);
            for (int b = 0; b < 9; b++)
            {
                float a = b / 9f * Mathf.PI * 2f;
                var o = new Vector3(0, h * (0.4f + 0.2f * (float)r.NextDouble()), 0);
                var d = new Vector3(Mathf.Cos(a), 0.9f, Mathf.Sin(a)).normalized;
                var mid = o + d * h * 0.35f;
                kit.Cylinder(o, mid, 0.08f, 0.05f, Sway(bark, 0.3f), 4, false);
                // the characteristic forked frond
                kit.Frond(mid, Quaternion.AngleAxis(20, Vector3.up) * d, Vector3.up, 1.6f, 0.3f, 12, bark, leaf, 0.3f);
                kit.Frond(mid, Quaternion.AngleAxis(-20, Vector3.up) * d, Vector3.up, 1.6f, 0.3f, 12, bark, leaf, 0.3f);
            }
        }

        static void Conifer(MeshKit kit, System.Random r, float h, Color leaf)
        {
            var bark = new Color(0.35f, 0.25f, 0.18f);
            kit.Cylinder(Vector3.zero, new Vector3(0, h, 0), 0.35f, 0.08f, Sway(bark, 0), 7, false);
            int tiers = 6;
            for (int i = 0; i < tiers; i++)
            {
                float t = i / (float)tiers;
                float y = Mathf.Lerp(h * 0.3f, h * 0.95f, t);
                float rad = Mathf.Lerp(2.6f, 0.6f, t) * (0.8f + 0.4f * (float)r.NextDouble());
                kit.Cone(new Vector3(0, y - 1.2f, 0), new Vector3(0, y + 1.3f, 0), rad, Sway(leaf * 0.85f, 0.3f + t * 0.5f), Sway(leaf * 1.1f, 0.5f + t * 0.5f), 7);
            }
        }

        static void Araucaria(MeshKit kit, System.Random r)
        {
            float h = 20f + (float)r.NextDouble() * 15f;
            var bark = new Color(0.4f, 0.3f, 0.22f);
            var leaf = new Color(0.16f, 0.3f, 0.15f);
            kit.Cylinder(Vector3.zero, new Vector3(0, h, 0), 0.6f, 0.2f, Sway(bark, 0), 8, false);
            // tall bare trunk, crown of whorled branches only near the top (umbrella form)
            for (int w = 0; w < 5; w++)
            {
                float y = h * (0.72f + w * 0.06f);
                float len = Mathf.Lerp(5.5f, 2f, w / 4f);
                for (int i = 0; i < 6; i++)
                {
                    float a = (i + w * 0.5f) / 6f * Mathf.PI * 2f;
                    var o = new Vector3(0, y, 0);
                    var end = o + new Vector3(Mathf.Cos(a) * len, len * 0.15f, Mathf.Sin(a) * len);
                    kit.Cylinder(o, end, 0.12f, 0.05f, Sway(bark, 0.2f), 4, false);
                    kit.Ellipsoid((o + end) * 0.5f + Vector3.up * 0.3f, new Vector3(len * 0.35f, 0.5f, len * 0.35f), Sway(leaf, 0.6f), 7, 4);
                }
            }
            kit.Ellipsoid(new Vector3(0, h + 0.5f, 0), new Vector3(1.6f, 1.2f, 1.6f), Sway(leaf * 1.1f, 0.7f), 7, 5);
        }

        static void Cycad(MeshKit kit, System.Random r)
        {
            float h = 0.6f + (float)r.NextDouble() * 1.4f;
            var bark = new Color(0.42f, 0.33f, 0.22f);
            kit.Paint = (p, c) => c.a < 0.01f && Mathf.Repeat(p.y * 8f, 1f) < 0.3f ? c * 0.8f : c;
            kit.Cylinder(Vector3.zero, new Vector3(0, h, 0), 0.35f, 0.3f, Sway(bark, 0), 8, false);
            kit.Paint = null;
            var leaf = new Color(0.2f, 0.4f, 0.14f);
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * Mathf.PI * 2f;
                kit.Frond(new Vector3(0, h, 0), new Vector3(Mathf.Cos(a), 0.8f, Mathf.Sin(a)), Vector3.up, 1.6f, 0.28f, 14, bark, leaf, 0.35f, 0.6f);
            }
            kit.Ellipsoid(new Vector3(0, h + 0.2f, 0), new Vector3(0.18f, 0.35f, 0.18f), Sway(new Color(0.6f, 0.45f, 0.2f), 0), 6, 4); // cone
        }

        // ------------------------------------------------------------------ Cenozoic & modern

        static void Palm(MeshKit kit, System.Random r, float h, bool nypa)
        {
            var bark = new Color(0.45f, 0.38f, 0.28f);
            var leaf = new Color(0.25f, 0.45f, 0.18f);
            var top = new Vector3(0, h, 0);
            if (!nypa)
            {
                var pts = new List<Vector3>(); var rr = new List<float>();
                float bend = ((float)r.NextDouble() - 0.5f) * 2.5f;
                for (int i = 0; i <= 6; i++) { float t = i / 6f; pts.Add(new Vector3(bend * t * t, h * t, 0)); rr.Add(Mathf.Lerp(0.3f, 0.2f, t)); }
                kit.Tube(pts, rr, Sway(bark, 0), Sway(bark, 0.1f), 7, false);
                top = pts[6];
            }
            int n = nypa ? 9 : 11;
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Cos(a), nypa ? 1.6f : 0.3f, Mathf.Sin(a));
                kit.Frond(top, d, Vector3.up, nypa ? 3.5f : 4f, 0.7f, 18, bark, leaf, nypa ? 0.25f : 0.6f);
            }
        }

        static void Broad(MeshKit kit, System.Random r, float h, Color leaf, Color bark, float girth, int blobs)
        {
            kit.Cylinder(Vector3.zero, new Vector3(0, h * 0.55f, 0), 0.3f * girth, 0.2f * girth, Sway(bark, 0), 7, false);
            for (int b = 0; b < 3; b++)
            {
                float a = (float)r.NextDouble() * Mathf.PI * 2f;
                var o = new Vector3(0, h * 0.45f, 0);
                kit.Cylinder(o, o + new Vector3(Mathf.Cos(a) * h * 0.2f, h * 0.25f, Mathf.Sin(a) * h * 0.2f), 0.15f * girth, 0.07f, Sway(bark, 0.2f), 5, false);
            }
            for (int i = 0; i < blobs; i++)
            {
                var c = new Vector3(((float)r.NextDouble() - 0.5f) * h * 0.35f, h * (0.62f + 0.25f * (float)r.NextDouble()), ((float)r.NextDouble() - 0.5f) * h * 0.35f);
                float s = h * (0.22f + 0.12f * (float)r.NextDouble());
                var col = leaf * (0.85f + 0.3f * (float)r.NextDouble());
                // flat-shaded noisy blob keeps the canopy readable at low poly counts
                var ico = MeshKit.Icosphere(1);
                for (int t = 0; t < ico.tris.Count; t += 3)
                {
                    Vector3 P(int k) { var v = ico.verts[ico.tris[t + k]]; float n = 0.8f + 0.35f * Mathf.PerlinNoise(v.x * 3 + i, v.z * 3 + v.y); return c + new Vector3(v.x * s * n, v.y * s * 0.7f * n, v.z * s * n); }
                    kit.FlatTri(P(0), P(1), P(2), Sway(col, 0.6f));
                }
            }
        }

        static void Acacia(MeshKit kit, System.Random r)
        {
            float h = 4.5f + (float)r.NextDouble() * 3f;
            var bark = new Color(0.35f, 0.3f, 0.25f);
            var leaf = new Color(0.33f, 0.42f, 0.18f);
            var fork = new Vector3(0, h * 0.4f, 0);
            kit.Cylinder(Vector3.zero, fork, 0.25f, 0.2f, Sway(bark, 0), 6, false);
            for (int i = 0; i < 3; i++)
            {
                float a = i / 3f * Mathf.PI * 2f + (float)r.NextDouble();
                var end = fork + new Vector3(Mathf.Cos(a) * h * 0.35f, h * 0.5f, Mathf.Sin(a) * h * 0.35f);
                kit.Cylinder(fork, end, 0.15f, 0.08f, Sway(bark, 0.2f), 5, false);
                kit.Ellipsoid(end + Vector3.up * 0.3f, new Vector3(h * 0.35f, 0.45f, h * 0.35f), Sway(leaf, 0.5f), 9, 4);
            }
        }

        static void Bush(MeshKit kit, System.Random r, float s, Color leaf)
        {
            for (int i = 0; i < 3; i++)
            {
                var c = new Vector3(((float)r.NextDouble() - 0.5f) * s, s * 0.45f, ((float)r.NextDouble() - 0.5f) * s);
                kit.Ellipsoid(c, new Vector3(s * 0.6f, s * 0.45f, s * 0.6f), Sway(leaf * (0.85f + 0.3f * (float)r.NextDouble()), 0.35f), 7, 5);
            }
        }

        static void Cactus(MeshKit kit, System.Random r)
        {
            var col = new Color(0.3f, 0.42f, 0.25f);
            float h = 2.5f + (float)r.NextDouble() * 3f;
            kit.Cylinder(Vector3.zero, new Vector3(0, h, 0), 0.25f, 0.22f, Sway(col, 0), 8, true);
            for (int i = 0; i < 2 + r.Next(2); i++)
            {
                float a = (float)r.NextDouble() * Mathf.PI * 2f, y = h * (0.3f + 0.3f * (float)r.NextDouble());
                var o = new Vector3(0, y, 0);
                var elbow = o + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.7f;
                kit.Cylinder(o, elbow, 0.16f, 0.16f, Sway(col, 0), 6, false);
                kit.Cylinder(elbow, elbow + Vector3.up * h * 0.4f, 0.16f, 0.14f, Sway(col, 0), 6, true);
            }
        }
    }
}
