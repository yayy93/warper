using UnityEngine;
using Warper.Data;
using Warper.Rendering;

namespace Warper.World
{
    /// <summary>
    /// Analytic height field for one era layer. The same function drives the mesh, creature
    /// footing, teleport targets and the Temporal Anchor's safe-ground check.
    /// The anchor sits at the origin; ground there is always dry and gently flattened.
    /// </summary>
    public class TerrainField
    {
        public const float PlayRadius = 112f;
        public const float NearHalf = 120f;
        public const float FarHalf = 640f;

        public readonly LayerDef Def;
        readonly float ox, oz, ox2, oz2;
        public readonly float SpawnHeight;

        public TerrainField(LayerDef def, int seed)
        {
            Def = def;
            var r = new System.Random(seed);
            ox = (float)r.NextDouble() * 1000f; oz = (float)r.NextDouble() * 1000f;
            ox2 = (float)r.NextDouble() * 1000f; oz2 = (float)r.NextDouble() * 1000f;
            SpawnHeight = Mathf.Max(def.WaterLevel + 0.6f, Raw(0, 0));
        }

        public float WaterLevel => Def.WaterLevel;

        float Fbm(float x, float z, float freq, int oct = 4)
        {
            float a = 1, s = 0, n = 0;
            for (int i = 0; i < oct; i++)
            {
                s += (Mathf.PerlinNoise(x * freq + ox + i * 17.3f, z * freq + oz - i * 9.1f) * 2f - 1f) * a;
                n += a; a *= 0.5f; freq *= 2.03f;
            }
            return s / n;
        }

        float Ridged(float x, float z, float freq)
        {
            float v = 1f - Mathf.Abs(Mathf.PerlinNoise(x * freq + ox2, z * freq + oz2) * 2f - 1f);
            return v * v;
        }

        float River(float x, float z, float offset, float width, float depth)
        {
            float center = offset + Mathf.Sin(x / 27f) * 11f + Mathf.Sin(x / 61f + 1.3f) * 18f;
            float d = Mathf.Abs(z - center);
            return -depth * (1f - Mathf.SmoothStep(0, 1, d / width));
        }

        /// <summary>Distant scenery: mountains, escarpments or ice domes that shape the horizon.</summary>
        float Horizon(float x, float z)
        {
            float r = Mathf.Sqrt(x * x + z * z);
            float far = Mathf.SmoothStep(0, 1, (r - 150f) / 350f);
            if (far <= 0) return 0;
            float ang = Mathf.Atan2(z, x);
            switch (Def.Terrain)
            {
                case TerrainStyle.Swamp:        // Central Pangean Mountains rising to the east
                    return far * Mathf.Max(0, Mathf.Cos(ang)) * (70f + 90f * Ridged(x, z, 0.004f));
                case TerrainStyle.LakeSavanna:  // rift-valley escarpment
                case TerrainStyle.AridPlain:
                    return far * Mathf.SmoothStep(0, 1, (x - 150f) / 200f) * (160f + 60f * Fbm(x, z, 0.004f));
                case TerrainStyle.DryHills:
                case TerrainStyle.Badlands:
                    return far * (40f + 50f * Ridged(x, z, 0.005f));
                case TerrainStyle.Glacial:
                    return far * (25f + 20f * Fbm(x, z, 0.003f));
                case TerrainStyle.Shoal:
                case TerrainStyle.Coast:
                    return 0;
                default:
                    return far * (18f + 30f * Ridged(x, z, 0.006f));
            }
        }

