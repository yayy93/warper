using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Warper.Core;
using Warper.Data;
using Warper.Geo;
using Warper.Guide;
using Warper.UI;

namespace Warper.Station
{
    /// <summary>
    /// Geological time console: a holographic slider over the official period colours, a life ribbon
    /// showing which groups exist, a chapter narrative, play/pause, era jumps, future scenarios, and a
    /// zoom into the human story.
    /// </summary>
    public class TimePanel : MonoBehaviour
    {
        HoloGlobe globe;
        RectTransform root;
        VRSlider slider;
        Text chapterTitle, chapterText, alive;
        VRButton playBtn, zoomBtn;
        readonly List<VRButton> scenarioBtns = new List<VRButton>();
        readonly List<(Image img, Catalog.LifeBand band)> ribbons = new List<(Image, Catalog.LifeBand)>();
        RectTransform strip, humanStrip;
        bool human;
        const float W = 760, H = 640, SX = 30, SW = 700;
        const float DeepMax = 300f, DeepMin = -250f, HumanMax = 7f;

        public static TimePanel Create(Transform parent, Vector3 at, HoloGlobe globe)
        {
            var go = new GameObject("Time Console");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            var p = go.AddComponent<TimePanel>();
            p.globe = globe;
            p.Build();
            return p;
        }

        float ToValue(float ma) => human ? Mathf.InverseLerp(HumanMax, 0, ma) : Mathf.InverseLerp(DeepMax, DeepMin, ma);
        float ToMa(float v) => human ? Mathf.Lerp(HumanMax, 0, v) : Mathf.Lerp(DeepMax, DeepMin, v);

