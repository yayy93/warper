using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Warper.Audio;
using Warper.Core;
using Warper.Data;
using Warper.Geo;
using Warper.Guide;
using Warper.Interaction;
using Warper.Life;
using Warper.Rendering;
using Warper.UI;
using Warper.VR;

namespace Warper.Station
{
    /// <summary>
    /// The holographic globe: turn it with your hand (grip), scale it with both hands, point to probe
    /// what land lies where, click a site pin to plan an expedition. Continents move with the time slider.
    /// </summary>
    public class HoloGlobe : PointerTarget, IGrabTarget
    {
        public GlobeView View { get; private set; }
        public TimePanel TimePanel;
        public ExpeditionPanel Expeditions;
        public float Ma { get; private set; }
        public bool Playing { get; private set; }
        public float PlaySpeed = 14f;   // million years per second

        readonly Dictionary<string, Transform> siteMarkers = new Dictionary<string, Transform>();
        RectTransform tip; Text tipText;
        Text readout;
        Transform holoPedestal; CreatureRig holoAnimal; string holoSpecies;
        float animFrom, animTo, animT = -1, animDur;
        Quaternion? spinTarget;
        const float Radius = 0.5f;

        // grabbing
        readonly List<Hand> grabbing = new List<Hand>();
        Quaternion grabStartHand, grabStartSpin;
        float twoHandStartDist, twoHandStartScale;
        Vector3 dragLast; bool dragging;

        public static HoloGlobe Create(Transform parent, Vector3 at)
        {
            var go = new GameObject("Holo Globe");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            var g = go.AddComponent<HoloGlobe>();
            g.Build();
            return g;
        }

        void Build()
        {
            View = GlobeView.Create(transform, Radius, GlobeView.Style.Hologram, 1, true, true);
            var col = gameObject.AddComponent<SphereCollider>();
            col.isTrigger = true; col.radius = Radius * 1.05f;

            foreach (var site in Catalog.Sites)
            {
                var m = View.AddMarker(site.Lat, site.Lon, new Color(1f, 0.8f, 0.3f), 0.025f, site.Name);
                siteMarkers[site.Id] = m;
                var sc = m.gameObject.AddComponent<SphereCollider>();
                sc.isTrigger = true; sc.radius = 1.2f; sc.center = new Vector3(0, 1.4f, 0);
                var pick = m.gameObject.AddComponent<SitePin>();
                pick.SiteId = site.Id; pick.Globe = this;
            }

            // probe tooltip
            tip = UIKit.Panel(transform, "Probe", new Vector2(360, 110), new Color(0.02f, 0.07f, 0.1f, 0.9f));
            tipText = UIKit.Label(tip, "", 17, new Rect(12, 8, 336, 96));
            tip.gameObject.SetActive(false);

            // time readout floating above the globe
            var rp = UIKit.Panel(transform, "Readout", new Vector2(700, 120), null);
            rp.localPosition = new Vector3(0, Radius + 0.3f, 0);
            readout = UIKit.Label(rp, "", 44, new Rect(0, 0, 700, 120), UIKit.Accent, TextAnchor.MiddleCenter, FontStyle.Bold);
            rp.gameObject.AddComponent<Billboard>();

            // small pedestal for a "representative life" hologram
            holoPedestal = new GameObject("Life hologram").transform;
            holoPedestal.SetParent(transform, false);
            holoPedestal.localPosition = new Vector3(0.72f, -0.55f, 0.25f);
            var pk = new MeshKit();
            pk.Cylinder(new Vector3(0, -0.75f, 0), new Vector3(0, 0, 0), 0.12f, 0.1f, new Color(0.3f, 0.34f, 0.4f), 16, true);
            MeshKit.Spawn("Stand", pk.Build(), Materials.Get(MatKind.Prop), holoPedestal, true);

            SetTime(0);
        }

        // ------------------------------------------------------------------ time

        public void SetTime(float ma, bool fromSlider = false)
        {
            float prev = Ma;
            Ma = ma;
            View.SetTime(ma);
            var period = ma >= 0 ? GeoTimeScale.At(ma).Name : "Future";
            readout.text = ma > 0.0001f ? $"{(ma < 10 ? ma.ToString("0.0") : ma.ToString("0"))} MILLION YEARS AGO\n<size=24>{period}</size>"
                : ma < -0.0001f ? $"+{-ma:0} MILLION YEARS\n<size=24>{PlateModel.Instance.ActiveScenario?.Name ?? "Future"} (scenario)</size>"
                : "PRESENT DAY\n<size=24>Holocene</size>";
            if (TimePanel) TimePanel.OnTimeChanged(ma, fromSlider);
            UpdateLifeHologram(ma);
            if (Playing) Narrate(prev, ma);
        }