        float Raw(float x, float z)
        {
            float rel = Def.Relief;
            float h;
            switch (Def.Terrain)
            {
                case TerrainStyle.Swamp:
                    h = 0.35f + 0.9f * Fbm(x, z, 0.018f) + 0.3f * Fbm(x, z, 0.09f, 2);
                    break;
                case TerrainStyle.Floodplain:
                    h = 1.6f + 2.2f * Fbm(x, z, 0.012f) * rel + River(x, z, 34f, 9f, 3.2f);
                    break;
                case TerrainStyle.RiverForest:
                    h = 1.8f + 3.5f * Fbm(x, z, 0.011f) * rel + River(x, z, -38f, 10f, 3.5f);
                    break;
                case TerrainStyle.Coast:
                    h = 1.6f + 2.5f * Fbm(x, z, 0.014f) * rel - Mathf.SmoothStep(0, 1, (x - 15f) / 55f) * 6f + River(z, x, -30f, 6f, 2.5f) * Mathf.Clamp01((20f - x) / 30f);
                    break;
                case TerrainStyle.LakeSavanna:
                    h = 1.4f + 2.2f * Fbm(x, z, 0.01f) * rel - Mathf.SmoothStep(0, 1, (-z - 30f) / 50f) * 5f;
                    break;
                case TerrainStyle.Farmland:
                    h = 2f + 0.8f * Fbm(x, z, 0.01f) + River(z, x, 42f, 4f, 1.6f);
                    break;
                case TerrainStyle.Badlands:
                {
                    float b = 3f * Fbm(x, z, 0.012f) + 7f * Ridged(x, z, 0.02f) * rel;
                    h = Mathf.Floor(b / 1.4f) * 1.4f + Mathf.SmoothStep(0, 1, (b % 1.4f) / 1.4f) * 1.4f; // terraces
                    break;
                }
                case TerrainStyle.DryHills:
                    h = 3f + 6f * Fbm(x, z, 0.01f) * rel + 2f * Ridged(x, z, 0.03f);
                    break;
                case TerrainStyle.AridPlain:
                    h = 1.5f + 1.5f * Fbm(x, z, 0.012f) - 2.2f * Ridged(x, z, 0.025f) * rel;
                    break;
                case TerrainStyle.Glacial:
                    h = 2f + 2.5f * Fbm(x, z, 0.006f) + 0.3f * Fbm(x, z, 0.05f, 2);
                    break;
                case TerrainStyle.Shoal:
                {
                    float r = Mathf.Sqrt(x * x + z * z);
                    float isle = 4.4f * Mathf.Exp(-(r / 30f) * (r / 30f));
                    float islets = 3.5f * Mathf.Max(0, Fbm(x, z, 0.02f) - 0.25f);
                    h = -3.2f + isle + islets + 0.4f * Fbm(x, z, 0.08f, 2);
                    break;
                }
                default: h = Fbm(x, z, 0.01f) * 2f; break;
            }
            return h + Horizon(x, z);
        }

        public float Height(float x, float z)
        {
            float h = Raw(x, z);
            float r = Mathf.Sqrt(x * x + z * z);
            if (r < 14f)
            {
                float k = Mathf.SmoothStep(0, 1, Mathf.Clamp01((r - 5f) / 9f));
                h = Mathf.Lerp(SpawnHeight, h, k);
            }
            return h;
        }

        public bool IsWater(float x, float z) => Height(x, z) < Def.WaterLevel - 0.05f;

        public float Slope(float x, float z)
        {
            float e = 1f;
            float dx = Height(x + e, z) - Height(x - e, z);
            float dz = Height(x, z + e) - Height(x, z - e);
            return Mathf.Sqrt(dx * dx + dz * dz) / (2f * e);
        }

        public bool IsSafe(float x, float z) => !IsWater(x, z) && Slope(x, z) < 0.7f && x * x + z * z < PlayRadius * PlayRadius;

        /// <summary>Nearest dry, walkable spot (spiral search) - used after a time warp.</summary>
        public Vector3 FindSafe(Vector3 p)
        {
            if (IsSafe(p.x, p.z)) return new Vector3(p.x, Height(p.x, p.z), p.z);
            for (float r = 1f; r < 60f; r += 1f)
                for (int i = 0; i < 16; i++)
                {
                    float a = i / 16f * Mathf.PI * 2f;
                    float x = p.x + Mathf.Cos(a) * r, z = p.z + Mathf.Sin(a) * r;
                    if (IsSafe(x, z)) return new Vector3(x, Height(x, z), z);
                }
            return new Vector3(0, SpawnHeight, 0);
        }

        // ------------------------------------------------------------------ colour

