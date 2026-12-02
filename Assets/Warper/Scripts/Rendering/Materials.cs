using System.Collections.Generic;
using UnityEngine;

namespace Warper.Rendering
{
    public enum MatKind { Terrain, Plant, Creature, Prop, Glow, Water, Holo, HoloAlpha, Particle, ParticleAlpha }

    /// <summary>
    /// Environment layers render with materials from a warp slot. During a Temporal Anchor warp the
    /// outgoing layer's slot clips inside the wave radius and the incoming slot clips outside it.
    /// </summary>
    public enum WarpSlot { None = 0, A = 1, B = 2 }

    public static class Materials
    {
        static readonly Dictionary<(MatKind, WarpSlot), Material> cache = new Dictionary<(MatKind, WarpSlot), Material>();
        static readonly Dictionary<WarpSlot, List<Material>> bySlot = new Dictionary<WarpSlot, List<Material>>();
        static readonly Dictionary<WarpSlot, float> sides = new Dictionary<WarpSlot, float>();

        static readonly int WarpSide = Shader.PropertyToID("_WarpSide");
        static readonly int WarpCenter = Shader.PropertyToID("_WarpCenter");
        static readonly int WarpRadius = Shader.PropertyToID("_WarpRadius");
        static readonly int WarpEdge = Shader.PropertyToID("_WarpEdgeColor");
        static readonly int AmbSky = Shader.PropertyToID("_AmbientSky");
        static readonly int AmbGround = Shader.PropertyToID("_AmbientGround");

        public static Material Get(MatKind kind, WarpSlot slot = WarpSlot.None)
        {
            if (cache.TryGetValue((kind, slot), out var m) && m != null) return m;
            m = Create(kind);
            m.name = $"Warper_{kind}_{slot}";
            cache[(kind, slot)] = m;
            if (!bySlot.TryGetValue(slot, out var list)) bySlot[slot] = list = new List<Material>();
            list.Add(m);
            m.SetFloat(WarpSide, sides.TryGetValue(slot, out var side) ? side : 0);
            return m;
        }

        /// <summary>Creates an unshared material (e.g. a tinted hologram) that still follows its slot's warp state.</summary>
        public static Material Instance(MatKind kind, WarpSlot slot, Color color)
        {
            var m = new Material(Get(kind, slot));
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            bySlot[slot].Add(m);
            return m;
        }

        static Shader Find(string name)
        {
            var s = Shader.Find(name);
            if (s == null) { Debug.LogError($"Warper: shader {name} not found (add it to Always Included Shaders)"); s = Shader.Find("Hidden/InternalErrorShader"); }
            return s;
        }

        static Material Create(MatKind kind)
        {
            Material m;
            switch (kind)
            {
                case MatKind.Plant:
                    m = new Material(Find("Warper/Lit"));
                    m.SetFloat("_Cull", 0);
                    m.SetFloat("_Wind", 0.12f);
                    return m;
                case MatKind.Glow:
                    m = new Material(Find("Warper/Lit"));
                    m.SetColor("_Emission", new Color(0.25f, 0.25f, 0.25f));
                    return m;
                case MatKind.Water:
                    return new Material(Find("Warper/Water"));
                case MatKind.Holo:
                    m = new Material(Find("Warper/Holo"));
                    m.SetColor("_Color", Color.white);
                    m.renderQueue = 3000;
                    return m;
                case MatKind.HoloAlpha:
                    m = new Material(Find("Warper/Holo"));
                    m.SetColor("_Color", Color.white);
                    m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    m.SetFloat("_Fresnel", 0.3f);
                    m.SetFloat("_Scan", 0.1f);
                    m.renderQueue = 3001;
                    return m;
                case MatKind.Particle:
                    m = new Material(Find("Warper/Holo"));
                    m.SetColor("_Color", Color.white);
                    m.SetFloat("_Fresnel", 0);
                    m.SetFloat("_Scan", 0);
                    m.SetFloat("_Soft", 1.5f);
                    m.renderQueue = 3002;
                    return m;
                case MatKind.ParticleAlpha:
                    m = new Material(Find("Warper/Holo"));
                    m.SetColor("_Color", Color.white);
                    m.SetFloat("_Fresnel", 0);
                    m.SetFloat("_Scan", 0);
                    m.SetFloat("_Soft", 1.2f);
                    m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    m.renderQueue = 3002;
                    return m;
                default:
                    m = new Material(Find("Warper/Lit"));
                    m.enableInstancing = true;
                    return m;
            }
        }

        public static void SetSlotSide(WarpSlot slot, float side)
        {
            sides[slot] = side;
            if (!bySlot.TryGetValue(slot, out var list)) return;
            foreach (var m in list) if (m != null) m.SetFloat(WarpSide, side);
        }

        public static void SetWarp(Vector3 center, float radius, Color edge)
        {
            Shader.SetGlobalVector(WarpCenter, center);
            Shader.SetGlobalFloat(WarpRadius, radius);
            Shader.SetGlobalColor(WarpEdge, edge);
        }

        public static void SetAmbient(Color sky, Color ground)
        {
            Shader.SetGlobalColor(AmbSky, sky);
            Shader.SetGlobalColor(AmbGround, ground);
        }

        /// <summary>Drops the per-object instances created for a slot (called when a layer is destroyed).</summary>
        public static void ReleaseInstances(WarpSlot slot)
        {
            if (!bySlot.TryGetValue(slot, out var list)) return;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var m = list[i];
                if (m == null) { list.RemoveAt(i); continue; }
                if (!cache.ContainsValue(m)) { Object.Destroy(m); list.RemoveAt(i); }
            }
        }
    }
}