        void Narrate(float from, float to)
        {
            foreach (var e in GeoTimeScale.Events)
                if (from > e.Ma && to <= e.Ma) { AIGuide.Say($"{(e.Ma < 10 ? e.Ma.ToString("0.0") : e.Ma.ToString("0"))} million years ago: {e.Label}."); Hud.Toast(e.Label, UIKit.Warn); }
            if (from > 0 && to <= 0) AIGuide.Say("The present day. Keep going, and we're into models of the future - hypotheses, not certainties.");
        }

        public void AnimateTo(float ma, float duration = 2.5f)
        {
            Playing = false;
            animFrom = Ma; animTo = ma; animDur = duration; animT = 0;
        }

        public void Play(bool on)
        {
            Playing = on;
            animT = -1;
            if (on && Ma <= MinMa + 0.5f) SetTime(300);
            if (on) AIGuide.Say("Running the film of Earth's history forward. Watch the continents - and the mountain belts - rise and fall.");
        }

        public float MinMa => PlateModel.Instance.ActiveScenario != null ? -250f : 0f;

        public void FaceSite(SiteDef site)
        {
            // turn the globe so the site's crust faces the player
            var local = View.LocalPoint(site.Lat, site.Lon, Ma).normalized;
            var toPlayer = (ResearchStation.Spawn + Vector3.up * 1.5f - transform.position); toPlayer.y = 0;
            var spinOnlyYaw = Quaternion.FromToRotation(new Vector3(local.x, 0, local.z).normalized, transform.InverseTransformDirection(toPlayer.normalized));
            spinTarget = spinOnlyYaw;
        }

        public void ShowCrustTrail(SiteDef site)
        {
            float to = PlateModel.Instance.ActiveScenario != null && Ma < 0 ? -250f : 0f;
            View.ShowTrail(site.Lat, site.Lon, new Color(1f, 0.85f, 0.35f), 300f, to);
            foreach (var kv in siteMarkers) kv.Value.localScale = Vector3.one * (kv.Key == site.Id ? 0.04f : 0.025f) / Radius;
        }

        void Update()
        {
            float dt = UnityEngine.Time.deltaTime;
            if (animT >= 0)
            {
                animT += dt / animDur;
                float k = Mathf.SmoothStep(0, 1, Mathf.Clamp01(animT));
                SetTime(Mathf.Lerp(animFrom, animTo, k));
                if (animT >= 1) animT = -1;
            }
            else if (Playing)
            {
                float next = Ma - PlaySpeed * dt * (Ma < 10 && Ma > 0 ? 0.35f : 1f);
                if (next <= MinMa) { next = MinMa; Playing = false; if (TimePanel) TimePanel.RefreshPlay(); }
                SetTime(next);
            }
            if (VRInput.Right != null && VRInput.Right.PrimaryDown && WorldState.InStation) { Play(!Playing); if (TimePanel) TimePanel.RefreshPlay(); }

            if (spinTarget.HasValue && grabbing.Count == 0)
            {
                View.Spin.localRotation = Quaternion.Slerp(View.Spin.localRotation, spinTarget.Value, dt * 3f);
                if (Quaternion.Angle(View.Spin.localRotation, spinTarget.Value) < 0.5f) spinTarget = null;
            }
            else if (grabbing.Count == 0 && !dragging) View.Spin.localRotation *= Quaternion.Euler(0, dt * 2f, 0);

            UpdateGrab();
            if (holoAnimal) holoAnimal.Animate(dt, new CreatureRig.Pose { Speed = 0.6f * holoAnimal.StrideLength, MaxSpeed = 1f, Behavior = Behavior.Wandering });
            if (holoAnimal) holoAnimal.transform.localRotation *= Quaternion.Euler(0, dt * 20f, 0);
        }

        // ------------------------------------------------------------------ probe & pointer

        public override void OnHoverExit(Hand hand) { tip.gameObject.SetActive(false); }

        void LateUpdate()
        {
            // probe tooltip for whichever hand points at the globe
            Hand h = Rig.Instance?.Right;
            if (h == null || !(ReferenceEquals(h.Hovered, this)) || !h.HasHit) { if (tip.gameObject.activeSelf && (h == null || !ReferenceEquals(h.Hovered, this))) tip.gameObject.SetActive(false); return; }
            var hit = h.LastHit.point;
            var local = View.Spin.InverseTransformPoint(hit).normalized;
            var paleo = Vec3d.FromUnity(local);
            paleo.ToLatLon(out double plat, out double plon);
            var plate = PlateModel.Instance.LandAtPaleo(paleo, Ma, out var poly, out var modern);
            string text;
            if (plate != null)
            {
                modern.ToLatLon(out double mlat, out double mlon);
                text = $"<b>{poly.Name}</b> <size=14>({plate.Name})</size>\nThen: {GeoText.LatLon(plat, plon)}\nToday: {GeoText.LatLon(mlat, mlon)}";
            }
            else text = $"<b>Ocean</b>\n{GeoText.LatLon(plat, plon)}";
            if (Ma > 20) text += "\n<size=13><color=#ffd166>Longitude is poorly constrained this far back</color></size>";
            tipText.text = text;
            tip.gameObject.SetActive(true);
            tip.position = hit + (Rig.Instance.Head.position - hit).normalized * 0.12f + Vector3.up * 0.1f;
            UIKit.Face(tip, Rig.Instance.Head.position);
        }

