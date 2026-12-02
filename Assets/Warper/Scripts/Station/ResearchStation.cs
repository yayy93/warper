using UnityEngine;
using Warper.Geo;
using Warper.Interaction;
using Warper.Rendering;

namespace Warper.Station
{
    /// <summary>
    /// Chronos Station: an orbital research deck overlooking Earth, with the holographic globe at its
    /// centre and consoles for time, expeditions, the journal and quizzes.
    /// </summary>
    public class ResearchStation : MonoBehaviour, IGround
    {
        public static ResearchStation Instance { get; private set; }
        public HoloGlobe Globe { get; private set; }
        public TimePanel Time { get; private set; }
        public ExpeditionPanel Expeditions { get; private set; }
        public static readonly Vector3 Spawn = new Vector3(0, 0, -1.7f);
        GlobeView earth;
        const float DeckRadius = 6.2f;

        public static ResearchStation Create()
        {
            var go = new GameObject("Chronos Station");
            Instance = go.AddComponent<ResearchStation>();
            Instance.Build();
            return Instance;
        }

        public float GroundHeight(float x, float z) => 0;
        public bool CanStand(float x, float z) { float r2 = x * x + z * z; return r2 < DeckRadius * DeckRadius && r2 > 0.75f * 0.75f; }
        public Vector3 ClampToArea(Vector3 p)
        {
            var v = new Vector2(p.x, p.z);
            if (v.magnitude > DeckRadius) v = v.normalized * DeckRadius;
            return new Vector3(v.x, p.y, v.y);
        }

        void Build()
        {
            var metal = new Color(0.22f, 0.25f, 0.3f);
            var trim = new Color(0.35f, 0.4f, 0.46f);
            var kit = new MeshKit();
            // deck: concentric floor plates
            for (int ring = 0; ring < 4; ring++)
            {
                float r0 = ring * 2f, r1 = ring * 2f + 2f;
                int seg = 48;
                for (int i = 0; i < seg; i++)
                {
                    float a0 = i / (float)seg * Mathf.PI * 2, a1 = (i + 1) / (float)seg * Mathf.PI * 2;
                    var c = (i + ring) % 2 == 0 ? metal : metal * 1.08f;
                    var p0 = new Vector3(Mathf.Cos(a0) * r0, 0, Mathf.Sin(a0) * r0); var p1 = new Vector3(Mathf.Cos(a1) * r0, 0, Mathf.Sin(a1) * r0);
                    var p2 = new Vector3(Mathf.Cos(a1) * r1, 0, Mathf.Sin(a1) * r1); var p3 = new Vector3(Mathf.Cos(a0) * r1, 0, Mathf.Sin(a0) * r1);
                    int s = kit.Add(p0, Vector3.up, c); kit.Add(p1, Vector3.up, c); kit.Add(p2, Vector3.up, c); kit.Add(p3, Vector3.up, c);
                    kit.Tri(s, s + 2, s + 1); kit.Tri(s, s + 3, s + 2);
                }
            }
            kit.Cylinder(new Vector3(0, -0.3f, 0), new Vector3(0, 0, 0), 8.2f, 8.2f, metal * 0.7f, 48, true);
            // low wall and pillars with a window band all round
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * Mathf.PI * 2;
                var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                kit.Box(dir * 7.4f + Vector3.up * 0.45f, new Vector3(0.4f, 0.9f, 3.9f), trim, Quaternion.LookRotation(Vector3.Cross(dir, Vector3.up)));
                kit.Box(dir * 7.5f + Vector3.up * 2.5f, new Vector3(0.35f, 5f, 0.35f), trim);
                kit.Box(dir * 7.5f + Vector3.up * 5.1f, new Vector3(0.5f, 0.3f, 4f), trim, Quaternion.LookRotation(Vector3.Cross(dir, Vector3.up)));
            }
            // globe pedestal
            kit.Cylinder(Vector3.zero, new Vector3(0, 0.55f, 0), 0.55f, 0.35f, trim, 24, true);
            kit.Cylinder(new Vector3(0, 0.55f, 0), new Vector3(0, 0.62f, 0), 0.42f, 0.42f, metal, 24, true);
            MeshKit.Spawn("Deck", kit.Build("Deck"), Materials.Get(MatKind.Prop), transform, true);