        void Build()
        {
            root = UIKit.Panel(transform, "Time", new Vector2(W, H), UIKit.PanelBg);
            UIKit.Label(root, "GEOLOGICAL TIME", 26, new Rect(24, 14, 400, 34), UIKit.Accent, TextAnchor.UpperLeft, FontStyle.Bold);
            UIKit.Label(root, "Drag the slider - or press A / Space to play", 16, new Rect(360, 20, 380, 24), UIKit.TextDim, TextAnchor.UpperRight);

            // period strip (deep time)
            strip = UIKit.Rect(root, "Periods", new Rect(SX, 60, SW, 40));
            foreach (var p in GeoTimeScale.Periods)
            {
                float x0 = Mathf.InverseLerp(DeepMax, DeepMin, Mathf.Min(p.Start, DeepMax)) * SW, x1 = Mathf.InverseLerp(DeepMax, DeepMin, p.End) * SW;
                if (x1 <= 0) continue;
                x0 = Mathf.Max(0, x0);
                UIKit.Box(strip, new Color(p.Color.r, p.Color.g, p.Color.b, 0.85f), new Rect(x0, 0, x1 - x0, 40));
                if (x1 - x0 > 50) UIKit.Label(strip, p.Name, 13, new Rect(x0 + 3, 2, x1 - x0 - 4, 36), new Color(0.05f, 0.05f, 0.05f), TextAnchor.MiddleCenter, FontStyle.Bold);
            }
            float now = Mathf.InverseLerp(DeepMax, DeepMin, 0) * SW;
            UIKit.Box(strip, new Color(0.35f, 0.2f, 0.5f, 0.6f), new Rect(now, 0, SW - now, 40));
            UIKit.Label(strip, "FUTURE (models)", 13, new Rect(now + 4, 2, SW - now - 8, 36), UIKit.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            foreach (var e in GeoTimeScale.Events)
            {
                float x = Mathf.InverseLerp(DeepMax, DeepMin, e.Ma) * SW;
                UIKit.Box(strip, new Color(1, 1, 1, 0.7f), new Rect(x - 1, 32, 2, 8));
            }
            // human-story strip
            humanStrip = UIKit.Rect(root, "Human story", new Rect(SX, 60, SW, 40));
            UIKit.Box(humanStrip, new Color(0.9f, 0.8f, 0.4f, 0.5f), new Rect(0, 0, SW, 40));
            foreach (var c in Catalog.HumanStory)
            {
                float x = Mathf.InverseLerp(HumanMax, 0, c.Start) * SW;
                UIKit.Box(humanStrip, Color.white, new Rect(x - 1, 0, 2, 40));
                UIKit.Label(humanStrip, c.Title.Split(' ')[0], 12, new Rect(x + 3, 2, 110, 36), new Color(0.1f, 0.1f, 0.1f), TextAnchor.MiddleLeft, FontStyle.Bold);
            }
            humanStrip.gameObject.SetActive(false);

            slider = UIKit.Slider(root, new Rect(SX, 104, SW, 34), v => globe.SetTime(ToMa(v), true));

            // life ribbon
            float y = 150;
            UIKit.Label(root, "LIFE", 14, new Rect(SX, y - 2, 60, 20), UIKit.TextDim, TextAnchor.UpperLeft, FontStyle.Bold);
            foreach (var band in Catalog.LifeBands)
            {
                float x0 = Mathf.InverseLerp(DeepMax, DeepMin, band.From) * SW, x1 = Mathf.InverseLerp(DeepMax, DeepMin, band.To) * SW;
                var img = UIKit.Box(root, band.Color * 0.6f, new Rect(SX + x0, y + 18, Mathf.Max(3, x1 - x0), 12));
                UIKit.Label(root, band.Name, 12, new Rect(SX + x0 + 4, y + 16, 200, 16), new Color(0.05f, 0.05f, 0.05f));
                ribbons.Add((img, band));
                y += 16;
            }
            alive = UIKit.Label(root, "", 15, new Rect(SX, y + 22, SW, 22), UIKit.Good);

            chapterTitle = UIKit.Label(root, "", 22, new Rect(SX, 318, SW, 30), UIKit.Warn, TextAnchor.UpperLeft, FontStyle.Bold);
            chapterText = UIKit.Label(root, "", 17, new Rect(SX, 350, SW, 130));

            // controls
            float by = 492;
            playBtn = UIKit.Button(root, "PLAY", new Rect(SX, by, 120, 50), () => { globe.Play(!globe.Playing); RefreshPlay(); }, 20);
            UIKit.Button(root, "300 Ma", new Rect(SX + 130, by, 90, 50), () => globe.AnimateTo(300), 17);
            UIKit.Button(root, "230", new Rect(SX + 226, by, 70, 50), () => globe.AnimateTo(230), 17);
            UIKit.Button(root, "150", new Rect(SX + 302, by, 70, 50), () => globe.AnimateTo(150), 17);
            UIKit.Button(root, "50", new Rect(SX + 378, by, 60, 50), () => globe.AnimateTo(50), 17);
            UIKit.Button(root, "3", new Rect(SX + 444, by, 50, 50), () => globe.AnimateTo(3), 17);
            UIKit.Button(root, "Now", new Rect(SX + 500, by, 70, 50), () => globe.AnimateTo(0), 17);
            zoomBtn = UIKit.Button(root, "Human story", new Rect(SX + 576, by, 124, 50), ToggleHuman, 15);

            UIKit.Label(root, "FUTURE SCENARIO:", 14, new Rect(SX, 556, 150, 50), UIKit.TextDim, TextAnchor.MiddleLeft, FontStyle.Bold);
            float sx = SX + 150;
            foreach (var sc in PlateModel.Instance.Scenarios)
            {
                var s = sc;
                var b = UIKit.Button(root, sc.Name, new Rect(sx, 558, 180, 44), () => SetScenario(s), 15);
                scenarioBtns.Add(b);
                sx += 186;
            }
            var saved = PlateModel.Instance.GetScenario(Journal.Instance.Data.scenario);
            if (saved != null) PlateModel.Instance.ActiveScenario = saved;
            RefreshScenarios();
        }

        void SetScenario(PlateModel.Scenario s)
        {
            PlateModel.Instance.ActiveScenario = s;
            Journal.Instance.Data.scenario = s.Id;
            Journal.Instance.Persist();
            RefreshScenarios();
            AIGuide.Say($"{s.Name}: {s.Blurb} This is one hypothesis among several.", true);
            if (globe.Ma > -50) globe.AnimateTo(-250, 4f); else { float m = globe.Ma; globe.SetTime(m + 0.001f); globe.SetTime(m); }
            if (Expeditions != null) Expeditions.RefreshTrail();
        }
        public ExpeditionPanel Expeditions => globe.Expeditions;

        void RefreshScenarios()
        {
            for (int i = 0; i < scenarioBtns.Count; i++) { scenarioBtns[i].Selected = PlateModel.Instance.Scenarios[i] == PlateModel.Instance.ActiveScenario; scenarioBtns[i].Refresh(); }
        }

        void ToggleHuman()
        {
            human = !human;
            strip.gameObject.SetActive(!human);
            humanStrip.gameObject.SetActive(human);
            zoomBtn.SetText(human ? "Deep time" : "Human story");
            foreach (var r in ribbons) r.img.transform.parent.gameObject.SetActive(true);
            if (human) { globe.AnimateTo(3.2f, 2f); AIGuide.Say("The last seven million years: not a straight line from ape to human, but a branching bush of relatives."); }
            OnTimeChanged(globe.Ma, false);
        }

        public void RefreshPlay() { playBtn.SetText(globe.Playing ? "PAUSE" : "PLAY"); playBtn.Selected = globe.Playing; playBtn.Refresh(); }

        public void OnTimeChanged(float ma, bool fromSlider)
        {
            if (!fromSlider && !slider.Dragging) slider.SetValue(ToValue(ma));
            var ch = Catalog.ChapterAt(ma, human && ma <= HumanMax);
            chapterTitle.text = ch.Title;
            chapterText.text = ch.Text;
            var names = new List<string>();
            foreach (var r in ribbons)
            {
                bool on = ma <= r.band.From && ma >= r.band.To;
                r.img.color = on ? r.band.Color : r.band.Color * 0.35f;
                if (on) names.Add(r.band.Name);
            }
            alive.text = ma < 0 ? "Future life: not predicted" : names.Count > 0 ? "Alive now: " + string.Join(" · ", names) : "";
        }

        void Update() { if (playBtn && (playBtn.Selected != globe.Playing)) RefreshPlay(); }
    }