        public Color ColorAt(float x, float z, float h, float slope)
        {
            var look = Def.Look;
            float n = Mathf.PerlinNoise(x * 0.05f + ox, z * 0.05f + oz);
            float n2 = Mathf.PerlinNoise(x * 0.23f + oz, z * 0.23f + ox);
            var c = Color.Lerp(look.Ground, look.GroundAlt, Mathf.SmoothStep(0.3f, 0.7f, n));
            switch (Def.Terrain)
            {
                case TerrainStyle.Farmland:
                {
                    // crop strips and a pasture
                    int strip = Mathf.FloorToInt((x + 1000f) / 18f);
                    if (z > -60 && z < 90 && Mathf.Abs(x) > 16) c = (strip % 3 == 0) ? look.GroundAlt : (strip % 3 == 1 ? new Color(0.55f, 0.5f, 0.3f) : look.Ground);
                    break;
                }
                case TerrainStyle.Badlands:
                {
                    // coloured strata, the signature of Ischigualasto and the Morrison
                    float band = Mathf.Repeat(h * 0.9f + n2 * 0.3f, 3f);
                    c = band < 1f ? look.Ground : band < 2f ? look.GroundAlt : look.Rock;
                    break;
                }
                case TerrainStyle.Glacial:
                    c = Color.Lerp(look.Ground, look.GroundAlt, n2 * 0.6f + slope);
                    break;
            }
            c = Color.Lerp(c, c * 0.85f, n2);
            if (slope > 0.55f) c = Color.Lerp(c, look.Rock, Mathf.SmoothStep(0.55f, 0.95f, slope));
            float wl = Def.WaterLevel;
            if (h < wl + 0.5f && Def.Terrain != TerrainStyle.Glacial)
            {
                var shore = Def.Terrain == TerrainStyle.Shoal || Def.Terrain == TerrainStyle.Coast ? look.Sand : look.Wet;
                c = Color.Lerp(shore, c, Mathf.Clamp01((h - wl) / 0.5f));
            }
            if (h < wl) c = Color.Lerp(c, look.Wet * 0.8f, Mathf.Clamp01((wl - h) / 2f));
            c.a = 0;
            return c;
        }

        // ------------------------------------------------------------------ meshes

        public void BuildMeshes(Transform parent, WarpSlot slot)
        {
            var mat = Materials.Get(MatKind.Terrain, slot);
            int chunks = 4;
            float chunkSize = NearHalf * 2f / chunks;
            float cell = 1.5f;
            int res = Mathf.RoundToInt(chunkSize / cell);
            var kit = new MeshKit();
            for (int cz = 0; cz < chunks; cz++)
                for (int cx = 0; cx < chunks; cx++)
                {
                    kit.Clear();
                    float x0 = -NearHalf + cx * chunkSize, z0 = -NearHalf + cz * chunkSize;
                    BuildGrid(kit, x0, z0, res, cell, true);
                    MeshKit.Spawn($"Terrain {cx},{cz}", kit.Build("Terrain"), mat, parent, true);
                }
            // far ring: coarse grid outside the near square
            kit.Clear();
            float fc = 20f;
            int fn = Mathf.RoundToInt(FarHalf * 2 / fc);
            for (int iz = 0; iz < fn; iz++)
                for (int ix = 0; ix < fn; ix++)
                {
                    float x0 = -FarHalf + ix * fc, z0 = -FarHalf + iz * fc;
                    if (x0 >= -NearHalf && x0 + fc <= NearHalf && z0 >= -NearHalf && z0 + fc <= NearHalf) continue;
                    AddQuad(kit, x0, z0, fc);
                }
            MeshKit.Spawn("Terrain Far", kit.Build("TerrainFar"), mat, parent, false);

            if (NeedsWater()) BuildWater(parent, slot);
        }

