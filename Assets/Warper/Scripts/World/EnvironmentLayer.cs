using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Warper.Data;
using Warper.Interaction;
using Warper.Life;
using Warper.Rendering;
using Warper.Sims;
using Warper.VR;

namespace Warper.World
{
    /// <summary>
    /// One era of one site, built procedurally around the Temporal Anchor at the origin.
    /// Seeds combine the site (stable landscape) with the visit count (dynamic encounters:
    /// animal positions, weather and newly exposed finds vary between visits).
    /// </summary>
    public class EnvironmentLayer : MonoBehaviour, IWorldQuery, IGround
    {
        public SiteDef Site;
        public LayerDef Def;
        public TerrainField Terrain;
        public WarpSlot Slot;
        public Weather Weather;
        public readonly List<Creature> creatures = new List<Creature>();
        public readonly List<Scannable> ScanPoints = new List<Scannable>();
        public readonly List<Collectible> Items = new List<Collectible>();
        readonly List<Vector3> exclusions = new List<Vector3>(); // xz + radius in y
        readonly List<Canvas> canvases = new List<Canvas>();
        ParticleSystem particles, rain;
        System.Random rnd;

        public List<Creature> Creatures => creatures;
        public float WaterLevel => Def.WaterLevel;
        public float Radius => TerrainField.PlayRadius;
        public Vector3 PlayerPosition => Rig.Instance != null ? Rig.Instance.Head.position : Vector3.zero;
        public float Height(float x, float z) => Terrain.Height(x, z);
        public bool IsWater(float x, float z) => Terrain.IsWater(x, z);

        // IGround
        public float GroundHeight(float x, float z) => Terrain.Height(x, z);
        public bool CanStand(float x, float z) => Def.WaterLevel - Terrain.Height(x, z) < 0.6f && x * x + z * z < Radius * Radius;
        public Vector3 ClampToArea(Vector3 p)
        {
            var v = new Vector2(p.x, p.z);
            if (v.magnitude > Radius) v = v.normalized * Radius;
            return new Vector3(v.x, p.y, v.y);
        }

        public static IEnumerator Build(SiteDef site, LayerDef def, WarpSlot slot, int visit, Action<EnvironmentLayer> done)
        {
            var go = new GameObject($"Layer {site.Id} {def.Era}");
            var layer = go.AddComponent<EnvironmentLayer>();
            layer.Site = site; layer.Def = def; layer.Slot = slot;
            int siteSeed = site.Id.GetHashCode() ^ ((int)def.Era * 7919);
            layer.Terrain = new TerrainField(def, siteSeed);
            layer.rnd = new System.Random(siteSeed + visit * 104729);
            layer.Weather = def.WeatherOptions[layer.rnd.Next(def.WeatherOptions.Length)];

            layer.Terrain.BuildMeshes(go.transform, slot);
            yield return null;
            layer.BuildProps();
            layer.BuildScanPoints();
            yield return null;
            yield return layer.BuildPlants(siteSeed);
            layer.BuildItems();
            layer.BuildReach();
            layer.BuildSims();
            yield return null;
            yield return layer.BuildCreatures();
            layer.BuildParticles();
            if (def.Hazard == Hazard.Wildfire) go.AddComponent<Wildfire>().Layer = layer;
            layer.canvases.AddRange(go.GetComponentsInChildren<Canvas>(true));
            if (Application.isEditor) layer.LogStats();
            done?.Invoke(layer);
        }

        void LogStats()
        {
            long tris = 0; int renderers = 0;
            foreach (var mf in GetComponentsInChildren<MeshFilter>(true)) { if (mf.sharedMesh) tris += mf.sharedMesh.triangles.Length / 3; renderers++; }
            foreach (var sm in GetComponentsInChildren<SkinnedMeshRenderer>(true)) { if (sm.sharedMesh) tris += sm.sharedMesh.triangles.Length / 3; renderers++; }
            Debug.Log($"WARPER-STATS {Site.Id} {Def.Era}: {tris / 1000}k triangles, {renderers} renderers, {creatures.Count} creatures");
        }