    /// <summary>
    /// Expedition console: pick a site (or click its pin on the globe) and a starting era, see what the
    /// reconstruction is based on, then step through the portal. Also hosts the journal and quizzes.
    /// </summary>
    public class ExpeditionPanel : MonoBehaviour
    {
        HoloGlobe globe;
        RectTransform root, page;
        readonly List<GameObject> pageItems = new List<GameObject>();
        readonly List<VRButton> tabs = new List<VRButton>();
        SiteDef site;
        EraId era = EraId.Pangaea;
        int tab;
        JournalView journal; QuizView quiz;
        const float W = 760, H = 640;

        public static ExpeditionPanel Create(Transform parent, Vector3 at, HoloGlobe globe)
        {
            var go = new GameObject("Expedition Console");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            var p = go.AddComponent<ExpeditionPanel>();
            p.globe = globe;
            p.Build();
            return p;
        }

        void Build()
        {
            root = UIKit.Panel(transform, "Expeditions", new Vector2(W, H), UIKit.PanelBg);
            string[] names = { "EXPEDITIONS", "JOURNAL", "QUIZ", "SETTINGS" };
            for (int i = 0; i < names.Length; i++)
            {
                int t = i;
                tabs.Add(UIKit.Button(root, names[i], new Rect(20 + i * 182, 14, 176, 44), () => SetTab(t), 18));
            }
            page = UIKit.Rect(root, "Page", new Rect(20, 70, 720, 560));
            journal = JournalView.Build(page, new Rect(40, 0, 640, 540));
            quiz = QuizView.Build(page, new Rect(40, 0, 640, 540));
            SetTab(0);
        }

        void SetTab(int t)
        {
            tab = t;
            for (int i = 0; i < tabs.Count; i++) { tabs[i].Selected = i == t; tabs[i].Refresh(); }
            journal.gameObject.SetActive(t == 1);
            quiz.gameObject.SetActive(t == 2);
            if (t == 1) journal.Refresh();
            if (t == 2) quiz.ShowMenu();
            RebuildPage();
        }

