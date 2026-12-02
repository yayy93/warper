using System.Collections;
using UnityEngine;
using Warper.Audio;
using Warper.Data;
using Warper.Guide;
using Warper.Interaction;
using Warper.Rendering;
using Warper.Station;
using Warper.UI;
using Warper.VR;
using Warper.World;

namespace Warper.Core
{
    /// <summary>
    /// Runs the experience: the station, portal travel (time tunnel), and in-place Temporal Anchor
    /// warps between eras of the same crust. During a warp the destination era is built in the
    /// background with its own material slot; a circular front expands from the player, revealing the
    /// new era inside and clipping the old one outside. Sound changes first, then sky and light, then
    /// the ground under you, then the far horizon. The view never moves, which keeps it comfortable.
    /// </summary>
    public class Director : MonoBehaviour
    {
        public static Director Instance { get; private set; }

        public ResearchStation Station { get; private set; }
        public EnvironmentLayer Layer { get; private set; }
        public bool Busy { get; private set; }
        public float Stability { get; private set; } = 1f;

        WarpSlot nextSlot = WarpSlot.A;
        static readonly Color WaveEdge = new Color(0.35f, 0.9f, 1f);
        const float StabilityMinutes = 14f;

        public static Director Create()
        {
            var go = new GameObject("Director");
            Instance = go.AddComponent<Director>();
            BehaviorObserver.Create(go.transform);
            return Instance;
        }

        IEnumerator Start()
        {
            Station = ResearchStation.Create();
            Sky.Apply(Sky.Space());
            AudioHub.SetAmbience(new[] { "hum" }, 1f, 0.35f);
            HookJournal();
            yield return null;
            var rig = Rig.Instance;
            rig.Ground = Station;
            rig.PlaceFeet(ResearchStation.Spawn, 0f);
            WorldState.InStation = true;
            yield return new WaitForSeconds(0.8f);
            AIGuide.SayAll(new[]
            {
                "Welcome to Chronos Station. I'm ARIA, your research assistant.",
                "The hologram in front of you is Earth. Grip it to turn it; point at any land to see where that rock is today.",
                "Drag the time slider - or press A - and watch the continents move through 300 million years, and on into possible futures.",
                "Choose an expedition on the right console, step through the portal, and use your Temporal Anchor - X on your left controller - to follow that crust through time.",
            });
            Net.BackendClient.SyncProgress();
        }

        void HookJournal()
        {
            var j = Journal.Instance;
            j.ClueFound += (c, m) =>
            {
                AudioHub.PlayUI("clue", 0.5f);
                Hud.Toast($"New evidence - {m.Title}\n<size=18>{c.Learned}</size>", UIKit.Warn);
                if (j.CanConclude(m) && !j.IsSolved(m) && j.CluesFound(m) == m.CluesNeeded)
                    AIGuide.Say($"You have enough evidence to draw a conclusion about \"{m.Question}\" Open your journal (Y) when you're ready.");
            };
            j.LeadAdded += l => Hud.Toast("New lead: " + l.Text, UIKit.Accent);
            j.Discovered += (title, detail) => Hud.Toast($"Discovered: {title}", UIKit.Good);
            j.Concluded += (m, h) => { if (h.Correct) Net.BackendClient.SyncProgress(); };
        }

        // ------------------------------------------------------------------ travel via the portal

        public void TravelTo(SiteDef site, EraId era)
        {
            if (Busy || site == null || site.Layer(era) == null) return;
            StartCoroutine(TravelRoutine(site, era));
        }

        public void BeginJourney()
        {
            var first = Catalog.Expeditions[0];
            AIGuide.Say("The journey begins: 300 million years ago, in the coal forests of Pangaea. When you're ready, choose NEXT EXPEDITION on your Anchor and time will carry you forward.", true);
            TravelTo(Catalog.Site(first.SiteId), first.Era);
        }

        public void NextExpedition()
        {
            var list = Catalog.Expeditions;
            int idx = list.FindIndex(e => e.SiteId == WorldState.SiteId && e.Era == WorldState.Era);
            if (idx < 0) idx = list.FindIndex(e => e.SiteId == WorldState.SiteId);
            var next = list[(idx + 1) % list.Count];
            TravelTo(Catalog.Site(next.SiteId), next.Era);
        }

