using UnityEngine;
using Warper.Audio;
using Warper.Core;
using Warper.Data;
using Warper.Guide;
using Warper.Rendering;
using Warper.UI;

namespace Warper.World
{
    /// <summary>
    /// Dynamic hazard for the oxygen-rich coal forest: a wildfire front sweeps towards the player.
    /// The way out is the Temporal Anchor - shift to a safer era. (Fossil charcoal shows such fires
    /// were common 300 Ma.) Starts at a random time each visit; if it reaches you, the Anchor pulls you out.
    /// </summary>
    public class Wildfire : MonoBehaviour
    {
        public EnvironmentLayer Layer;
        public static bool Active { get; private set; }
        float startAt, distance = 80f;
        Vector2 dir;
        bool started, warned, warned2;
        ParticleSystem flames, smoke;
        AudioSource roar;

        void Start()
        {
            startAt = Time.time + Random.Range(110f, 170f);
            float a = Random.value * Mathf.PI * 2;
            dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        }

        void OnDestroy()
        {
            if (Active && started) Journal.Instance.ReportReach("wildfire_escape", EraId.Pangaea, WorldState.SiteId);
            Active = false;
        }

        void Update()
        {
            if (Layer == null || WorldState.Layer != Layer.Def) return;
            if (!started)
            {
                if (Time.time < startAt) return;
                started = true; Active = true;
                Build();
                AIGuide.Say("Smoke on the horizon. With oxygen this high, fires spread fast - even through damp forest.", true);
            }
            distance -= Time.deltaTime * 1.1f;
            var head = Layer.PlayerPosition;
            var front = new Vector3(head.x, 0, head.z) + new Vector3(dir.x, 0, dir.y) * distance;
            front.y = Layer.Height(front.x, front.z);
            transform.position = front;
            transform.rotation = Quaternion.LookRotation(new Vector3(-dir.x, 0, -dir.y));
            if (roar) roar.volume = Mathf.Clamp01(1f - distance / 80f);

            if (!warned && distance < 45f)
            {
                warned = true;
                Hud.Toast("WILDFIRE APPROACHING - use the Temporal Anchor to shift eras", UIKit.Bad);
                AIGuide.Say("The fire is heading our way. Open the Temporal Anchor and shift to a safer era - we can come back later.", true);
            }
            if (!warned2 && distance < 18f)
            {
                warned2 = true;
                AIGuide.Say("Temporal stability dropping. I'll pull us out if it reaches you!", true);
            }
            if (distance < 4f)
            {
                enabled = false;
                Active = false;
                Director.Instance.EmergencyWarp("The wildfire reached you - the Anchor made an emergency shift to the present.");
            }
        }

        void Build()
        {
            flames = Emitter("Flames", new Color(1f, 0.55f, 0.15f, 1f), MatKind.Particle, 400, 0.9f, 1.5f, 3f, 1.2f);
            smoke = Emitter("Smoke", new Color(0.25f, 0.22f, 0.2f, 0.45f), MatKind.ParticleAlpha, 250, 3f, 6f, 8f, 3.5f);
            roar = gameObject.AddComponent<AudioSource>();
            roar.clip = AudioHub.Instance.Clip("fire"); roar.loop = true; roar.spatialBlend = 0.6f; roar.volume = 0; roar.Play();
        }

        ParticleSystem Emitter(string name, Color c, MatKind mat, int max, float size, float speed, float life, float rise)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = max; main.startLifetime = life; main.startSpeed = speed; main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size * 1.4f);
            main.startColor = c; main.gravityModifier = -0.05f * rise;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(70, 0.5f, 2); shape.rotation = new Vector3(-90, 0, 0);
            var em = ps.emission; em.rateOverTime = max / life;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(c, 0), new GradientColorKey(c * 0.6f, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(c.a, 0.15f), new GradientAlphaKey(0, 1) });
            col.color = g;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = Materials.Get(mat, Layer.Slot);
            ps.Play();
            return ps;
        }
    }
}