        T Add<T>(T c) where T : Component { pageItems.Add(c.gameObject); return c; }

        void RebuildPage()
        {
            foreach (var g in pageItems) if (g) Destroy(g);
            pageItems.Clear();
            if (tab == 0) BuildExpeditions();
            if (tab == 3) BuildSettings();
        }

        public void SelectSite(string id, EraId? startEra = null)
        {
            site = Catalog.Site(id);
            if (startEra.HasValue) era = startEra.Value;
            else
            {
                var ex = Catalog.Expeditions.Find(e => e.SiteId == id);
                era = ex != null ? ex.Era : site.Layers[0].Era;
            }
            if (site.Layer(era) == null) era = site.Layers[0].Era;
            globe.FaceSite(site);
            globe.ShowCrustTrail(site);
            globe.AnimateTo(Catalog.Era(era).Ma);
            if (tab != 0) SetTab(0); else RebuildPage();
            var layer = site.Layer(era);
            AIGuide.Say($"{site.Name}, {site.Region}. The gold line traces where this piece of crust travelled over 300 million years.", true);
        }

        public void RefreshTrail() { if (site != null) globe.ShowCrustTrail(site); }

        void BuildExpeditions()
        {
            // expedition list
            float y = 0;
            foreach (var e in Catalog.Expeditions)
            {
                var ex = e;
                bool done = Journal.Instance.Data.completedExpeditions.Contains(Catalog.Era(e.Era).Key);
                var b = Add(UIKit.Button(page, $"{e.Number}  {e.Title}{(done ? "  (solved)" : "")}", new Rect(0, y, 300, 46), () => SelectSite(ex.SiteId, ex.Era), 15));
                b.Label.alignment = TextAnchor.MiddleLeft;
                b.Selected = site != null && site.Id == e.SiteId && era == e.Era;
                b.Refresh();
                y += 50;
            }
            Add(UIKit.Button(page, "BEGIN JOURNEY  (1 > 5)", new Rect(0, y + 10, 300, 50), () => Director.Instance.BeginJourney(), 16));

            float x = 318, w = 400;
            if (site == null)
            {
                Add(UIKit.Label(page, "Choose an expedition, or point at a gold pin on the globe.\n\nTurn the globe with your grip. Pull with both hands to scale it. Point at land to see where it is today.", 19, new Rect(x, 0, w, 300), UIKit.TextDim));
                return;
            }
            var layer = site.Layer(era);
            var info = Catalog.Era(era);
            PlateModel.Instance.PaleoPosition(site.Lat, site.Lon, info.Ma, out double plat, out double plon);
            Add(UIKit.Label(page, site.Name, 28, new Rect(x, 0, w, 36), UIKit.Accent, TextAnchor.UpperLeft, FontStyle.Bold));
            Add(UIKit.Label(page, $"{site.Region} · today {GeoText.LatLon(site.Lat, site.Lon)}", 15, new Rect(x, 36, w, 22), UIKit.TextDim));
            Add(UIKit.Label(page, "ARRIVE IN:", 14, new Rect(x, 64, w, 20), UIKit.TextDim, TextAnchor.UpperLeft, FontStyle.Bold));
            float bx = x;
            foreach (var l in site.Layers)
            {
                var ll = l;
                var e = Catalog.Era(l.Era);
                string label = l.Era == EraId.Present ? "Today" : l.Era == Catalog.FutureEra ? "+250 Myr" : $"{e.Ma:0} Ma";
                var b = Add(UIKit.Button(page, label, new Rect(bx, 86, 96, 40), () => { era = ll.Era; globe.AnimateTo(Catalog.Era(era).Ma); RebuildPage(); }, 16));
                b.Selected = l.Era == era; b.Refresh();
                bx += 100;
            }
            Add(UIKit.Label(page, $"<b>{layer.Name}</b> · {info.Period}\nThen at {GeoText.LatLon(plat, plon)} (paleo-position)", 16, new Rect(x, 134, w, 44)));
            Add(UIKit.Label(page, info.Summary, 16, new Rect(x, 180, w, 100)));
            Add(UIKit.Label(page, UIKit.ConfidenceText(layer.Confidence) + "\n<size=14>" + layer.ConfidenceNote + "</size>", 15, new Rect(x, 282, w, 80)));
            if (!string.IsNullOrEmpty(layer.Evidence)) Add(UIKit.Label(page, "<b>Evidence:</b> " + layer.Evidence, 14, new Rect(x, 362, w, 70), UIKit.TextDim));
            var travel = Add(UIKit.Button(page, "STEP THROUGH THE PORTAL", new Rect(x, 450, w, 64), () => Director.Instance.TravelTo(site, era), 22));
            travel.Normal = new Color(0.1f, 0.45f, 0.35f, 1f); travel.Refresh();
        }

