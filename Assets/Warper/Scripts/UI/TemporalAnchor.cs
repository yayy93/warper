using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Warper.Audio;
using Warper.Core;
using Warper.Data;
using Warper.Geo;
using Warper.VR;
using Warper.World;

namespace Warper.UI
{
    /// <summary>
    /// The Temporal Anchor: a wrist device (left hand, X button / Tab) with a timeline dial of the eras
    /// available at this piece of crust, atmospheric readings, the crust's position then and now,
    /// temporal stability, nearby discoveries and the field journal.
    /// </summary>
    public class TemporalAnchor : MonoBehaviour
    {
        public static TemporalAnchor Instance { get; private set; }
        public bool Open { get; private set; }

        RectTransform root, anchorPage;
        Text header, eraText, airText, crustText, nearText, stabilityText, leadText;
        Image stabilityFill;
        readonly List<VRButton> dial = new List<VRButton>();
        readonly List<GameObject> dialItems = new List<GameObject>();
        VRButton tabAnchor, tabJournal, presentBtn, stationBtn, nextBtn;
        JournalView journal;
        GlobeView mini;
        float refreshTimer;
        const float Scale = 0.42f;

        public static void Create()
        {
            var go = new GameObject("Temporal Anchor");
            Instance = go.AddComponent<TemporalAnchor>();
            Instance.Build();
            Instance.SetOpen(false);
        }

        void Build()
        {
            root = UIKit.Panel(transform, "Anchor", new Vector2(680, 600), new Color(0.02f, 0.05f, 0.08f, 0.92f));
            root.localScale = Vector3.one * 0.001f * Scale;
            UIKit.Label(root, "TEMPORAL ANCHOR", 22, new Rect(20, 14, 320, 30), UIKit.Accent, TextAnchor.UpperLeft, FontStyle.Bold);
            tabAnchor = UIKit.Button(root, "ANCHOR", new Rect(360, 10, 150, 38), () => ShowJournal(false), 17);
            tabJournal = UIKit.Button(root, "JOURNAL", new Rect(516, 10, 150, 38), () => ShowJournal(true), 17);

            anchorPage = UIKit.Rect(root, "Anchor page", new Rect(0, 56, 680, 544));
            header = UIKit.Label(anchorPage, "", 17, new Rect(20, 0, 640, 24), UIKit.TextDim);
            eraText = UIKit.Label(anchorPage, "", 30, new Rect(20, 24, 640, 70), UIKit.Text, TextAnchor.UpperLeft, FontStyle.Bold);
            UIKit.Label(anchorPage, "TIMELINE DIAL", 13, new Rect(20, 100, 300, 18), UIKit.TextDim, TextAnchor.UpperLeft, FontStyle.Bold);
            airText = UIKit.Label(anchorPage, "", 15, new Rect(20, 214, 420, 110));
            crustText = UIKit.Label(anchorPage, "", 15, new Rect(20, 324, 420, 60));
            UIKit.Label(anchorPage, "TEMPORAL STABILITY", 13, new Rect(20, 390, 200, 18), UIKit.TextDim, TextAnchor.UpperLeft, FontStyle.Bold);
            UIKit.Box(anchorPage, new Color(1, 1, 1, 0.08f), new Rect(20, 410, 400, 16));
            stabilityFill = UIKit.Box(anchorPage, UIKit.Good, new Rect(20, 410, 400, 16));
            stabilityText = UIKit.Label(anchorPage, "", 14, new Rect(430, 406, 100, 22), UIKit.Text);
            nearText = UIKit.Label(anchorPage, "", 14, new Rect(20, 432, 640, 40), UIKit.Warn);
            leadText = UIKit.Label(anchorPage, "", 14, new Rect(20, 470, 640, 22), UIKit.Accent);
            presentBtn = UIKit.Button(anchorPage, "RETURN TO PRESENT", new Rect(20, 496, 230, 44), () => Director.Instance.WarpTo(EraId.Present), 16);
            stationBtn = UIKit.Button(anchorPage, "STATION", new Rect(258, 496, 150, 44), () => Director.Instance.ReturnToStation(), 16);
            nextBtn = UIKit.Button(anchorPage, "NEXT EXPEDITION >", new Rect(416, 496, 244, 44), () => Director.Instance.NextExpedition(), 16);

            journal = JournalView.Build(root, new Rect(20, 60, 640, 520));
            journal.gameObject.SetActive(false);

            mini = GlobeView.Create(transform, 0.055f, GlobeView.Style.Hologram, 3, false, true);
            mini.transform.localPosition = new Vector3(0.09f, -0.005f, -0.03f) * (Scale / 0.42f);
        }

        void ShowJournal(bool j)
        {
            anchorPage.gameObject.SetActive(!j);
            journal.gameObject.SetActive(j);
            mini.gameObject.SetActive(!j && !WorldState.InStation);
            tabAnchor.Selected = !j; tabJournal.Selected = j;
            tabAnchor.Refresh(); tabJournal.Refresh();
            if (j) journal.Refresh();
        }

        public void SetOpen(bool open, bool journalTab = false)
        {
            Open = open;
            root.gameObject.SetActive(open);
            mini.gameObject.SetActive(open && !journalTab && !WorldState.InStation);
            if (!open) return;
            AudioHub.PlayUI("hover", 0.4f);
            ShowJournal(journalTab);
            Rebuild();
            Place(true);
            if (!WorldState.InStation) Journal.Instance.ReportAtmosphere(WorldState.Era, WorldState.SiteId);
        }