        IEnumerator TravelRoutine(SiteDef site, EraId era)
        {
            Busy = true;
            var rig = Rig.Instance;
            TemporalAnchor.Instance.SetOpen(false);
            InfoCard.Instance.Hide();
            float fromMa = WorldState.InStation ? Station.Globe.Ma : Catalog.Era(WorldState.Era).Ma;
            float toMa = Catalog.Era(era).Ma;
            AudioHub.PlayUI("warpcharge", 0.6f);
            yield return rig.FadeTo(1, 0.6f, new Color(0.7f, 0.95f, 1f));

            // leave the current place
            Station.gameObject.SetActive(false);
            if (Layer != null) { Destroy(Layer.gameObject); Layer = null; }
            rig.Ground = null;
            Sky.Apply(Sky.Space());

            // tunnel while the destination builds in the background
            var slot = TakeSlot();
            Materials.SetSlotSide(slot, 0);
            EnvironmentLayer built = null;
            int visit = NextVisit(site, era);
            var tunnel = TimeTunnel.Create(fromMa, toMa, site);
            StartCoroutine(rig.FadeTo(0, 0.5f));
            var build = StartCoroutine(EnvironmentLayer.Build(site, site.Layer(era), slot, visit, l => built = l));
            AudioHub.SetAmbience(new[] { "tunnel" }, 1f, 0.5f);
            yield return tunnel.Run();
            while (built == null) yield return null;
            yield return rig.FadeTo(1, 0.35f, Color.white);
            Destroy(tunnel.gameObject);

            Arrive(built);
            rig.PlaceFeet(new Vector3(0, built.Terrain.SpawnHeight, 0), 0f);
            yield return rig.FadeTo(0, 1.0f, Color.white);
            AIGuide.SayAll(built.Def.Arrival, true);
            Busy = false;
        }

        void Arrive(EnvironmentLayer layer)
        {
            Layer = layer;
            layer.SetUIVisible(true);
            WorldState.InStation = false;
            WorldState.Site = layer.Site;
            WorldState.Era = layer.Def.Era;
            WorldState.Layer = layer.Def;
            Rig.Instance.Ground = layer;
            Sky.Apply(Sky.FromLayer(layer.Def, layer.Weather));
            AudioHub.SetAmbience(layer.AmbienceBeds(), 2f);
            BehaviorObserver.Instance.Creatures = layer.Creatures;
            Journal.Instance.ReportVisit(layer.Site.Id, layer.Def.Era);
            TemporalAnchor.Instance.Rebuild();
            if (layer.Weather != Weather.Clear) Hud.Toast($"Conditions: {layer.Weather.ToString().ToLower()}", UIKit.TextDim);
        }

        WarpSlot TakeSlot()
        {
            var s = nextSlot;
            nextSlot = nextSlot == WarpSlot.A ? WarpSlot.B : WarpSlot.A;
            return s;
        }

        int NextVisit(SiteDef site, EraId era)
        {
            string key = $"warper.visits.{site.Id}.{era}";
            int v = PlayerPrefs.GetInt(key, 0) + 1;
            PlayerPrefs.SetInt(key, v);
            return v;
        }

        // ------------------------------------------------------------------ in-place Temporal Anchor warp

        public void WarpTo(EraId era)
        {
            if (Busy || Layer == null || era == WorldState.Era) return;
            var def = Layer.Site.Layer(era);
            if (def == null) return;
            StartCoroutine(WarpRoutine(def));
        }

        public void EmergencyWarp(string message)
        {
            if (Busy) return;
            AIGuide.Say(message, true);
            Hud.Toast(message, UIKit.Bad, true);
            if (Layer != null && Layer.Site.Layer(EraId.Present) != null && WorldState.Era != EraId.Present) WarpTo(EraId.Present);
            else ReturnToStation();
        }

