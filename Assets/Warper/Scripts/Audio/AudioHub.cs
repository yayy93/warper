using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Warper.Audio
{
    /// <summary>
    /// All sound in the prototype is synthesised at startup (no audio assets): ambience beds per era,
    /// creature calls, UI feedback and the time-warp swell. Ambience crossfades during a warp, so the
    /// sound changes first - before the wave reaches the horizon.
    /// </summary>
    public class AudioHub : MonoBehaviour
    {
        public static AudioHub Instance { get; private set; }
        const int Rate = 22050;

        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly Dictionary<string, AudioSource> beds = new Dictionary<string, AudioSource>();
        AudioSource ui;
        readonly List<AudioSource> pool = new List<AudioSource>();
        int poolIndex;

        public static AudioHub Create(Transform parent)
        {
            var go = new GameObject("AudioHub");
            go.transform.SetParent(parent, false);
            Instance = go.AddComponent<AudioHub>();
            Instance.Init();
            return Instance;
        }

        void Init()
        {
            ui = gameObject.AddComponent<AudioSource>();
            ui.spatialBlend = 0; ui.playOnAwake = false; ui.volume = 0.5f;
            for (int i = 0; i < 16; i++)
            {
                var s = new GameObject("Voice" + i).AddComponent<AudioSource>();
                s.transform.SetParent(transform, false);
                s.spatialBlend = 1; s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 3; s.maxDistance = 90; s.dopplerLevel = 0; s.playOnAwake = false;
                pool.Add(s);
            }
        }

        public AudioClip Clip(string name)
        {
            if (clips.TryGetValue(name, out var c)) return c;
            c = Synth(name);
            clips[name] = c;
            return c;
        }

        public static void PlayUI(string name, float volume = 0.5f, float pitch = 1f)
        {
            if (Instance == null) return;
            Instance.ui.pitch = pitch;
            Instance.ui.PlayOneShot(Instance.Clip(name), volume);
        }

        public static void PlayAt(string name, Vector3 pos, float volume = 1f, float pitch = 1f, float maxDistance = 90f)
        {
            if (Instance == null) return;
            var s = Instance.pool[Instance.poolIndex++ % Instance.pool.Count];
            s.transform.position = pos;
            s.clip = Instance.Clip(name);
            s.volume = volume; s.pitch = pitch; s.maxDistance = maxDistance;
            s.Play();
        }

        /// <summary>Creature vocalisation; bigger animals sound deeper.</summary>
        public static void PlayCall(string sound, Vector3 pos, float scale)
        {
            if (string.IsNullOrEmpty(sound) || sound == "none") return;
            float pitch = Mathf.Clamp(1.15f / Mathf.Sqrt(Mathf.Max(0.3f, scale)), 0.5f, 1.6f) * UnityEngine.Random.Range(0.9f, 1.1f);
            PlayAt(sound, pos, 0.8f, pitch);
        }

        /// <summary>Crossfade ambience beds to the given set over `fade` seconds.</summary>
        public static void SetAmbience(IEnumerable<string> names, float fade = 2f, float volume = 0.45f)
        {
            if (Instance == null) return;
            Instance.StartCoroutine(Instance.Crossfade(new HashSet<string>(names ?? Array.Empty<string>()), fade, volume));
        }

        IEnumerator Crossfade(HashSet<string> wanted, float fade, float volume)
        {
            foreach (var n in wanted)
            {
                if (beds.ContainsKey(n)) continue;
                var s = gameObject.AddComponent<AudioSource>();
                s.clip = Clip(n); s.loop = true; s.volume = 0; s.spatialBlend = 0;
                s.time = UnityEngine.Random.Range(0, s.clip.length * 0.9f);
                s.Play();
                beds[n] = s;
            }
            var start = new Dictionary<string, float>();
            foreach (var kv in beds) start[kv.Key] = kv.Value.volume;
            for (float t = 0; t < fade; t += Time.deltaTime)
            {
                float k = t / fade;
                foreach (var kv in beds)
                    if (kv.Value) kv.Value.volume = Mathf.Lerp(start[kv.Key], wanted.Contains(kv.Key) ? volume * BedGain(kv.Key) : 0, k);
                yield return null;
            }
            var remove = new List<string>();
            foreach (var kv in beds)
            {
                if (wanted.Contains(kv.Key)) kv.Value.volume = volume * BedGain(kv.Key);
                else { Destroy(kv.Value); remove.Add(kv.Key); }
            }
            foreach (var r in remove) beds.Remove(r);
        }

        static float BedGain(string n) => n switch { "wind" => 0.7f, "insects" => 0.45f, "birds" => 0.6f, "hum" => 0.35f, "fire" => 0.9f, "surf" => 0.8f, _ => 0.6f };

        // ------------------------------------------------------------------ synthesis

        static AudioClip Make(string name, float seconds, Func<float, float> f, bool normalize = true)
        {
            int n = Mathf.CeilToInt(seconds * Rate);
            var data = new float[n];
            float peak = 0.0001f;
            for (int i = 0; i < n; i++) { data[i] = f(i / (float)Rate); peak = Mathf.Max(peak, Mathf.Abs(data[i])); }
            if (normalize) for (int i = 0; i < n; i++) data[i] = data[i] / peak * 0.8f;
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Loop helper: crossfades the tail into the head so the loop is seamless.</summary>
        static AudioClip MakeLoop(string name, float seconds, Func<float, float> f)
        {
            int n = Mathf.CeilToInt(seconds * Rate), fadeN = Rate / 2;
            var raw = new float[n + fadeN];
            float peak = 0.0001f;
            for (int i = 0; i < raw.Length; i++) { raw[i] = f(i / (float)Rate); peak = Mathf.Max(peak, Mathf.Abs(raw[i])); }
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float v = raw[i];
                if (i < fadeN) { float k = i / (float)fadeN; v = raw[i] * k + raw[n + i] * (1 - k); }
                data[i] = v / peak * 0.8f;
            }
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static float Env(float t, float a, float d) => t < a ? t / a : Mathf.Exp(-(t - a) / d);
        static float Sin(float hz, float t) => Mathf.Sin(2 * Mathf.PI * hz * t);

        class Noise
        {
            readonly System.Random r;
            float b0, b1, b2, lp;
            public Noise(int seed) { r = new System.Random(seed); }
            public float White() => (float)r.NextDouble() * 2 - 1;
            public float Brown() { lp = Mathf.Clamp(lp + White() * 0.02f, -1, 1); lp *= 0.998f; return lp * 3.5f; }
            public float Pink()
            {
                float w = White();
                b0 = 0.99765f * b0 + w * 0.0990460f; b1 = 0.96300f * b1 + w * 0.2965164f; b2 = 0.57000f * b2 + w * 1.0526913f;
                return (b0 + b1 + b2 + w * 0.1848f) * 0.2f;
            }
            public float Rand() => (float)r.NextDouble();
        }

        static AudioClip Synth(string name)
        {
            var nz = new Noise(name.GetHashCode());
            switch (name)
            {
                // ---------------- UI
                case "click": return Make(name, 0.06f, t => Sin(1800, t) * Env(t, 0.002f, 0.015f));
                case "hover": return Make(name, 0.04f, t => Sin(2600, t) * Env(t, 0.002f, 0.01f) * 0.4f);
                case "error": return Make(name, 0.3f, t => (Sin(220, t) + Sin(233, t)) * Env(t, 0.01f, 0.1f));
                case "scan": return Make(name, 1.2f, t => Sin(600 + t * 900 + Sin(18, t) * 40, t) * 0.3f * Mathf.Clamp01(t * 8) + Sin(1200 + t * 1800, t) * 0.08f);
                case "scandone": return Make(name, 0.5f, t => (Sin(880, t) * (t < 0.12f ? 1 : 0) + Sin(1320, t) * (t >= 0.12f ? 1 : 0)) * Env(t % 0.12f + (t >= 0.12f ? 0 : 0), 0.005f, 0.2f));
                case "clue": return Make(name, 1.1f, t => { float e = Env(t, 0.01f, 0.35f); return (Sin(523, t) * (t < 0.15f ? 1 : 0) + Sin(659, t) * (t >= 0.15f && t < 0.3f ? 1 : 0) + Sin(784, t) * (t >= 0.3f ? 1 : 0)) * e + Sin(1568, t) * 0.2f * Env(t, 0.3f, 0.4f); });
                case "success": return Make(name, 1.6f, t => { float s = 0; float[] notes = { 523, 659, 784, 1047 }; for (int i = 0; i < 4; i++) { float t0 = t - i * 0.12f; if (t0 > 0) s += Sin(notes[i], t0) * Env(t0, 0.01f, 0.5f); } return s; });
                case "voice": return Make(name, 0.25f, t => Sin(700 + Sin(9, t) * 120 + t * 300, t) * Env(t, 0.02f, 0.07f) * 0.6f);
                case "collect": return Make(name, 0.7f, t => (Sin(660 + t * 600, t) + Sin(990 + t * 900, t) * 0.5f) * Env(t, 0.01f, 0.2f));
                case "warpcharge": return Make(name, 1.6f, t => (nz.Pink() * 0.5f + Sin(60 + t * t * 220, t) + Sin(121 + t * t * 440, t) * 0.4f) * Mathf.Clamp01(t / 1.4f));
                case "warpwave": return Make(name, 5f, t => (nz.Brown() * 0.7f + Sin(38 + 8 * Mathf.Sin(t * 2), t) + Sin(90 - t * 8, t) * 0.4f) * Env(t, 0.15f, 1.8f));
                case "tunnel": return MakeLoop(name, 6f, t => nz.Pink() * 0.4f + Sin(55, t) * 0.5f + Sin(110.5f, t) * 0.25f + Sin(220 + Sin(0.25f, t) * 20, t) * 0.1f);
                case "hum": return MakeLoop(name, 8f, t => Sin(60, t) * 0.4f + Sin(120, t) * 0.2f + Sin(240.3f, t) * 0.05f + nz.Pink() * 0.05f);

                // ---------------- ambience beds
                case "wind": return MakeLoop(name, 12f, t => { float g = 0.55f + 0.45f * Mathf.Sin(t * 0.37f) * Mathf.Sin(t * 0.13f + 1); return nz.Brown() * g; });
                case "insects": return MakeLoop(name, 10f, t => { float chirp = Mathf.Pow(Mathf.Max(0, Mathf.Sin(t * 2 * Mathf.PI * 7.3f)), 6) * (0.6f + 0.4f * Mathf.Sin(t * 0.5f)); return Sin(4200 + Sin(3, t) * 200, t) * chirp * 0.5f + nz.White() * chirp * 0.1f; });
                case "swamp": return MakeLoop(name, 10f, t => { float drip = 0; for (int k = 0; k < 5; k++) { float p = (t * (0.6f + k * 0.23f) + k * 0.37f) % 1f; drip += Sin(900 + k * 230 - p * 400, p) * Mathf.Exp(-p * 60) * 0.6f; } return nz.Brown() * 0.4f + drip; });
                case "birds": return MakeLoop(name, 14f, t => { float s = 0; for (int k = 0; k < 4; k++) { float period = 2.3f + k * 1.7f; float p = (t + k * 0.9f) % period; if (p < 0.5f) s += Sin(2600 + k * 500 + Sin(30 + k * 7, p) * 600, p) * Env(p, 0.01f, 0.08f) * Mathf.Pow(Mathf.Max(0, Mathf.Sin(p * 40)), 2); } return s + nz.Brown() * 0.2f; });
                case "water": return MakeLoop(name, 10f, t => nz.Pink() * (0.7f + 0.3f * Mathf.Sin(t * 3.1f) * Mathf.Sin(t * 1.3f)));
                case "surf": return MakeLoop(name, 16f, t => { float wave = Mathf.Pow(Mathf.Max(0, Mathf.Sin(t * 2 * Mathf.PI / 8f)), 3); return nz.Pink() * (0.25f + wave * 0.9f); });
                case "fire": return MakeLoop(name, 8f, t => nz.Brown() * 0.8f + (nz.Rand() > 0.9985f ? nz.White() * 3f : 0) + nz.White() * 0.05f);
                case "rain": return MakeLoop(name, 8f, t => nz.Pink() * 0.9f + (nz.Rand() > 0.997f ? nz.White() : 0));
                case "buzz": return MakeLoop(name, 4f, t => { float f = 28 + Sin(0.7f, t) * 4; float b = Mathf.Sign(Mathf.Sin(2 * Mathf.PI * f * t)); return b * 0.3f * (0.5f + 0.5f * Mathf.Sin(t * 1.3f)) + nz.White() * 0.05f; });

                // ---------------- creature calls
                case "grunt": return Make(name, 0.6f, t => (Sin(95 + Sin(30, t) * 10, t) + nz.Brown() * 0.6f) * Env(t, 0.03f, 0.18f));
                case "rumble": return Make(name, 2.4f, t => (Sin(28 + Sin(0.8f, t) * 4, t) + Sin(56, t) * 0.5f + nz.Brown() * 0.5f) * Env(t, 0.4f, 0.8f));
                case "bellow": return Make(name, 1.8f, t => (Sin(70 + t * 20, t) + Sin(140 + t * 40, t) * 0.5f + Sin(210, t) * 0.2f) * Env(t, 0.2f, 0.6f) * (1 + 0.3f * Sin(6, t)));
                case "hiss": return Make(name, 0.9f, t => nz.White() * Env(t, 0.05f, 0.3f) * (0.5f + 0.5f * Sin(3, t)));
                case "growl": return Make(name, 1.3f, t => (Sin(80 + Sin(24, t) * 15, t) * (0.6f + 0.4f * nz.Rand()) + nz.Brown() * 0.4f) * Env(t, 0.1f, 0.5f));
                case "chirp": return Make(name, 0.35f, t => Sin(1400 + Sin(25, t) * 400 - t * 800, t) * Env(t, 0.01f, 0.08f));
                case "screech": return Make(name, 0.8f, t => (Sin(900 + Sin(8, t) * 300, t) + nz.White() * 0.3f) * Env(t, 0.03f, 0.25f));
                case "whinny": return Make(name, 1.2f, t => Sin(500 + Sin(12, t) * 150 - t * 250, t) * Env(t, 0.05f, 0.4f));
                case "hoot": return Make(name, 1.4f, t => { float p = t % 0.35f; return Sin(380 + p * 300, t) * Env(p, 0.02f, 0.1f) * (t < 1.2f ? 1 : 0); });
                case "snort": return Make(name, 0.5f, t => nz.Pink() * Env(t, 0.02f, 0.1f) + Sin(120, t) * Env(t, 0.01f, 0.08f) * 0.5f);
                case "tick": return Make(name, 0.4f, t => { float p = t % 0.05f; return nz.White() * Mathf.Exp(-p * 400); });
                case "splash": return Make(name, 0.9f, t => nz.Pink() * Env(t, 0.01f, 0.25f) + Sin(300 - t * 200, t) * Env(t, 0.01f, 0.1f) * 0.4f);
                case "honk": return Make(name, 0.7f, t => (Sin(300, t) + Sin(600, t) * 0.4f + Sin(900, t) * 0.2f) * Env(t, 0.03f, 0.2f));
                default: return Make(name, 0.2f, t => Sin(440, t) * Env(t, 0.01f, 0.05f));
            }
        }
    }
}
