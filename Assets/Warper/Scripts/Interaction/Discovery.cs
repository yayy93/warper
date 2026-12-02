using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Warper.Audio;
using Warper.Core;
using Warper.Data;
using Warper.Guide;
using Warper.Life;
using Warper.Rendering;
using Warper.UI;
using Warper.VR;
using Warper.World;

namespace Warper.Interaction
{
    /// <summary>Point and hold the trigger to scan a creature, plant or rock.</summary>
    public class Scannable : PointerTarget
    {
        public SpeciesDef Species;
        public ScanInfo Info;
        public string ExtraReportId;   // e.g. "globe_pangaea"
        float progress;
        bool scanning;
        const float ScanTime = 1.3f;

        public string Title => Species != null ? Species.Name : Info?.Title ?? "Unknown";
        public string Id => Species != null ? Species.Id : Info?.Id;
        public bool Scanned => Journal.Instance.Has(Species != null ? "species:" + Species.Id : "scan:" + Info?.Id);

        public override void OnHoverEnter(Hand hand) { if (!VRInput.Desktop) Hud.Progress(Scanned ? $"{Title} - hold trigger to review" : "Unknown - hold trigger to scan", 0); }

        public override void OnPointerDown(Hand hand, RaycastHit hit)
        {
            scanning = true;
            progress = Scanned ? ScanTime * 0.6f : 0;
            hand.Scanning = true;
            AudioHub.PlayUI("scan", 0.35f);
        }

        public override void OnPointerHeld(Hand hand, RaycastHit hit)
        {
            if (!scanning) return;
            progress += Time.deltaTime;
            Hud.Progress($"Scanning {(Scanned ? Title : "...")}", progress / ScanTime);
            if (Time.frameCount % 6 == 0) hand.Haptic(0.12f, 0.02f);
            if (progress >= ScanTime) { scanning = false; hand.Scanning = false; Complete(hand); }
        }

        public override void OnPointerUp(Hand hand) { scanning = false; hand.Scanning = false; }

        void Complete(Hand hand)
        {
            AudioHub.PlayUI("scandone", 0.6f);
            hand.Haptic(0.5f, 0.08f);
            var at = transform.position + Vector3.up * 0.5f;
            if (Species != null)
            {
                bool first = !Journal.Instance.Has("species:" + Species.Id);
                Journal.Instance.ReportSpecies(Species, WorldState.Era, WorldState.SiteId);
                InfoCard.ShowSpecies(Species, at, first);
                if (first) AIGuide.Say(Species.Facts[0]);
            }
            else if (Info != null)
            {
                bool revealed = !string.IsNullOrEmpty(Info.RevealClue) && Journal.Instance.HasClue(Info.RevealClue);
                Journal.Instance.ReportScan(Info.Id, WorldState.Era, WorldState.SiteId, Info.Title);
                if (revealed) Journal.Instance.ReportScan(Info.Id + "_identified", WorldState.Era, WorldState.SiteId, Info.RevealTitle);
                InfoCard.ShowScan(Info, revealed, at);
            }
            if (!string.IsNullOrEmpty(ExtraReportId)) Journal.Instance.Report(ClueSource.Scan, ExtraReportId, WorldState.Era, WorldState.SiteId);
        }
    }

    /// <summary>A fossil, specimen or rock sample: grip to collect (works at a distance too).</summary>
    public class Collectible : PointerTarget, IGrabTarget
    {
        public ItemDef Item;
        Transform beacon;
        Hand holder;
        bool collected;

        public static Collectible Spawn(ItemDef item, Transform parent, Vector3 at, WarpSlot slot, int seed)
        {
            var go = new GameObject("Item " + item.Id);
            go.transform.SetParent(parent, false);
            go.transform.position = at + Vector3.up * 0.12f;
            go.transform.rotation = Quaternion.Euler(0, seed * 37 % 360, 0);
            var kit = Props.ItemMesh(item, seed);
            MeshKit.Spawn("Mesh", kit.Build(item.Id), Materials.Get(MatKind.Prop, slot), go.transform, true);
            var col = go.AddComponent<SphereCollider>();
            col.isTrigger = true; col.radius = 0.25f;
            var c = go.AddComponent<Collectible>();
            c.Item = item;
            // beacon: a faint vertical shaft visible from afar, so finds reward exploration
            var bk = new MeshKit();
            var colr = item.Kind == ItemKind.Fossil ? new Color(1f, 0.75f, 0.3f, 0.5f) : item.Kind == ItemKind.Specimen ? new Color(0.4f, 1f, 0.6f, 0.5f) : new Color(0.4f, 0.8f, 1f, 0.5f);
            bk.Cylinder(Vector3.zero, new Vector3(0, 5f, 0), 0.05f, 0.01f, colr, 6, false);
            bk.Ellipsoid(Vector3.zero, new Vector3(0.35f, 0.02f, 0.35f), colr, 12, 3);
            c.beacon = MeshKit.Spawn("Beacon", bk.Build(), Materials.Get(MatKind.Holo, slot), go.transform, false).transform;
            return c;
        }

        void Update()
        {
            if (beacon && !collected) beacon.localScale = Vector3.one * (0.9f + 0.1f * Mathf.Sin(Time.time * 3f));
            if (holder != null)
            {
                transform.position = Vector3.Lerp(transform.position, holder.Grip.position + holder.Grip.forward * 0.08f, Time.deltaTime * 14f);
                transform.rotation = Quaternion.Slerp(transform.rotation, holder.Grip.rotation, Time.deltaTime * 10f);
            }
        }