        public override void OnPointerDown(Hand hand, RaycastHit hit)
        {
            dragging = true; dragLast = hit.point;
            // probing land in deep time or the future counts as evidence
            var local = View.Spin.InverseTransformPoint(hit.point).normalized;
            var plate = PlateModel.Instance.LandAtPaleo(Vec3d.FromUnity(local), Ma, out _, out _);
            if (plate != null && Ma >= 250f) Journal.Instance.Report(ClueSource.Scan, "globe_pangaea", EraId.Present, null);
            if (Ma <= -150f) Journal.Instance.Report(ClueSource.Scan, "globe_future", EraId.Present, null);
        }

        public override void OnPointerHeld(Hand hand, RaycastHit hit)
        {
            var plane = new Plane(-hand.Aim.forward, transform.position);
            if (!plane.Raycast(hand.AimRay, out float d)) return;
            var p = hand.AimRay.GetPoint(d);
            var right = Vector3.Cross(Vector3.up, (transform.position - Rig.Instance.Head.position).normalized);
            float dx = Vector3.Dot(p - dragLast, right);
            float dy = p.y - dragLast.y;
            View.Spin.Rotate(Vector3.up, -dx / Radius * Mathf.Rad2Deg, Space.World);
            View.Spin.Rotate(right, dy / Radius * Mathf.Rad2Deg * 0.5f, Space.World);
            dragLast = p;
            spinTarget = null;
        }

        public override void OnPointerUp(Hand hand) { dragging = false; }

        // ------------------------------------------------------------------ grabbing (turn by hand, scale with two hands)

        public bool CanGrab(Hand hand, bool distance) => !distance || true;

        public void OnGrab(Hand hand)
        {
            if (!grabbing.Contains(hand)) grabbing.Add(hand);
            spinTarget = null;
            BeginGrab();
            AudioHub.PlayUI("hover", 0.3f);
        }

        public void OnRelease(Hand hand) { grabbing.Remove(hand); BeginGrab(); }

        void BeginGrab()
        {
            if (grabbing.Count == 1) { grabStartHand = grabbing[0].Grip.rotation; grabStartSpin = View.Spin.rotation; }
            if (grabbing.Count == 2) { twoHandStartDist = Vector3.Distance(grabbing[0].Grip.position, grabbing[1].Grip.position); twoHandStartScale = transform.localScale.x; }
        }

        void UpdateGrab()
        {
            if (grabbing.Count == 1)
            {
                var delta = grabbing[0].Grip.rotation * Quaternion.Inverse(grabStartHand);
                View.Spin.rotation = delta * grabStartSpin;
            }
            else if (grabbing.Count == 2)
            {
                float d = Vector3.Distance(grabbing[0].Grip.position, grabbing[1].Grip.position);
                float s = Mathf.Clamp(twoHandStartScale * d / Mathf.Max(0.05f, twoHandStartDist), 0.6f, 1.8f);
                transform.localScale = Vector3.one * s;
            }
        }

        // ------------------------------------------------------------------ life hologram

        void UpdateLifeHologram(float ma)
        {
            var id = Catalog.RepresentativeAt(ma);
            if (id == holoSpecies) return;
            holoSpecies = id;
            if (holoAnimal) Destroy(holoAnimal.gameObject);
            holoAnimal = null;
            var sp = id != null ? Catalog.GetSpecies(id) : null;
            if (sp == null) return;
            var mat = Materials.Instance(MatKind.Holo, WarpSlot.None, new Color(0.5f, 1f, 0.9f));
            mat.SetFloat("_Fresnel", 0.8f);
            holoAnimal = CreatureBuilder.Build(sp.Body, mat, "Hologram " + sp.Name, 3, false);
            holoAnimal.transform.SetParent(holoPedestal, false);
            var b = holoAnimal.MeshBounds;
            float size = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            float s = 0.32f / Mathf.Max(0.01f, size);
            holoAnimal.transform.localScale = Vector3.one * s;
            holoAnimal.transform.localPosition = new Vector3(0, sp.Body.Kind == BodyKind.Insect || sp.Body.Kind == BodyKind.Flyer ? 0.15f : 0.01f, 0);
        }

        public string SpeciesOnDisplay => holoSpecies;
    }

    /// <summary>Pointer target on a site pin.</summary>
    public class SitePin : PointerTarget
    {
        public string SiteId;
        public HoloGlobe Globe;
        public override void OnHoverEnter(Hand hand) => Hud.Progress(Catalog.Site(SiteId).Name + " - click to plan an expedition", 0);
        public override void OnPointerDown(Hand hand, RaycastHit hit) => Globe.Expeditions.SelectSite(SiteId);
    }

    public class Billboard : MonoBehaviour
    {
        void LateUpdate() { if (Rig.Instance) UIKit.Face(transform, Rig.Instance.Head.position); }
    }
}