        IEnumerator WarpRoutine(LayerDef def)
        {
            Busy = true;
            var rig = Rig.Instance;
            var old = Layer;
            var oldSlot = old.Slot;
            var newSlot = oldSlot == WarpSlot.A ? WarpSlot.B : WarpSlot.A;
            nextSlot = oldSlot;
            var center = rig.Head.position;
            var eraInfo = Catalog.Era(def.Era);

            AIGuide.Say($"Temporal shift: {(def.Era == EraId.Present ? "the present day" : def.Era == Catalog.FutureEra ? "250 million years into the future" : GeoTimeLabel(eraInfo.Ma))}. Hold still.", true);
            AudioHub.PlayUI("warpcharge", 0.7f);

            // new era is fully clipped (radius 0) while it builds
            Materials.SetWarp(center, 0f, WaveEdge);
            Materials.SetSlotSide(newSlot, 1f);
            Materials.SetSlotSide(oldSlot, -1f);
            EnvironmentLayer built = null;
            yield return EnvironmentLayer.Build(old.Site, def, newSlot, NextVisit(old.Site, def.Era), l => built = l);
            built.SetUIVisible(false);
            old.SetUIVisible(false);
            var ring = WaveRing.Create(center);

            // sound first
            AudioHub.SetAmbience(built.AmbienceBeds(), 1.4f);
            AudioHub.PlayUI("warpwave", 0.8f);
            var skyFrom = Sky.Current;
            var skyTo = Sky.FromLayer(def, built.Weather);
            bool switched = false;
            const float duration = 5.5f, maxRadius = 900f;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                float k = t / duration;
                float r = maxRadius * Mathf.Pow(k, 2.4f) + k * 2f;
                Materials.SetWarp(center, r, WaveEdge);
                ring.SetRadius(r, k);
                Sky.Apply(Sky.Lerp(skyFrom, skyTo, Mathf.SmoothStep(0, 1, Mathf.Clamp01(k * 1.8f - 0.1f))));
                if (!switched && r > 1.2f)
                {
                    switched = true;
                    rig.Ground = built;
                    WorldState.Era = def.Era; WorldState.Layer = def;
                    BehaviorObserver.Instance.Creatures = built.Creatures;
                    // safe ground: never leave the player standing in water or on a cliff
                    var feet = rig.Head.position;
                    if (!built.Terrain.IsSafe(feet.x, feet.z))
                    {
                        var safe = built.Terrain.FindSafe(feet);
                        yield return rig.FadeTo(1, 0.12f);
                        rig.PlaceFeet(safe);
                        yield return rig.FadeTo(0, 0.2f);
                        Hud.Toast("The Anchor moved you to safe ground", UIKit.TextDim);
                    }
                }
                yield return null;
            }
            Destroy(ring.gameObject);
            Destroy(old.gameObject);
            Materials.SetSlotSide(newSlot, 0f);
            Materials.SetSlotSide(oldSlot, 0f);
            Materials.SetWarp(center, 1e6f, WaveEdge);
            Arrive(built);
            if (def.Era == EraId.Present) Stability = Mathf.Max(Stability, 0.35f);
            Hud.Toast($"Temporal destination reached: {(def.Era == EraId.Present ? "present day" : def.Era == Catalog.FutureEra ? "+250 million years (model)" : GeoTimeLabel(eraInfo.Ma))}", UIKit.Accent, true);
            AIGuide.SayAll(def.Arrival);
            Busy = false;
        }

        static string GeoTimeLabel(float ma) => ma < 10 ? $"{ma:0.0} million years ago" : $"{ma:0} million years ago";

        // ------------------------------------------------------------------ back to the station

        public void ReturnToStation()
        {
            if (Busy) return;
            StartCoroutine(ReturnRoutine());
        }

        IEnumerator ReturnRoutine()
        {
            Busy = true;
            var rig = Rig.Instance;
            TemporalAnchor.Instance.SetOpen(false);
            InfoCard.Instance.Hide();
            float fromMa = Catalog.Era(WorldState.Era).Ma;
            yield return rig.FadeTo(1, 0.5f, new Color(0.7f, 0.95f, 1f));
            if (Layer != null) { Destroy(Layer.gameObject); Layer = null; }
            rig.Ground = null;
            Sky.Apply(Sky.Space());
            var tunnel = TimeTunnel.Create(fromMa, 0, null, 4f);
            AudioHub.SetAmbience(new[] { "tunnel" }, 1f, 0.5f);
            StartCoroutine(rig.FadeTo(0, 0.4f));
            yield return tunnel.Run();
            yield return rig.FadeTo(1, 0.3f, Color.white);
            Destroy(tunnel.gameObject);
            Station.gameObject.SetActive(true);
            WorldState.InStation = true; WorldState.Site = null; WorldState.Layer = null; WorldState.Era = EraId.Present;
            rig.Ground = Station;
            rig.PlaceFeet(ResearchStation.Spawn, 0f);
            AudioHub.SetAmbience(new[] { "hum" }, 1.5f, 0.35f);
            Stability = 1f;
            TemporalAnchor.Instance.Rebuild();
            yield return rig.FadeTo(0, 0.8f, Color.white);
            AIGuide.Say("Welcome back to Chronos Station. Your journal has everything you found.", true);
            Net.BackendClient.SyncProgress();
            Busy = false;
        }