        public void SetUIVisible(bool v) { foreach (var c in canvases) if (c) c.enabled = v; }

        public void SetCreaturesActive(bool v) { foreach (var c in creatures) if (c) c.enabled = v; }

        Vector3 Ground(float x, float z) => new Vector3(x, Terrain.Height(x, z), z);

        bool Excluded(float x, float z, float pad)
        {
            foreach (var e in exclusions)
            {
                float dx = e.x - x, dz = e.z - z, r = e.y + pad;
                if (dx * dx + dz * dz < r * r) return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ content

        void BuildProps()
        {
            exclusions.Add(new Vector3(0, 3.5f, 0)); // the anchor itself
            if (Def.Props == PropSet.ResearchCamp)
            {
                var at = Ground(0, -9);
                Props.ResearchCamp(transform, Slot, at, 180, Terrain.Height);
                exclusions.Add(new Vector3(0, 11f, -9));
            }
        }

        void BuildScanPoints()
        {
            int i = 0;
            foreach (var sp in Def.ScanPoints)
            {
                if (!Catalog.ScanInfos.TryGetValue(sp.Id, out var info)) continue;
                var at = Ground(sp.At.x, sp.At.y);
                GameObject go;
                if (sp.Shape == ScanShape.PlantSpecimen)
                {
                    var kind = Def.Era == EraId.Present ? PlantKind.Horsetail : PlantKind.Calamites;
                    go = MeshKit.Spawn("Specimen " + sp.Id, PlantFactory.Build(kind, 77).Build(), Materials.Get(MatKind.Plant, Slot), transform, true);
                    go.transform.position = at;
                    var col = go.AddComponent<BoxCollider>();
                    col.isTrigger = true;
                    col.size = kind == PlantKind.Horsetail ? new Vector3(1.2f, 1.2f, 1.2f) : new Vector3(3f, 10f, 3f);
                    col.center = new Vector3(0, col.size.y * 0.5f, 0);
                }
                else go = Props.ScanVisual(sp.Shape, transform, Slot, at, sp.Yaw, 1000 + i);
                var s = go.AddComponent<Scannable>();
                s.Info = info;
                ScanPoints.Add(s);
                exclusions.Add(new Vector3(at.x, sp.Shape == ScanShape.QuarryWall ? 7f : 3f, at.z));
                i++;
            }
        }

        IEnumerator BuildPlants(int seed)
        {
            var r = new System.Random(seed + 17);
            const int grid = 4; const float extent = 170f; float cell = extent * 2 / grid;
            var tall = new MeshKit[grid, grid];
            var small = new MeshKit[grid, grid];
            foreach (var spawn in Def.Plants)
            {
                bool isTall = PlantFactory.IsTall(spawn.Kind);
                var protos = new MeshKit[3];
                for (int i = 0; i < protos.Length; i++) protos[i] = PlantFactory.Build(spawn.Kind, seed + i * 31 + (int)spawn.Kind * 1000);
                float radius = isTall ? extent : TerrainField.PlayRadius;
                int count = Mathf.RoundToInt(spawn.Density * Mathf.PI * radius * radius / 1000f);
                // cluster centres make groves rather than an even scatter
                var centres = new List<Vector2>();
                for (int c = 0; c < 6; c++) centres.Add(new Vector2((float)r.NextDouble() * 2 - 1, (float)r.NextDouble() * 2 - 1) * radius * 0.8f);
                int placed = 0;
                for (int attempt = 0; attempt < count * 3 && placed < count; attempt++)
                {
                    Vector2 p;
                    if (spawn.Cluster > 0 && r.NextDouble() < spawn.Cluster)
                    {
                        var c = centres[r.Next(centres.Count)];
                        p = c + new Vector2((float)(r.NextDouble() - 0.5), (float)(r.NextDouble() - 0.5)) * 30f;
                    }
                    else
                    {
                        float a = (float)r.NextDouble() * Mathf.PI * 2, d = Mathf.Sqrt((float)r.NextDouble()) * radius;
                        p = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                    }
                    if (p.magnitude > radius || p.magnitude < PlantFactory.Clearance(spawn.Kind) + 2f) continue;
                    // beyond the walkable area, a sparse silhouette is enough (fog does the rest) - keeps Quest budgets sane
                    if (p.magnitude > TerrainField.PlayRadius && r.NextDouble() > 0.3) { placed++; continue; }
                    float h = Terrain.Height(p.x, p.y);
                    float depth = Def.WaterLevel - h;
                    if (depth > 0 && (!spawn.InWater || depth > 1.2f)) continue;
                    if (spawn.Kind == PlantKind.Reeds && depth < -0.8f) continue; // reeds hug the shore
                    if (Terrain.Slope(p.x, p.y) > 0.8f) continue;
                    if (Excluded(p.x, p.y, PlantFactory.Clearance(spawn.Kind))) continue;
                    // keep farm crops in their fields
                    if (spawn.Kind == PlantKind.CropRow && (p.y < -60 || p.y > 90 || Mathf.Abs(p.x) < 16 || Mathf.FloorToInt((p.x + 1000f) / 18f) % 3 != 1)) continue;
                    int gx = Mathf.Clamp((int)((p.x + extent) / cell), 0, grid - 1), gz = Mathf.Clamp((int)((p.y + extent) / cell), 0, grid - 1);
                    var target = isTall ? (tall[gx, gz] ??= new MeshKit()) : (small[gx, gz] ??= new MeshKit());
                    float s = 0.75f + (float)r.NextDouble() * 0.55f;
                    target.Append(protos[r.Next(protos.Length)], Matrix4x4.TRS(new Vector3(p.x, h - 0.05f, p.y), Quaternion.Euler(0, (float)r.NextDouble() * 360f, 0), Vector3.one * s));
                    placed++;
                }
                yield return null;
            }
            var mat = Materials.Get(MatKind.Plant, Slot);
            for (int x = 0; x < grid; x++)
                for (int z = 0; z < grid; z++)
                {
                    if (tall[x, z] != null) MeshKit.Spawn($"Trees {x},{z}", tall[x, z].Build("Trees"), mat, transform, true);
                    if (small[x, z] != null) MeshKit.Spawn($"Ground cover {x},{z}", small[x, z].Build("Ground cover"), mat, transform, false);
                }
        }

        Vector3? FindSpot(float minD, float maxD, Func<float, float, bool> ok, int tries = 40)
        {
            for (int i = 0; i < tries; i++)
            {
                float a = (float)rnd.NextDouble() * Mathf.PI * 2;
                float d = Mathf.Lerp(minD, maxD, (float)rnd.NextDouble());
                float x = Mathf.Cos(a) * d, z = Mathf.Sin(a) * d;
                if (ok(x, z)) return Ground(x, z);
            }
            return null;
        }

        void BuildItems()
        {
            int i = 0;
            foreach (var spawn in Def.Items)
            {
                if (!Catalog.Items.TryGetValue(spawn.Item, out var item)) continue;
                if (spawn.Chance < 1f && rnd.NextDouble() > spawn.Chance) continue; // not exposed on this visit
                if (Core.Journal.Instance.Has("item:" + item.Id) && item.Kind != ItemKind.Specimen && rnd.NextDouble() < 0.5) continue;
                Vector3? at = spawn.At.HasValue ? Ground(spawn.At.Value.x, spawn.At.Value.y)
                    : FindSpot(spawn.MinDist, spawn.MaxDist, (x, z) => Terrain.IsSafe(x, z) && !Excluded(x, z, 1f));
                if (!at.HasValue) continue;
                Items.Add(Collectible.Spawn(item, transform, at.Value, Slot, 500 + i++));
                exclusions.Add(new Vector3(at.Value.x, 1.5f, at.Value.z));
            }
        }

        void BuildReach()
        {
            foreach (var r in Def.Reach) ReachMarker.Spawn(r, transform, Ground(r.At.x, r.At.y), Slot);
            // hominin footprint trail between the markers
            if (Def.Reach.Count > 0)
            {
                var kit = new MeshKit();
                var pts = new List<Vector2> { new Vector2(3, 12) };
                foreach (var r in Def.Reach) pts.Add(r.At);
                bool left = true;
                for (int i = 0; i < pts.Count - 1; i++)
                {
                    var a = pts[i]; var b = pts[i + 1];
                    var dir = (b - a).normalized;
                    var side = new Vector2(-dir.y, dir.x);
                    for (float d = 0; d < (b - a).magnitude; d += 0.5f)
                    {
                        var p = a + dir * d + side * (left ? 0.1f : -0.1f);
                        left = !left;
                        kit.Push(Ground(p.x, p.y) + Vector3.up * 0.01f, Quaternion.LookRotation(new Vector3(dir.x, 0, dir.y)));
                        Props.Footprint(kit, Vector3.zero, Def.Look.Wet * 0.9f, 1.1f);
                        kit.Pop();
                    }
                }
                MeshKit.Spawn("Footprint trail", kit.Build(), Materials.Get(MatKind.Prop, Slot), transform, false);
            }
        }

        void BuildSims()
        {
            float[] angles = { 55f, -55f, 110f };
            for (int i = 0; i < Def.Sims.Count; i++)
            {
                float a = angles[i % angles.Length] * Mathf.Deg2Rad;
                var at = Ground(Mathf.Sin(a) * 4.5f, Mathf.Cos(a) * 4.5f);
                SimPylon.Spawn(Def.Sims[i], transform, at, Slot);
                exclusions.Add(new Vector3(at.x, 3f, at.z));
            }
        }

        IEnumerator BuildCreatures()
        {
            var mat = Materials.Get(MatKind.Creature, Slot);
            int seed = 0;
            foreach (var spawn in Def.Creatures)
            {
                var sp = Catalog.GetSpecies(spawn.Species);
                if (sp == null) continue;
                int groups = Mathf.CeilToInt(spawn.Count / (float)Mathf.Max(1, spawn.GroupSize));
                int left = spawn.Count;
                for (int g = 0; g < groups; g++)
                {
                    Func<float, float, bool> ok = sp.Movement switch
                    {
                        Movement.Swim => (x, z) => Def.WaterLevel - Terrain.Height(x, z) > Mathf.Max(0.8f, sp.Body.BodyHeight),
                        Movement.Fly => (x, z) => true,
                        Movement.Amphibious => (x, z) => Def.WaterLevel - Terrain.Height(x, z) < 1.5f,
                        _ => (x, z) => !Terrain.IsWater(x, z) && Terrain.Slope(x, z) < 0.6f
                    };
                    var centre = FindSpot(spawn.MinDist, spawn.MaxDist, ok);
                    if (!centre.HasValue) continue;
                    Creature leader = null;
                    int n = Mathf.Min(left, spawn.GroupSize);
                    for (int m = 0; m < n; m++)
                    {
                        float spread = 2f + sp.Body.BodyLength * 1.2f;
                        var off = new Vector3((float)rnd.NextDouble() - 0.5f, 0, (float)rnd.NextDouble() - 0.5f) * spread * 2f;
                        var p = centre.Value + off;
                        if (!ok(p.x, p.z)) p = centre.Value;
                        p.y = Terrain.Height(p.x, p.z);
                        float scale = (sp.Herd && m > 0 && rnd.NextDouble() < 0.25) ? 0.55f : 0.88f + (float)rnd.NextDouble() * 0.2f;
                        var c = SpawnCreature(sp, p, scale, mat, seed++);
                        if (leader == null) leader = c; else if (sp.Herd || spawn.GroupSize > 1) c.Leader = leader;
                    }
                    left -= n;
                }
                yield return null;
            }
            if (BehaviorObserver.Instance) BehaviorObserver.Instance.Creatures = creatures;
        }

        Creature SpawnCreature(SpeciesDef sp, Vector3 at, float scale, Material mat, int seed)
        {
            var rig = CreatureBuilder.Build(sp.Body, mat, sp.Name, seed, sp.Body.BodyLength * scale > 0.6f);
            var t = rig.transform;
            t.SetParent(transform, false);
            t.position = at;
            t.localScale = Vector3.one * scale;
            var c = rig.gameObject.AddComponent<Creature>();
            c.Init(sp, rig, this, at, scale);
            var b = rig.MeshBounds;
            var col = rig.gameObject.AddComponent<CapsuleCollider>();
            col.isTrigger = true;
            col.direction = b.size.z >= b.size.y ? 2 : 1;
            col.center = b.center;
            col.radius = Mathf.Max(0.15f, Mathf.Min(b.size.x, b.size.y) * 0.5f);
            col.height = Mathf.Max(b.size.z, b.size.y);
            var rb = rig.gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rig.gameObject.AddComponent<Scannable>().Species = sp;
            creatures.Add(c);
            return c;
        }

        // ------------------------------------------------------------------ atmosphere particles

        void BuildParticles()
        {
            var kind = Def.Particles;
            if (kind != Particles.None) particles = MakeParticles(kind);
            if (Weather == Weather.Rain) rain = MakeRain();
            else if (Weather == Weather.Snow && kind != Particles.Snow) rain = MakeParticles(Particles.Snow);
        }

        ParticleSystem MakeParticles(Particles kind)
        {
            var go = new GameObject("Particles " + kind);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 600;
            main.startLifetime = 12f;
            main.startSpeed = 0.1f;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(30, 8, 30);
            var em = ps.emission; em.rateOverTime = 40;
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.3f; noise.frequency = 0.3f;
            Color c; float size;
            switch (kind)
            {
                case Particles.Snow: c = new Color(1, 1, 1, 0.9f); size = 0.03f; main.gravityModifier = 0.02f; em.rateOverTime = 120; break;
                case Particles.Dust: c = new Color(0.9f, 0.75f, 0.55f, 0.35f); size = 0.02f; break;
                case Particles.Pollen: c = new Color(1f, 0.9f, 0.5f, 0.6f); size = 0.012f; break;
                case Particles.Fireflies: c = new Color(0.8f, 1f, 0.4f, 0.8f); size = 0.02f; em.rateOverTime = 8; break;
                case Particles.Embers: c = new Color(1f, 0.5f, 0.15f, 1f); size = 0.03f; main.gravityModifier = -0.05f; break;
                default: c = new Color(0.8f, 1f, 0.7f, 0.5f); size = 0.012f; break; // spores
            }
            main.startColor = c; main.startSize = size;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = Materials.Get(kind == Particles.Dust ? MatKind.ParticleAlpha : MatKind.Particle, Slot);
            ps.Play();
            return ps;
        }

        ParticleSystem MakeRain()
        {
            var go = new GameObject("Rain");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 1500; main.startLifetime = 1.2f; main.startSpeed = 0;
            main.gravityModifier = 1.2f; main.startSize = 0.015f; main.startColor = new Color(0.8f, 0.85f, 0.9f, 0.35f);
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(24, 0.1f, 24); shape.position = new Vector3(0, 9, 0);
            var em = ps.emission; em.rateOverTime = 900;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.08f; r.lengthScale = 1f;
            r.sharedMaterial = Materials.Get(MatKind.ParticleAlpha, Slot);
            ps.Play();
            return ps;
        }

        void LateUpdate()
        {
            var head = PlayerPosition;
            if (particles) particles.transform.position = head;
            if (rain) rain.transform.position = new Vector3(head.x, head.y, head.z);
        }

        public string Ambience => string.Join(",", Def.Ambience);
        public IEnumerable<string> AmbienceBeds()
        {
            foreach (var a in Def.Ambience) yield return a;
            if (Weather == Weather.Rain) yield return "rain";
        }

        void OnDestroy() => Materials.ReleaseInstances(Slot);
    }
}
