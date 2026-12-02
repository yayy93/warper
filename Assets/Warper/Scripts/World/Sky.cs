using UnityEngine;
using Warper.Data;
using Warper.Rendering;

namespace Warper.World
{
    /// <summary>Sky, sun, fog and ambient light for a layer, with blending for time warps.</summary>
    public static class Sky
    {
        public struct State
        {
            public bool Space;
            public Color SkyTint, SkyGround, SunColor, FogColor, AmbSky, AmbGround;
            public float Atmosphere, Exposure, SunSize, SunIntensity, FogDensity;
            public Quaternion SunRot;
        }

        static Material skybox;
        public static Light Sun { get; private set; }

        public static void Init()
        {
            var go = new GameObject("Sun");
            Sun = go.AddComponent<Light>();
            Sun.type = LightType.Directional;
            Sun.shadows = LightShadows.Soft;
            Sun.shadowStrength = 0.75f;
            skybox = new Material(Shader.Find("Warper/Sky"));
            RenderSettings.fogMode = FogMode.Exponential;
        }

        public static State FromLayer(LayerDef def, Weather w)
        {
            var l = def.Look;
            var s = new State
            {
                SkyTint = l.SkyTint, SkyGround = l.SkyGround, SunColor = l.SunColor, FogColor = l.FogColor,
                AmbSky = l.AmbientSky, AmbGround = l.AmbientGround, Atmosphere = l.Atmosphere, Exposure = l.Exposure,
                SunSize = l.SunSize, SunIntensity = l.SunIntensity, FogDensity = l.FogDensity,
                SunRot = Quaternion.Euler(l.SunPitch, l.SunYaw, 0)
            };
            switch (w)
            {
                case Weather.Haze: s.FogDensity *= 1.7f; break;
                case Weather.Mist: s.FogDensity *= 3.2f; s.SunIntensity *= 0.7f; s.FogColor = Color.Lerp(s.FogColor, Color.white * 0.85f, 0.3f); break;
                case Weather.Rain: s.FogDensity *= 2.5f; s.SunIntensity *= 0.45f; s.Exposure *= 0.7f; s.FogColor *= 0.75f; s.AmbSky *= 0.8f; break;
                case Weather.Dust: s.FogDensity *= 2.6f; s.FogColor = Color.Lerp(s.FogColor, l.Sand, 0.5f); s.SunColor = Color.Lerp(s.SunColor, new Color(1f, 0.75f, 0.5f), 0.4f); break;
                case Weather.Snow: s.FogDensity *= 2.4f; s.SunIntensity *= 0.6f; break;
            }
            s.FogColor.a = 1;
            return s;
        }

        public static State Space() => new State
        {
            Space = true, SunColor = new Color(1f, 0.97f, 0.92f), SunIntensity = 1.4f, SunRot = Quaternion.Euler(25, -60, 0),
            AmbSky = new Color(0.22f, 0.26f, 0.34f), AmbGround = new Color(0.08f, 0.09f, 0.12f), FogDensity = 0
        };

        public static State Lerp(State a, State b, float t)
        {
            return new State
            {
                Space = t < 0.5f ? a.Space : b.Space,
                SkyTint = Color.Lerp(a.SkyTint, b.SkyTint, t), SkyGround = Color.Lerp(a.SkyGround, b.SkyGround, t),
                SunColor = Color.Lerp(a.SunColor, b.SunColor, t), FogColor = Color.Lerp(a.FogColor, b.FogColor, t),
                AmbSky = Color.Lerp(a.AmbSky, b.AmbSky, t), AmbGround = Color.Lerp(a.AmbGround, b.AmbGround, t),
                Atmosphere = Mathf.Lerp(a.Atmosphere, b.Atmosphere, t), Exposure = Mathf.Lerp(a.Exposure, b.Exposure, t),
                SunSize = Mathf.Lerp(a.SunSize, b.SunSize, t), SunIntensity = Mathf.Lerp(a.SunIntensity, b.SunIntensity, t),
                FogDensity = Mathf.Lerp(a.FogDensity, b.FogDensity, t), SunRot = Quaternion.Slerp(a.SunRot, b.SunRot, t)
            };
        }

        public static State Current { get; private set; }

        public static void Apply(State s)
        {
            Current = s;
            var cam = VR.Rig.Instance != null ? VR.Rig.Instance.Cam : Camera.main;
            if (s.Space)
            {
                RenderSettings.skybox = null;
                RenderSettings.fog = false;
                if (cam) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; }
            }
            else
            {
                // zenith from the layer's sky colour, horizon = fog colour so the distance melts into the sky
                skybox.SetColor("_Zenith", s.SkyTint);
                skybox.SetColor("_Horizon", s.FogColor);
                skybox.SetColor("_Ground", s.FogColor * 0.7f);
                skybox.SetColor("_SunColor", s.SunColor);
                skybox.SetFloat("_SunSize", s.SunSize);
                skybox.SetFloat("_Exposure", Mathf.Lerp(1f, s.Exposure, 0.3f));
                RenderSettings.skybox = skybox;
                RenderSettings.fog = true;
                RenderSettings.fogColor = s.FogColor;
                RenderSettings.fogDensity = s.FogDensity;
                if (cam) cam.clearFlags = CameraClearFlags.Skybox;
            }
            Sun.color = s.SunColor;
            Sun.intensity = s.SunIntensity;
            Sun.transform.rotation = s.SunRot;
            RenderSettings.sun = Sun;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = s.AmbSky;
            Materials.SetAmbient(s.AmbSky, s.AmbGround);
        }
    }
}