        void BuildGrid(MeshKit kit, float x0, float z0, int res, float cell, bool skirt)
        {
            int start = kit.VertexCount;
            for (int iz = 0; iz <= res; iz++)
                for (int ix = 0; ix <= res; ix++)
                {
                    float x = x0 + ix * cell, z = z0 + iz * cell;
                    float h = Height(x, z);
                    var n = Normal(x, z);
                    kit.Add(new Vector3(x, h, z), n, ColorAt(x, z, h, 1f - n.y));
                }
            int w = res + 1;
            for (int iz = 0; iz < res; iz++)
                for (int ix = 0; ix < res; ix++)
                {
                    int a = start + iz * w + ix, b = a + 1, c = a + w, d = c + 1;
                    // alternate the diagonal for a less regular look
                    if (((ix + iz) & 1) == 0) { kit.Tri(a, c, d); kit.Tri(a, d, b); }
                    else { kit.Tri(a, c, b); kit.Tri(b, c, d); }
                }
            if (!skirt) return;
            // skirts hide cracks against the coarser far grid
            for (int side = 0; side < 4; side++)
                for (int i = 0; i < res; i++)
                {
                    int ia, ib;
                    switch (side)
                    {
                        case 0: ia = start + i; ib = start + i + 1; break;
                        case 1: ia = start + res * w + i + 1; ib = start + res * w + i; break;
                        case 2: ia = start + (i + 1) * w; ib = start + i * w; break;
                        default: ia = start + i * w + res; ib = start + (i + 1) * w + res; break;
                    }
                    var pa = kit.V[ia]; var pb = kit.V[ib];
                    int s0 = kit.Add(pa, Vector3.up, kit.C[ia]), s1 = kit.Add(pb, Vector3.up, kit.C[ib]);
                    int s2 = kit.Add(pb + Vector3.down * 3f, Vector3.up, kit.C[ib]), s3 = kit.Add(pa + Vector3.down * 3f, Vector3.up, kit.C[ia]);
                    kit.Quad(s0, s1, s2, s3);
                }
        }

        void AddQuad(MeshKit kit, float x0, float z0, float s)
        {
            int start = kit.VertexCount;
            for (int k = 0; k < 4; k++)
            {
                float x = x0 + ((k == 1 || k == 2) ? s : 0), z = z0 + (k >= 2 ? s : 0);
                float h = Height(x, z);
                var n = Normal(x, z, 6f);
                kit.Add(new Vector3(x, h - 0.4f, z), n, ColorAt(x, z, h, 1f - n.y));
            }
            kit.Tri(start, start + 3, start + 2); kit.Tri(start, start + 2, start + 1);
        }

        Vector3 Normal(float x, float z, float e = 0.75f)
        {
            float dx = Height(x + e, z) - Height(x - e, z);
            float dz = Height(x, z + e) - Height(x, z - e);
            return new Vector3(-dx, 2f * e, -dz).normalized;
        }

        bool NeedsWater()
        {
            for (int i = 0; i < 200; i++)
            {
                float a = i * 2.4f, r = 3f + i * 3f;
                if (IsWater(Mathf.Cos(a) * r, Mathf.Sin(a) * r)) return true;
            }
            return false;
        }

        void BuildWater(Transform parent, WarpSlot slot)
        {
            var kit = new MeshKit();
            int n = 60; float size = FarHalf * 2f, cell = size / n;
            for (int iz = 0; iz <= n; iz++)
                for (int ix = 0; ix <= n; ix++)
                {
                    float x = -FarHalf + ix * cell, z = -FarHalf + iz * cell;
                    float depth = Mathf.Clamp01((Def.WaterLevel - Height(x, z)) / 3f);
                    kit.Add(new Vector3(x, Def.WaterLevel, z), Vector3.up, new Color(depth, 0, 0, 1));
                }
            for (int iz = 0; iz < n; iz++)
                for (int ix = 0; ix < n; ix++)
                {
                    int a = iz * (n + 1) + ix;
                    kit.Quad(a, a + n + 1, a + n + 2, a + 1);
                }
            var mat = Materials.Get(MatKind.Water, slot);
            mat.SetColor("_Shallow", Def.Look.WaterShallow);
            mat.SetColor("_Deep", Def.Look.WaterDeep);
            MeshKit.Spawn("Water", kit.Build("Water"), mat, parent, false);
        }
    }
}