        void BuildSettings()
        {
            float y = 0;
            Add(UIKit.Label(page, "CONTROLS", 18, new Rect(0, y, 700, 26), UIKit.Accent, TextAnchor.UpperLeft, FontStyle.Bold)); y += 30;
            Add(UIKit.Label(page,
                "Quest:  Left stick move (click to run) · Right stick snap-turn · Push right stick forward to teleport\n" +
                "Trigger: point, click, hold to scan · Grip: grab samples, turn the globe (both grips to scale)\n" +
                "X: Temporal Anchor · Y: Journal · A: play time (station) · B: close card\n\n" +
                "Desktop:  WASD move · Hold right mouse to look · Left click = trigger · F = grab · Q/E turn\n" +
                "Hold T to aim a teleport · Tab: Temporal Anchor · J: Journal · Space: play time · Backspace: close card",
                15, new Rect(0, y, 700, 190))); y += 196;
            Add(UIKit.Label(page, "GUIDE & DATA", 18, new Rect(0, y, 700, 26), UIKit.Accent, TextAnchor.UpperLeft, FontStyle.Bold)); y += 32;
            var mute = Add(UIKit.Button(page, AIGuide.Muted ? "ARIA: muted" : "ARIA: speaking", new Rect(0, y, 220, 46), null, 16));
            mute.OnClick = () => { AIGuide.Muted = !AIGuide.Muted; mute.SetText(AIGuide.Muted ? "ARIA: muted" : "ARIA: speaking"); };
            var sync = Add(UIKit.Button(page, Net.BackendClient.Enabled ? "Backend sync: ON" : "Backend sync: OFF", new Rect(230, y, 240, 46), null, 16));
            sync.OnClick = () => { Net.BackendClient.Enabled = !Net.BackendClient.Enabled; sync.SetText(Net.BackendClient.Enabled ? "Backend sync: ON" : "Backend sync: OFF"); if (Net.BackendClient.Enabled) Net.BackendClient.SyncProgress(); };
            Add(UIKit.Button(page, "Reset journal", new Rect(480, y, 200, 46), () => { Journal.Instance.Reset(); RebuildPage(); AIGuide.Say("Journal cleared. A fresh start."); }, 16));
            y += 56;
            Add(UIKit.Label(page, $"Backend URL: {Net.BackendClient.BaseUrl}\nStatus: {Net.BackendClient.Status}\nPlayer id: {Journal.Instance.Data.playerId}", 14, new Rect(0, y, 700, 70), UIKit.TextDim));
            y += 80;
            Add(UIKit.Label(page, "ABOUT THE SCIENCE", 18, new Rect(0, y, 700, 26), UIKit.Accent, TextAnchor.UpperLeft, FontStyle.Bold)); y += 30;
            Add(UIKit.Label(page, "Plate positions are a simplified rigid-plate model; paleolongitude is poorly constrained by paleomagnetism, so treat east-west positions far back in time as approximate. Species colours and many behaviours are reconstructions - every card shows how confident science is. Future scenarios are hypotheses from plate models, not predictions.", 14, new Rect(0, y, 700, 110), UIKit.TextDim));
        }
    }
}
