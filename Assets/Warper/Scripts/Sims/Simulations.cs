using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Warper.Audio;
using Warper.Core;
using Warper.Data;
using Warper.Geo;
using Warper.Guide;
using Warper.Life;
using Warper.Rendering;
using Warper.UI;
using Warper.VR;
using Warper.World;

namespace Warper.Sims
{
    /// <summary>A pedestal that projects an educational simulation above itself.</summary>
    public class SimPylon : MonoBehaviour
    {
        public string SimId;
        public WarpSlot Slot;
        HoloSim running;
        VRButton button;

        public static SimPylon Spawn(string simId, Transform parent, Vector3 at, WarpSlot slot)
        {
            var go = new GameObject("Sim " + simId);
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            var p = go.AddComponent<SimPylon>();
            p.SimId = simId; p.Slot = slot;
            p.Build();
            return p;
        }

        void Build()
        {
            var k = new MeshKit();
            var metal = new Color(0.3f, 0.34f, 0.4f);
            k.Cylinder(new Vector3(0, -0.3f, 0), new Vector3(0, 0.9f, 0), 0.22f, 0.16f, metal, 10, true);
            k.Cylinder(new Vector3(0, 0.9f, 0), new Vector3(0, 0.96f, 0), 0.3f, 0.3f, metal * 1.2f, 16, true);
            MeshKit.Spawn("Pylon", k.Build(), Materials.Get(MatKind.Prop, Slot), transform, true);
            var gk = new MeshKit();
            for (int i = 0; i < 24; i++)
            {
                float a0 = i / 24f * Mathf.PI * 2, a1 = (i + 1) / 24f * Mathf.PI * 2;
                gk.Cylinder(new Vector3(Mathf.Cos(a0) * 0.26f, 0.97f, Mathf.Sin(a0) * 0.26f), new Vector3(Mathf.Cos(a1) * 0.26f, 0.97f, Mathf.Sin(a1) * 0.26f), 0.008f, 0.008f, new Color(0.3f, 0.9f, 1f), 3, false);
            }
            MeshKit.Spawn("Emitter", gk.Build(), Materials.Get(MatKind.Holo, Slot), transform, false);

            var info = Catalog.Sims[SimId];
            var panel = UIKit.Panel(transform, "Label", new Vector2(420, 170), UIKit.PanelBg);
            panel.localPosition = new Vector3(0, 0.75f, -0.32f);
            panel.localRotation = Quaternion.Euler(25, 0, 0);
            UIKit.Label(panel, "SIMULATION", 14, new Rect(16, 10, 300, 20), UIKit.TextDim, TextAnchor.UpperLeft, FontStyle.Bold);
            UIKit.Label(panel, info.Title, 22, new Rect(16, 30, 390, 30), UIKit.Accent, TextAnchor.UpperLeft, FontStyle.Bold);
            UIKit.Label(panel, info.Blurb, 15, new Rect(16, 62, 390, 50));
            button = UIKit.Button(panel, "RUN", new Rect(16, 114, 388, 44), Toggle, 18);
            panel.gameObject.AddComponent<FacePlayer>();
        }

        void Toggle()
        {
            if (running) { Destroy(running.gameObject); running = null; button.SetText("RUN"); return; }
            var go = new GameObject("Running " + SimId);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0, 1.55f, 0);
            running = SimId switch
            {
                "continent_jigsaw" => go.AddComponent<ContinentJigsaw>(),
                "great_dying" => go.AddComponent<GreatDying>(),
                "pangaea_breakup" => go.AddComponent<BreakupSim>(),
                "land_to_sea" => go.AddComponent<LandToSea>(),
                "walking_upright" => go.AddComponent<WalkingUpright>(),
                "changing_climate" => go.AddComponent<ChangingClimate>(),
                _ => go.AddComponent<SupercontinentCycle>(),
            };
            running.Slot = Slot;
            running.SimId = SimId;
            running.Pylon = this;
            button.SetText("STOP");
            AudioHub.PlayUI("warpcharge", 0.3f, 1.6f);
        }