        public override void OnHoverEnter(Hand hand) => Hud.Progress($"{Item.Name} - grip to collect", 0);
        public override void OnPointerDown(Hand hand, RaycastHit hit) { if (!collected) { OnGrab(hand); StartCoroutine(AutoStow(hand)); } }

        public bool CanGrab(Hand hand, bool distance) => !collected || holder == null;

        public void OnGrab(Hand hand)
        {
            holder = hand;
            if (beacon) beacon.gameObject.SetActive(false);
            if (collected) return;
            collected = true;
            AudioHub.PlayUI("collect", 0.6f);
            Journal.Instance.ReportCollect(Item, WorldState.Era, WorldState.SiteId);
            InfoCard.ShowItem(Item, transform.position);
        }

        public void OnRelease(Hand hand)
        {
            holder = null;
            StartCoroutine(Stow());
        }

        IEnumerator AutoStow(Hand hand)
        {
            yield return new WaitForSeconds(1.2f);
            if (holder == hand) { hand.ForceRelease(this); OnRelease(hand); }
        }

        IEnumerator Stow()
        {
            var start = transform.localScale;
            for (float t = 0; t < 0.35f; t += Time.deltaTime)
            {
                transform.localScale = start * (1 - t / 0.35f);
                yield return null;
            }
            Destroy(gameObject);
        }
    }

    /// <summary>A waypoint that registers when the player walks to it (e.g. the end of a footprint trail).</summary>
    public class ReachMarker : MonoBehaviour
    {
        public string Id, Label;
        bool reached;
        Transform pillar;

        public static ReachMarker Spawn(ReachDef def, Transform parent, Vector3 at, WarpSlot slot)
        {
            var go = new GameObject("Marker " + def.Id);
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            var k = new MeshKit();
            var c = new Color(1f, 0.85f, 0.4f, 0.6f);
            for (int i = 0; i < 20; i++)
            {
                float a0 = i / 20f * Mathf.PI * 2, a1 = (i + 1) / 20f * Mathf.PI * 2;
                k.Cylinder(new Vector3(Mathf.Cos(a0), 0.05f, Mathf.Sin(a0)) * 1.2f, new Vector3(Mathf.Cos(a1), 0.05f, Mathf.Sin(a1)) * 1.2f, 0.03f, 0.03f, c, 4, false);
            }
            k.Cylinder(Vector3.zero, new Vector3(0, 3f, 0), 0.04f, 0.02f, c, 5, false);
            var m = go.AddComponent<ReachMarker>();
            m.Id = def.Id; m.Label = def.Label;
            m.pillar = MeshKit.Spawn("Ring", k.Build(), Materials.Get(MatKind.Holo, slot), go.transform, false).transform;
            return m;
        }

        void Update()
        {
            if (reached || Rig.Instance == null) return;
            var head = Rig.Instance.Head.position;
            var d = new Vector2(head.x - transform.position.x, head.z - transform.position.z).magnitude;
            if (d < 2f)
            {
                reached = true;
                AudioHub.PlayUI("clue", 0.4f);
                Hud.Toast("Reached: " + Label, UIKit.Warn);
                Journal.Instance.ReportReach(Id, WorldState.Era, WorldState.SiteId);
                pillar.gameObject.SetActive(false);
            }
        }
    }

    /// <summary>
    /// Studying behaviour: keep an animal in view for a few seconds while it does something, and the
    /// observation is logged. Needs no button - just watch.
    /// </summary>
    public class BehaviorObserver : MonoBehaviour
    {
        public static BehaviorObserver Instance { get; private set; }
        public IList<Creature> Creatures;
        readonly Dictionary<string, float> watched = new Dictionary<string, float>();
        const float Needed = 5f;
        float tick;

        public static void Create(Transform parent)
        {
            var go = new GameObject("Behavior Observer");
            go.transform.SetParent(parent, false);
            Instance = go.AddComponent<BehaviorObserver>();
        }

        void Update()
        {
            if (Creatures == null || Rig.Instance == null || WorldState.InStation) return;
            tick += Time.deltaTime;
            if (tick < 0.2f) return;
            float dt = tick; tick = 0;
            var head = Rig.Instance.Head;
            string best = null; float bestProgress = 0; string bestLabel = null;
            foreach (var c in Creatures)
            {
                if (c == null || c.Current == Behavior.None || c.Current == Behavior.Resting || c.Current == Behavior.Fleeing) continue;
                var to = c.transform.position + Vector3.up * c.Rig.Plan.HipHeight * c.Scale - head.position;
                float dist = to.magnitude;
                float range = 12f + c.Rig.Plan.BodyLength * c.Scale * 4f;
                if (dist > range || Vector3.Angle(head.forward, to) > 18f) continue;
                string key = $"{c.Species.Id}:{c.Current}";
                if (Journal.Instance.Has("behavior:" + key)) continue;
                watched.TryGetValue(key, out float t);
                t += dt;
                watched[key] = t;
                if (t >= Needed)
                {
                    watched.Remove(key);
                    AudioHub.PlayUI("clue", 0.35f);
                    Journal.Instance.ReportObserve(c.Species.Id, c.Current, WorldState.Era, WorldState.SiteId);
                    Hud.Toast($"Behaviour logged: {c.Species.Name} - {Journal.Pretty(c.Current)}", UIKit.Good);
                    continue;
                }
                if (t / Needed > bestProgress) { bestProgress = t / Needed; best = key; bestLabel = $"Observing {c.Species.Name}: {Journal.Pretty(c.Current)}"; }
            }
            if (best != null) Hud.Progress(bestLabel, bestProgress);
        }
    }
}