        // ------------------------------------------------------------------ stability & nearby discoveries

        void Update()
        {
            if (WorldState.InStation || Busy || Layer == null) return;
            float dt = Time.deltaTime;
            if (WorldState.Era == EraId.Present) Stability = Mathf.Min(1f, Stability + dt / 60f);
            else Stability -= dt / (StabilityMinutes * 60f) * (Wildfire.Active ? 3f : 1f);
            if (Stability < 0.2f && Stability + dt / (StabilityMinutes * 60f) >= 0.2f) AIGuide.Say("Temporal stability is getting low. Shift back to the present soon to recharge the Anchor.", true);
            if (Stability <= 0f)
            {
                Stability = 0.3f;
                EmergencyWarp("Temporal stability exhausted - returning you to the present. Nothing you found is lost.");
            }
        }

        public string NearbySummary()
        {
            if (Layer == null) return "";
            var head = Rig.Instance.Head.position;
            int species = 0; var seen = new System.Collections.Generic.HashSet<string>();
            foreach (var c in Layer.Creatures)
            {
                if (c == null || seen.Contains(c.Species.Id)) continue;
                if (Journal.Instance.Has("species:" + c.Species.Id)) continue;
                if ((c.transform.position - head).sqrMagnitude < 70f * 70f) { species++; seen.Add(c.Species.Id); }
            }
            int items = 0; float nearest = float.MaxValue; Vector3 nearestPos = Vector3.zero;
            foreach (var it in Layer.Items)
            {
                if (it == null) continue;
                float d = Vector3.Distance(it.transform.position, head);
                if (d < 70f) items++;
                if (d < nearest) { nearest = d; nearestPos = it.transform.position; }
            }
            int points = 0;
            foreach (var s in Layer.ScanPoints) if (s != null && !s.Scanned) points++;
            string dir = "";
            if (nearest < float.MaxValue)
            {
                var v = nearestPos - head;
                float ang = Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;
                string[] compass = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
                dir = $" (nearest {nearest:0} m {compass[Mathf.RoundToInt(((ang + 360) % 360) / 45f) % 8]})";
            }
            return $"NEARBY: {species} unscanned species · {items} finds{dir} · {points} features to scan";
        }
    }

    /// <summary>The visible edge of a time warp: a glowing wall expanding from the Anchor.</summary>
    public class WaveRing : MonoBehaviour
    {
        Material mat;
        public static WaveRing Create(Vector3 center)
        {
            var go = new GameObject("Warp front");
            go.transform.position = new Vector3(center.x, center.y - 30f, center.z);
            var k = new MeshKit();
            int seg = 96;
            for (int i = 0; i < seg; i++)
            {
                float a0 = i / (float)seg * Mathf.PI * 2, a1 = (i + 1) / (float)seg * Mathf.PI * 2;
                var p0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)); var p1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                var c0 = new Color(0.4f, 0.9f, 1f, 1f); var c1 = new Color(0.4f, 0.9f, 1f, 0f);
                int s = k.Add(p0, -p0, c0, new Vector2(0, 0)); k.Add(p1, -p1, c0, new Vector2(1, 0)); k.Add(p1 + Vector3.up, -p1, c1, new Vector2(1, 1)); k.Add(p0 + Vector3.up, -p0, c1, new Vector2(0, 1));
                k.Quad(s, s + 1, s + 2, s + 3);
            }
            var w = go.AddComponent<WaveRing>();
            w.mat = new Material(Materials.Get(MatKind.HoloAlpha));
            w.mat.SetFloat("_Fresnel", 0);
            MeshKit.Spawn("Wall", k.Build(), w.mat, go.transform, false);
            return w;
        }

        public void SetRadius(float r, float k)
        {
            transform.localScale = new Vector3(Mathf.Max(0.01f, r), 60f, Mathf.Max(0.01f, r));
            mat.SetColor("_Color", new Color(0.5f, 0.95f, 1f, Mathf.Lerp(0.55f, 0f, k)));
        }

        void OnDestroy() { if (mat) Destroy(mat); }
    }
}
