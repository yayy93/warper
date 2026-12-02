using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Warper.Data;
using Warper.Geo;
using Warper.Guide;
using Warper.Rendering;
using Warper.UI;
using Warper.VR;

namespace Warper.World
{
    /// <summary>
    /// Portal travel: streaks of light rush past while a globe in front of you replays the continents
    /// moving between the two times, with milestone callouts along the way.
    /// </summary>
    public class TimeTunnel : MonoBehaviour
    {
        float from, to, duration;
        SiteDef site;
        GlobeView globe;
        Text counter, callout;
        Transform follow;

        public static TimeTunnel Create(float fromMa, float toMa, SiteDef site, float? duration = null)
        {
            var go = new GameObject("Time Tunnel");
            var t = go.AddComponent<TimeTunnel>();
            t.from = fromMa; t.to = toMa; t.site = site;
            t.duration = duration ?? Mathf.Clamp(5f + Mathf.Abs(fromMa - toMa) / 50f, 5f, 10f);
            t.Build();
            return t;
        }

        void Build()
        {
            var head = Rig.Instance.Head;
            var fwd = head.forward; fwd.y = 0; fwd.Normalize();
            transform.position = head.position;
            transform.rotation = Quaternion.LookRotation(fwd);
            follow = head;

            // streaks
            var ps = gameObject.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = 1.6f; main.startSpeed = 0; main.maxParticles = 1500;
            main.startSize = 0.03f;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.3f, 0.8f, 1f, 1f), new Color(0.8f, 0.4f, 1f, 1f));
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Circle; shape.radius = 3.5f; shape.radiusThickness = 0.2f;
            shape.position = new Vector3(0, 0, 40); shape.rotation = Vector3.zero;
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.Local;
            vel.x = new ParticleSystem.MinMaxCurve(0); vel.y = new ParticleSystem.MinMaxCurve(0); vel.z = new ParticleSystem.MinMaxCurve(-50f);
            var em = ps.emission; em.rateOverTime = 800;
            var r = GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.06f; r.lengthScale = 2f;
            r.sharedMaterial = Materials.Get(MatKind.Particle);
            ps.Play();

            globe = GlobeView.Create(transform, 0.35f, GlobeView.Style.Hologram, 2, true, true);
            globe.transform.localPosition = new Vector3(0, -0.15f, 1.4f);
            if (site != null)
            {
                globe.AddMarker(site.Lat, site.Lon, new Color(1f, 0.8f, 0.3f), 0.03f);
                globe.ShowTrail(site.Lat, site.Lon, new Color(1f, 0.85f, 0.35f), Mathf.Max(from, to), Mathf.Min(from, to));
            }
            var p = UIKit.Panel(transform, "Counter", new Vector2(900, 260), null);
            p.localPosition = new Vector3(0, 0.42f, 1.6f);
            counter = UIKit.Label(p, "", 60, new Rect(0, 0, 900, 150), UIKit.Accent, TextAnchor.MiddleCenter, FontStyle.Bold);
            callout = UIKit.Label(p, "", 26, new Rect(0, 150, 900, 110), UIKit.Warn, TextAnchor.UpperCenter);
        }

        public IEnumerator Run()
        {
            float last = from;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0, 1, t / duration);
                float ma = Mathf.Lerp(from, to, k);
                globe.SetTime(ma);
                globe.Spin.localRotation *= Quaternion.Euler(0, Time.deltaTime * 25f, 0);
                if (site != null) globe.Spin.localRotation = Quaternion.Slerp(globe.Spin.localRotation, FaceRotation(ma), Time.deltaTime * 2f);
                counter.text = ma > 0.05f ? $"{(ma < 10 ? ma.ToString("0.0") : ma.ToString("0"))} MILLION YEARS AGO" : ma < -0.05f ? $"+{-ma:0} MILLION YEARS" : "PRESENT DAY";
                foreach (var e in GeoTimeScale.Events)
                    if ((last > e.Ma && ma <= e.Ma) || (last < e.Ma && ma >= e.Ma)) callout.text = e.Label;
                last = ma;
                yield return null;
            }
        }

        Quaternion FaceRotation(float ma)
        {
            var local = globe.LocalPoint(site.Lat, site.Lon, ma).normalized;
            return Quaternion.FromToRotation(local, Vector3.back);
        }

        void LateUpdate()
        {
            if (follow == null) return;
            transform.position = follow.position;
        }
    }
}