        /// <summary>Rebuilds the dial when the site or era changes.</summary>
        public void Rebuild()
        {
            foreach (var g in dialItems) if (g) Destroy(g);
            dialItems.Clear(); dial.Clear();
            var site = WorldState.Site;
            if (WorldState.InStation || site == null)
            {
                header.text = "Docked at Chronos Station";
                eraText.text = "Choose an expedition\n<size=18>at the globe console</size>";
                airText.text = ""; crustText.text = ""; nearText.text = ""; stabilityText.text = "100%";
                stabilityFill.rectTransform.sizeDelta = new Vector2(400, 16);
                presentBtn.gameObject.SetActive(false); stationBtn.gameObject.SetActive(false); nextBtn.gameObject.SetActive(false);
                return;
            }
            presentBtn.gameObject.SetActive(WorldState.Era != EraId.Present && site.Layer(EraId.Present) != null);
            stationBtn.gameObject.SetActive(true);
            nextBtn.gameObject.SetActive(true);

            var layers = new List<LayerDef>(site.Layers);
            layers.Sort((a, b) => Catalog.Era(b.Era).Ma.CompareTo(Catalog.Era(a.Era).Ma));
            // eras laid out along an arc, oldest on the left - a dial you "turn" by selecting
            for (int i = 0; i < layers.Count; i++)
            {
                var l = layers[i];
                float t = layers.Count == 1 ? 0.5f : i / (float)(layers.Count - 1);
                float ang = Mathf.Lerp(-60, 60, t) * Mathf.Deg2Rad;
                float cx = 330 + Mathf.Sin(ang) * 260, cy = 120 + (1 - Mathf.Cos(ang)) * 60;
                var e = Catalog.Era(l.Era);
                string label = l.Era == EraId.Present ? "TODAY" : l.Era == Catalog.FutureEra ? "+250 Myr" : $"{e.Ma:0} Ma";
                var b = UIKit.Button(anchorPage, label, new Rect(cx - 70, cy + 20, 140, 46), () => Director.Instance.WarpTo(l.Era), 18);
                b.Selected = l.Era == WorldState.Era;
                if (b.Selected) b.SelectedColor = new Color(0.8f, 0.55f, 0.15f, 1f);
                b.Refresh();
                dial.Add(b); dialItems.Add(b.gameObject);
            }
            var eraInfo = Catalog.Era(WorldState.Era);
            header.text = $"{site.Name}, {site.Region} · {WorldState.Layer?.Name}";
            eraText.text = (WorldState.Era == EraId.Present ? "PRESENT DAY" : WorldState.Era == Catalog.FutureEra ? "+250 MILLION YEARS (MODEL)" : $"{eraInfo.Ma:0} MILLION YEARS AGO") + $"\n<size=18>{eraInfo.Period}</size>";
            var air = eraInfo.Air;
            airText.text = $"<b>ATMOSPHERE</b>\nO₂ {air.O2}\nCO₂ {air.CO2}\nTemp {air.Temp}\nSea level {air.SeaLevel}";
            airText.text = airText.text.Replace("₂", "2");
            PlateModel.Instance.PaleoPosition(site.Lat, site.Lon, eraInfo.Ma, out double plat, out double plon);
            crustText.text = $"<b>THIS CRUST</b>  then {GeoText.LatLon(plat, plon)}  ·  today {GeoText.LatLon(site.Lat, site.Lon)}\n{UIKit.ConfidenceText(WorldState.Layer != null ? WorldState.Layer.Confidence : Confidence.Medium)}";
            mini.SetTime(eraInfo.Ma);
            mini.ShowTrail(site.Lat, site.Lon, new Color(1f, 0.8f, 0.3f), 300f, WorldState.Era == Catalog.FutureEra ? -250f : 0f);
        }

        void Place(bool snap)
        {
            var rig = Rig.Instance;
            if (rig == null) return;
            var head = rig.Head;
            Vector3 pos; Quaternion rot;
            if (VRInput.Desktop)
            {
                pos = head.position + head.forward * 0.42f + head.up * -0.02f;
                rot = Quaternion.LookRotation(head.forward, head.up);
            }
            else
            {
                var hand = rig.Left.Wrist;
                pos = hand.position + Vector3.up * 0.16f + (head.position - hand.position).normalized * -0.02f;
                var look = pos - head.position;
                rot = Quaternion.LookRotation(look, Vector3.up);
            }
            if (snap) { transform.position = pos; transform.rotation = rot; }
            else
            {
                transform.position = Vector3.Lerp(transform.position, pos, Time.deltaTime * 12f);
                transform.rotation = Quaternion.Slerp(transform.rotation, rot, Time.deltaTime * 10f);
            }
        }

        void Update()
        {
            var l = VRInput.Left;
            if (l != null)
            {
                if (l.PrimaryDown) SetOpen(!Open);
                if (l.SecondaryDown) { if (Open && journal.gameObject.activeSelf) SetOpen(false); else SetOpen(true, true); }
            }
            if (!Open) return;
            Place(false);
            refreshTimer -= Time.deltaTime;
            if (refreshTimer > 0) return;
            refreshTimer = 0.5f;
            if (WorldState.InStation) return;
            float s = Director.Instance.Stability;
            stabilityFill.rectTransform.sizeDelta = new Vector2(400 * s, 16);
            stabilityFill.color = s > 0.5f ? UIKit.Good : s > 0.2f ? UIKit.Warn : UIKit.Bad;
            stabilityText.text = $"{s * 100:0}%";
            nearText.text = Director.Instance.NearbySummary();
            var tracked = Journal.Instance.Tracked;
            leadText.text = tracked != null ? "Tracking: " + tracked.Text : "";
        }
    }
}