            // glowing floor rings
            var gk = new MeshKit();
            foreach (float r in new[] { 0.9f, 2.4f, 4.4f, 6.3f })
                for (int i = 0; i < 64; i++)
                {
                    float a0 = i / 64f * Mathf.PI * 2, a1 = (i + 1) / 64f * Mathf.PI * 2;
                    gk.Cylinder(new Vector3(Mathf.Cos(a0) * r, 0.01f, Mathf.Sin(a0) * r), new Vector3(Mathf.Cos(a1) * r, 0.01f, Mathf.Sin(a1) * r), 0.012f, 0.012f, new Color(0.1f, 0.5f, 0.7f), 3, false);
                }
            // projector ring on the pedestal
            for (int i = 0; i < 48; i++)
            {
                float a0 = i / 48f * Mathf.PI * 2, a1 = (i + 1) / 48f * Mathf.PI * 2;
                gk.Cylinder(new Vector3(Mathf.Cos(a0) * 0.4f, 0.63f, Mathf.Sin(a0) * 0.4f), new Vector3(Mathf.Cos(a1) * 0.4f, 0.63f, Mathf.Sin(a1) * 0.4f), 0.01f, 0.01f, new Color(0.3f, 0.9f, 1f), 3, false);
            }
            MeshKit.Spawn("Light rings", gk.Build(), Materials.Get(MatKind.Holo), transform, false);

            BuildSpace();

            Globe = HoloGlobe.Create(transform, new Vector3(0, 1.3f, 0));
            Time = TimePanel.Create(transform, new Vector3(-1.2f, 1.28f, -0.55f), Globe);
            Expeditions = ExpeditionPanel.Create(transform, new Vector3(1.2f, 1.28f, -0.55f), Globe);
            Warper.UI.UIKit.Face(Time.transform, Spawn + Vector3.up * 1.5f);
            Warper.UI.UIKit.Face(Expeditions.transform, Spawn + Vector3.up * 1.5f);
            Globe.TimePanel = Time;
            Globe.Expeditions = Expeditions;
        }

        void BuildSpace()
        {
            // Earth below and ahead, as seen from orbit
            earth = GlobeView.Create(transform, 55f, GlobeView.Style.Realistic, 1, false, false);
            earth.transform.localPosition = new Vector3(0, -48f, 90f);
            earth.transform.localRotation = Quaternion.Euler(-20, 160, 0);
            // stars
            var sk = new MeshKit();
            var r = new System.Random(4);
            for (int i = 0; i < 1600; i++)
            {
                var d = new Vector3((float)r.NextDouble() * 2 - 1, (float)r.NextDouble() * 2 - 1, (float)r.NextDouble() * 2 - 1).normalized;
                float b = 0.3f + (float)r.NextDouble() * 0.7f;
                var c = Color.Lerp(new Color(0.7f, 0.8f, 1f), new Color(1f, 0.9f, 0.75f), (float)r.NextDouble()) * b;
                var p = d * 600f;
                var t1 = Vector3.Cross(d, Vector3.up).normalized; if (t1.sqrMagnitude < 0.1f) t1 = Vector3.right;
                var t2 = Vector3.Cross(d, t1);
                float s = 0.6f + (float)r.NextDouble() * 1.4f;
                int k = sk.Add(p - t1 * s - t2 * s, -d, c, new Vector2(0, 0)); sk.Add(p + t1 * s - t2 * s, -d, c, new Vector2(1, 0));
                sk.Add(p + t1 * s + t2 * s, -d, c, new Vector2(1, 1)); sk.Add(p - t1 * s + t2 * s, -d, c, new Vector2(0, 1));
                sk.Quad(k, k + 1, k + 2, k + 3);
            }
            var starMat = new Material(Materials.Get(MatKind.Particle));
            var stars = MeshKit.Spawn("Stars", sk.Build("Stars"), starMat, transform, false);
            stars.GetComponent<MeshRenderer>().bounds = new Bounds(Vector3.zero, Vector3.one * 1300f);
            // the Sun
            var sun = new MeshKit();
            sun.Ellipsoid(Vector3.zero, Vector3.one * 12f, new Color(1f, 0.95f, 0.8f), 16, 10);
            var sunGo = MeshKit.Spawn("Sun disc", sun.Build(), Materials.Get(MatKind.Holo), transform, false);
            sunGo.transform.position = Quaternion.Euler(25, -60, 0) * Vector3.back * 500f;
        }

        void Update()
        {
            if (earth) earth.Spin.localRotation *= Quaternion.Euler(0, UnityEngine.Time.deltaTime * 0.6f, 0);
        }
    }
}