        public void Finished() { button.SetText("REPLAY"); }
    }

    public class FacePlayer : MonoBehaviour
    {
        void LateUpdate()
        {
            if (Rig.Instance == null) return;
            var d = transform.position - Rig.Instance.Head.position; d.y = 0;
            if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d.normalized) * Quaternion.Euler(20, 0, 0), Time.deltaTime * 4f);
        }
    }

    /// <summary>Base class: a scripted hologram with captions; reports to the journal when it completes.</summary>
    public abstract class HoloSim : MonoBehaviour
    {
        public WarpSlot Slot;
        public string SimId;
        public SimPylon Pylon;
        protected Text caption;
        protected RectTransform captionPanel;

        void Start()
        {
            captionPanel = UIKit.Panel(transform, "Caption", new Vector2(760, 150), new Color(0.02f, 0.06f, 0.09f, 0.8f));
            captionPanel.localPosition = new Vector3(0, -0.72f, -0.1f);
            caption = UIKit.Label(captionPanel, "", 20, new Rect(16, 10, 728, 132), UIKit.Text, TextAnchor.MiddleCenter);
            captionPanel.gameObject.AddComponent<Station.Billboard>();
            StartCoroutine(Main());
        }

        IEnumerator Main()
        {
            yield return Run();
            Journal.Instance.ReportSim(SimId, WorldState.Era, WorldState.SiteId);
            AudioHub.PlayUI("success", 0.4f);
            Hud.Toast("Simulation complete: " + Catalog.Sims[SimId].Title, UIKit.Good);
            if (Pylon) Pylon.Finished();
        }

        protected abstract IEnumerator Run();

        protected IEnumerator Caption(string text, float seconds, bool speak = true)
        {
            caption.text = text;
            if (speak) AIGuide.Say(text);
            yield return new WaitForSeconds(seconds);
        }

        protected Material Holo(Color c) => Materials.Instance(MatKind.Holo, Slot, c);

        protected Text Label3D(Transform parent, Vector3 local, string text, int size = 20, float width = 300)
        {
            var p = UIKit.Panel(parent, "Label", new Vector2(width, 80), null);
            p.localPosition = local;
            p.gameObject.AddComponent<Station.Billboard>();
            return UIKit.Label(p, text, size, new Rect(0, 0, width, 80), UIKit.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        protected CreatureRig HoloCreature(BodyPlan plan, Transform parent, Vector3 local, float fit, Color c)
        {
            var mat = Holo(c);
            mat.SetFloat("_Fresnel", 0.8f);
            var rig = CreatureBuilder.Build(plan, mat, "Holo creature", 1, false);
            rig.transform.SetParent(parent, false);
            var b = rig.MeshBounds;
            float s = fit / Mathf.Max(0.01f, Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)));
            rig.transform.localScale = Vector3.one * s;
            rig.transform.localPosition = local;
            return rig;
        }
    }

    // ====================================================================== simulations

    public class ContinentJigsaw : HoloSim
    {
        GlobeView globe;
        protected override IEnumerator Run()
        {
            globe = GlobeView.Create(transform, 0.42f, GlobeView.Style.Hologram, 2, true, true, Slot);
            globe.transform.localRotation = Quaternion.Euler(0, 160, 0);
            var mesosaurus = new Color(0.4f, 1f, 0.5f); var glosso = new Color(1f, 0.85f, 0.3f); var lystro = new Color(1f, 0.45f, 0.3f); var cyno = new Color(0.6f, 0.6f, 1f);
            (double, double, Color)[] fossils =
            {
                (-24, -50, mesosaurus), (-27, -52, mesosaurus), (-25, 16, mesosaurus), (-28, 18, mesosaurus),
                (-30, -55, glosso), (-28, 26, glosso), (22, 80, glosso), (-80, 10, glosso), (-28, 135, glosso), (-20, 46, glosso),
                (-31, 24, lystro), (22, 82, lystro), (-84, 170, lystro),
                (-32, -62, cyno), (-31, 22, cyno),
            };
            foreach (var f in fossils) globe.AddMarker(f.Item1, f.Item2, f.Item3, 0.018f, "Fossil", Slot);
            globe.SetTime(0);
            yield return Caption("Today: fossils of the same species - the reptile Mesosaurus (green), the plant Glossopteris (gold), Lystrosaurus (red), Cynognathus (blue) - lie on continents separated by oceans.", 8f);
            yield return Caption("Rewinding the plates...", 1f, false);
            for (float t = 0; t < 1; t += Time.deltaTime / 9f) { globe.SetTime(Mathf.SmoothStep(0, 270, t)); globe.Spin.localRotation *= Quaternion.Euler(0, Time.deltaTime * 6f, 0); yield return null; }
            globe.SetTime(270);
            yield return Caption("270 million years ago: the fossil zones join into continuous bands across southern Pangaea (Gondwana). Mesosaurus could not have swum an ocean - the land was joined.", 9f);
            yield return Caption("The gold ridges are mountain belts. The Appalachians, Morocco's Little Atlas and the Caledonides line up as one range - the Central Pangean Mountains.", 8f);
            yield return Caption("Note: this is a simplified plate model. East-west positions are the least certain part of any reconstruction.", 5f);
        }
    }

    public class GreatDying : HoloSim
    {
        protected override IEnumerator Run()
        {
            var panel = UIKit.Panel(transform, "Chart", new Vector2(760, 440), new Color(0.02f, 0.06f, 0.09f, 0.75f));
            panel.localPosition = new Vector3(0, 0.05f, 0);
            panel.gameObject.AddComponent<Station.Billboard>();
            UIKit.Label(panel, "Marine animal diversity (schematic)", 20, new Rect(20, 10, 700, 28), UIKit.Accent, TextAnchor.UpperLeft, FontStyle.Bold);
            UIKit.Label(panel, "320 Ma", 14, new Rect(20, 400, 100, 20), UIKit.TextDim);
            UIKit.Label(panel, "200 Ma", 14, new Rect(640, 400, 100, 20), UIKit.TextDim, TextAnchor.UpperRight);
            // schematic genus-diversity curve (relative), after Sepkoski-style compilations
            float Div(float ma) =>
                ma > 252 ? 0.95f - (320 - ma) * 0.001f :
                ma > 247 ? Mathf.Lerp(0.18f, 0.25f, (252 - ma) / 5f) :
                ma > 235 ? Mathf.Lerp(0.25f, 0.55f, (247 - ma) / 12f) :
                ma > 201.5f ? Mathf.Lerp(0.55f, 0.72f, (235 - ma) / 33.5f) :
                0.5f;
            int bars = 60;
            var imgs = new List<Image>();
            for (int i = 0; i < bars; i++)
            {
                float ma = Mathf.Lerp(320, 200, i / (float)(bars - 1));
                var bar = UIKit.Box(panel, ma > 252 ? new Color(0.4f, 0.8f, 1f) : new Color(1f, 0.6f, 0.3f), new Rect(20 + i * 12, 390, 10, 0));
                imgs.Add(bar);
            }
            var cap = Caption("Before the Great Dying: late Paleozoic seas full of life - brachiopods, crinoids, corals, ammonoids.", 5f);
            StartCoroutine(Grow(imgs, bars, Div, 0, 34, 5f));
            yield return cap;
            yield return Caption("252 million years ago: massive Siberian Traps eruptions trigger rapid warming, ocean acidification and oxygen loss. Roughly 80% of marine species vanish; on land, around 70% of vertebrate species.", 7f);
            yield return Grow(imgs, bars, Div, 34, 42, 2f);
            yield return Caption("Recovery is slow: for millions of years, a few 'disaster taxa' like Lystrosaurus dominate. Complex ecosystems take ~5-10 million years to rebuild.", 7f);
            yield return Grow(imgs, bars, Div, 42, 49, 4f);
            yield return Caption("~233 Ma: the Carnian Pluvial Episode - a wet pulse - is followed by the rise of dinosaurs. Ischigualasto records the world just before that shift.", 7f);
            yield return Grow(imgs, bars, Div, 49, bars, 4f);
            yield return Caption("201 Ma: another extinction ends the Triassic, clearing the way for dinosaurs to dominate. (Magnitudes are estimates and still debated.)", 6f);
        }

        IEnumerator Grow(List<Image> imgs, int bars, System.Func<float, float> div, int from, int to, float seconds)
        {
            for (int i = from; i < to; i++)
            {
                float ma = Mathf.Lerp(320, 200, i / (float)(bars - 1));
                float h = div(ma) * 330f;
                var rt = imgs[i].rectTransform;
                rt.sizeDelta = new Vector2(10, h);
                rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, -(390 - h));
                yield return new WaitForSeconds(seconds / Mathf.Max(1, to - from));
            }
        }
    }

    public class BreakupSim : HoloSim
    {
        protected override IEnumerator Run()
        {
            var globe = GlobeView.Create(transform, 0.42f, GlobeView.Style.Hologram, 2, true, true, Slot);
            globe.transform.localRotation = Quaternion.Euler(10, 110, 0);
            var site = Catalog.Site("morrison");
            globe.ShowTrail(site.Lat, site.Lon, new Color(1f, 0.8f, 0.3f), 230, 100);
            globe.SetTime(230);
            yield return Caption("230 Ma: Pangaea is whole. The gold line is the crust you're standing on.", 5f);
            yield return Spin(globe, 230, 180, 5f);
            yield return Caption("~180 Ma: rifting splits North America from Africa. Basalt floods the rift and the Central Atlantic Ocean is born.", 7f);
            yield return Spin(globe, 180, 150, 4f);
            yield return Caption("150 Ma - your time: a narrow Atlantic. Western North America is a basin of rivers and seasonal floodplains - the Morrison.", 7f);
            yield return Spin(globe, 150, 100, 5f);
            yield return Caption("~130-100 Ma: the South Atlantic unzips between South America and Africa, and India races north. Oceans divide once-connected faunas.", 7f);
        }

        IEnumerator Spin(GlobeView g, float from, float to, float seconds)
        {
            for (float t = 0; t < 1; t += Time.deltaTime / seconds) { g.SetTime(Mathf.Lerp(from, to, t)); yield return null; }
            g.SetTime(to);
        }
    }

    public class LandToSea : HoloSim
    {
        protected override IEnumerator Run()
        {
            var col = new Color(0.4f, 1f, 0.9f);
            var water = new MeshKit();
            water.Box(new Vector3(0.35f, -0.35f, 0), new Vector3(1.1f, 0.01f, 0.6f), new Color(0.2f, 0.5f, 1f));
            MeshKit.Spawn("Water plane", water.Build(), Holo(new Color(0.3f, 0.6f, 1f)), transform, false);
            var steps = new (string name, string age, BodyPlan plan, string note)[]
            {
                ("Indohyus", "~48 Ma", Catalog.GetSpecies("indohyus").Body, "A tiny hoofed relative with the whale ear bone and heavy wading bones."),
                ("Pakicetus", "~50 Ma", Catalog.GetSpecies("pakicetus").Body, "Early whale: four legs, lived on land, waded in streams."),
                ("Ambulocetus", "~49 Ma", Catalog.GetSpecies("ambulocetus").Body, "Swam by flexing its body and big feet, like an otter."),
                ("Rodhocetus", "~47 Ma", new BodyPlan { Kind = BodyKind.Quadruped, BodyLength = 1.8f, BodyHeight = 0.5f, BodyWidth = 0.45f, HipHeight = 0.3f, Sprawl = 0.8f, NeckLength = 0.2f, HeadLength = 0.6f, HeadHeight = 0.2f, HeadWidth = 0.2f, TailLength = 1.2f, TailRadius = 0.18f, LegRadius = 0.05f }, "Shorter legs, hips loosely attached: mostly aquatic."),
                ("Dorudon", "~40 Ma", new BodyPlan { Kind = BodyKind.Swimmer, BodyLength = 3f, BodyHeight = 0.8f, BodyWidth = 0.7f, HipHeight = 0, HeadLength = 0.9f, HeadHeight = 0.3f, HeadWidth = 0.28f, TailLength = 1.8f, TailRadius = 0.3f, Flukes = true }, "Fully aquatic with tail flukes - tiny hind legs remain."),
                ("Humpback whale", "today", new BodyPlan { Kind = BodyKind.Swimmer, BodyLength = 9f, BodyHeight = 2.5f, BodyWidth = 2.4f, HipHeight = 0, HeadLength = 3f, HeadHeight = 1f, HeadWidth = 1.5f, TailLength = 4f, TailRadius = 0.8f, Flukes = true, DorsalFin = true }, "Nostrils became a blowhole; hind limbs are vestigial bones inside the body."),
            };
            var rigs = new List<CreatureRig>();
            for (int i = 0; i < steps.Length; i++)
            {
                float t = i / (float)(steps.Length - 1);
                var pos = new Vector3(Mathf.Lerp(-0.7f, 0.7f, t), Mathf.Lerp(-0.2f, -0.42f, t), Mathf.Sin(t * Mathf.PI) * -0.25f);
                var r = HoloCreature(steps[i].plan, transform, pos, 0.26f, col * 0.35f);
                r.transform.localRotation = Quaternion.Euler(0, 90, 0);
                rigs.Add(r);
                Label3D(transform, pos + Vector3.up * 0.2f, $"{steps[i].name}\n<size=14>{steps[i].age}</size>", 18, 220);
            }
            yield return Caption("These animals are relatives on the whale branch - not a single line of parents and children - but together they show how the transition happened.", 6f);
            for (int i = 0; i < rigs.Count; i++)
            {
                foreach (var r in rigs) r.Skin.sharedMaterial.SetColor("_Color", col * 0.35f);
                rigs[i].Skin.sharedMaterial.SetColor("_Color", col * 1.4f);
                yield return Caption($"{steps[i].name} ({steps[i].age}): {steps[i].note}", 6.5f);
            }
            foreach (var r in rigs) r.Skin.sharedMaterial.SetColor("_Color", col);
            yield return Caption("In about 15 million years: legs to flippers, nostrils to blowhole, and the ear rebuilt for hearing underwater. The involucrum links them all.", 6f);
        }

        void Update()
        {
            foreach (var r in GetComponentsInChildren<CreatureRig>()) r.Animate(Time.deltaTime, new CreatureRig.Pose { Speed = 0.4f, MaxSpeed = 1f, Behavior = Behavior.Swimming });
        }
    }

    public class WalkingUpright : HoloSim
    {
        readonly List<CreatureRig> rigs = new List<CreatureRig>();

        protected override IEnumerator Run()
        {
            var chimp = new BodyPlan { Kind = BodyKind.Hominin, BodyLength = 0.5f, BodyHeight = 0.25f, BodyWidth = 0.36f, HipHeight = 0.5f, TorsoPitch = 62, NeckLength = 0.06f, NeckRadius = 0.05f, NeckSegments = 1, HeadLength = 0.2f, HeadHeight = 0.16f, HeadWidth = 0.14f, Snout = 0.9f, ArmLength = 0.7f, LegRadius = 0.045f };
            var human = new BodyPlan { Kind = BodyKind.Hominin, BodyLength = 0.6f, BodyHeight = 0.22f, BodyWidth = 0.36f, HipHeight = 0.9f, TorsoPitch = 0, NeckLength = 0.1f, NeckRadius = 0.05f, NeckSegments = 1, HeadLength = 0.2f, HeadHeight = 0.23f, HeadWidth = 0.16f, Snout = 0.3f, ArmLength = 0.62f, LegRadius = 0.06f };
            var afar = Catalog.GetSpecies("afarensis").Body;
            var col = new Color(0.4f, 1f, 0.9f);
            var names = new[] { ("Chimpanzee", chimp, "Knuckle-walker"), ("A. afarensis", afar, "~3.2 Ma"), ("Homo sapiens", human, "today") };
            for (int i = 0; i < 3; i++)
            {
                var pos = new Vector3((i - 1) * 0.5f, -0.55f, 0);
                var r = HoloCreature(names[i].Item2, transform, pos, names[i].Item2 == human ? 0.55f : names[i].Item2 == afar ? 0.4f : 0.38f, col * 0.9f);
                r.transform.localRotation = Quaternion.Euler(0, 90, 0);
                r.transform.localPosition = pos;
                rigs.Add(r);
                Label3D(transform, pos + Vector3.up * 0.72f, $"{names[i].Item1}\n<size=14>{names[i].Item3}</size>", 18, 240);
            }
            yield return Caption("Three walkers, side by side. Watch the hips, knees and feet.", 5f);
            yield return Caption("Skull: in upright walkers the spinal cord enters from underneath (foramen magnum), balancing the head on top of the spine.", 7f);
            yield return Caption("Pelvis: short and bowl-shaped in Lucy and in us - it keeps the body balanced over one leg with each step.", 7f);
            yield return Caption("Knee: the thigh angles inward so the feet land under the body. Lucy's knee shows this angle.", 6f);
            yield return Caption("Foot: an arch and a big toe in line with the others - just like the Laetoli footprints.", 6f);
            yield return Caption("But Lucy's arms are long and her fingers curved: she walked upright AND climbed. A mosaic, not a halfway point.", 7f);
            var bars = UIKit.Panel(transform, "Energy", new Vector2(700, 150), new Color(0.02f, 0.06f, 0.09f, 0.8f));
            bars.localPosition = new Vector3(0, 0.35f, 0); bars.gameObject.AddComponent<Station.Billboard>();
            UIKit.Label(bars, "Energy cost of walking (relative)", 17, new Rect(16, 8, 600, 24), UIKit.Accent);
            UIKit.Box(bars, UIKit.Bad, new Rect(180, 44, 480, 24)); UIKit.Label(bars, "Chimpanzee", 15, new Rect(16, 44, 160, 24));
            UIKit.Box(bars, UIKit.Good, new Rect(180, 80, 120, 24)); UIKit.Label(bars, "Human", 15, new Rect(16, 80, 160, 24));
            UIKit.Label(bars, "A. afarensis: likely closer to humans than chimps, but estimates vary.", 13, new Rect(16, 114, 670, 24), UIKit.TextDim);
            yield return Caption("Measured today, human walking uses about 75% less energy than chimpanzee walking (Sockol et al. 2007). Efficient walking helps when food is spread across open, patchy landscapes.", 9f);
        }

        void Update() { foreach (var r in rigs) if (r) r.Animate(Time.deltaTime, new CreatureRig.Pose { Speed = 0.8f * r.StrideLength, MaxSpeed = 1.2f * r.StrideLength, Behavior = Behavior.BipedalWalking }); }
    }

    public class ChangingClimate : HoloSim
    {
        protected override IEnumerator Run()
        {
            var disc = new MeshKit();
            disc.Cylinder(new Vector3(0, -0.62f, 0), new Vector3(0, -0.6f, 0), 0.55f, 0.55f, new Color(0.4f, 0.35f, 0.25f), 32, true);
            var discGo = MeshKit.Spawn("Diorama", disc.Build(), Holo(new Color(0.8f, 0.7f, 0.5f)), transform, false);
            var trees = new List<Transform>();
            var r = new System.Random(3);
            var treeMesh = PlantFactory.Build(PlantKind.Broadleaf, 5).Build();
            var treeMat = Holo(new Color(0.3f, 1f, 0.4f));
            for (int i = 0; i < 40; i++)
            {
                float a = (float)r.NextDouble() * Mathf.PI * 2, d = Mathf.Sqrt((float)r.NextDouble()) * 0.48f;
                var t = MeshKit.Spawn("Tree", treeMesh, treeMat, transform, false).transform;
                t.localPosition = new Vector3(Mathf.Cos(a) * d, -0.6f, Mathf.Sin(a) * d);
                t.localScale = Vector3.one * 0.012f;
                trees.Add(t);
            }
            var ridgeK = new MeshKit();
            for (int i = 0; i < 12; i++) ridgeK.Cone(new Vector3(0.45f, -0.6f, -0.3f + i * 0.055f), new Vector3(0.45f, -0.45f, -0.3f + i * 0.055f), 0.05f, new Color(0.7f, 0.6f, 0.5f), new Color(0.9f, 0.8f, 0.7f), 5);
            var ridge = MeshKit.Spawn("Rift shoulder", ridgeK.Build(), Holo(new Color(1f, 0.85f, 0.6f)), transform, false).transform;
            var label = Label3D(transform, new Vector3(0, 0.1f, 0), "6 Ma", 30, 300);
            yield return Caption("6 million years ago: East Africa is more wooded. As the rift's shoulders rise, they cast a 'rain shadow' over the lowlands.", 6f);
            for (float t = 0; t < 1; t += Time.deltaTime / 16f)
            {
                float ma = Mathf.Lerp(6, 1, t);
                label.text = $"{ma:0.0} Ma";
                float wet = 0.5f + 0.5f * Mathf.Sin(t * 22f); // orbital wet-dry pulses
                float cover = Mathf.Lerp(1f, 0.25f, t) * Mathf.Lerp(0.7f, 1.1f, wet);
                for (int i = 0; i < trees.Count; i++) trees[i].gameObject.SetActive(i / (float)trees.Count < cover);
                ridge.localScale = new Vector3(1, Mathf.Lerp(0.3f, 2.2f, t), 1);
                yield return null;
            }
            yield return Caption("Trees thin and grasslands spread - but in pulses: wet and dry swings, driven by Earth's orbit, repeat every ~20,000 years.", 7f);
            yield return Caption("At 3 Ma, Hadar is a mosaic of woodland, grass and water. Hominins able to both walk far and climb had options in a changing world.", 7f);
        }
    }

    public class SupercontinentCycle : HoloSim
    {
        protected override IEnumerator Run()
        {
            var model = PlateModel.Instance;
            var saved = model.ActiveScenario;
            var globe = GlobeView.Create(transform, 0.42f, GlobeView.Style.Hologram, 2, true, true, Slot);
            globe.SetTime(300);
            yield return Caption("Supercontinents assemble and break apart in a cycle lasting hundreds of millions of years. Rodinia formed ~1.1 billion years ago - before this model's range. Here is Pangaea, ~300 Ma.", 8f);
            yield return Sweep(globe, 300, 0, 9f);
            yield return Caption("Today. Plates still move at a few centimetres a year - about as fast as your fingernails grow.", 5f);
            foreach (var sc in model.Scenarios)
            {
                model.ActiveScenario = sc;
                globe.SetTime(0.01f);
                yield return Caption($"Hypothesis: {sc.Name}. {sc.Blurb}", 3f);
                yield return Sweep(globe, 0, -250, 7f);
                yield return new WaitForSeconds(2f);
            }
            model.ActiveScenario = saved;
            yield return Caption("Which future is right? Scientists disagree - it depends on how today's subduction zones evolve. These are models, not predictions.", 7f);
        }

        IEnumerator Sweep(GlobeView g, float from, float to, float seconds)
        {
            for (float t = 0; t < 1; t += Time.deltaTime / seconds) { g.SetTime(Mathf.Lerp(from, to, Mathf.SmoothStep(0, 1, t))); g.Spin.localRotation *= Quaternion.Euler(0, Time.deltaTime * 8f, 0); yield return null; }
            g.SetTime(to);
        }
    }
}
