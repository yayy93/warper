using System.Collections.Generic;
using UnityEngine;

namespace Warper.Data
{
    /// <summary>
    /// All educational content lives in the Catalog partial class (eras, sites, species, mysteries...).
    /// Numbers are given as ranges where the science is uncertain; confidence notes say what the
    /// evidence does and does not tell us.
    /// </summary>
    public static partial class Catalog
    {
        public const EraId FutureEra = EraId.Future;

        public static readonly Dictionary<EraId, EraInfo> Eras = new Dictionary<EraId, EraInfo>
        {
            [EraId.Present] = new EraInfo
            {
                Id = EraId.Present, Key = "present", Ma = 0, Title = "Present Day", Period = "Holocene",
                Summary = "Today's continents, ice caps and ecosystems - one frame in a very long film.",
                Air = new Atmosphere { O2 = "20.9%", O2Percent = 20.9f, CO2 = "~420 ppm (rising)", Temp = "~15 °C global mean", SeaLevel = "0 m (reference)", Note = "Measured directly." },
                Confidence = Confidence.High, ConfidenceNote = "Observed directly."
            },
            [EraId.Pangaea] = new EraInfo
            {
                Id = EraId.Pangaea, Key = "pangaea", Ma = 300, Title = "The World of Pangaea", Period = "Late Carboniferous",
                Summary = "Pangaea is nearly assembled. Coal-swamp forests of giant clubmosses cover the equatorial lowlands, while ice sheets grip the southern continents.",
                Air = new Atmosphere { O2 = "~30% (est. 26-35%)", O2Percent = 30f, CO2 = "~300-700 ppm", Temp = "~14 °C global mean (an ice age)", SeaLevel = "rising & falling with glacial cycles", Note = "Oxygen is estimated from carbon/sulfur models and charcoal abundance; estimates differ between models." },
                Confidence = Confidence.Medium, ConfidenceNote = "Plants and arthropods are well known from coal-measure fossils; colours and many behaviours are inferred."
            },
            [EraId.Triassic] = new EraInfo
            {
                Id = EraId.Triassic, Key = "triassic", Ma = 230, Title = "The Rise of the Dinosaurs", Period = "Late Triassic (Carnian)",
                Summary = "About 20 million years after the Great Dying, life has rebuilt. The first dinosaurs share the land with beaked rhynchosaurs, cynodonts and big crocodile-line predators.",
                Air = new Atmosphere { O2 = "~16-20% (uncertain, possibly low)", O2Percent = 18f, CO2 = "~1,000-2,000 ppm", Temp = "~22-25 °C global mean", SeaLevel = "near today's", Note = "Monsoonal, strongly seasonal climate across Pangaea." },
                Confidence = Confidence.Medium, ConfidenceNote = "Ischigualasto's fossils are superbly dated; skin, colour and sounds are reconstructed."
            },
            [EraId.Jurassic] = new EraInfo
            {
                Id = EraId.Jurassic, Key = "jurassic", Ma = 150, Title = "The Age of Giants", Period = "Late Jurassic",
                Summary = "Pangaea is splitting: the Central Atlantic is open. In western North America, giant sauropods roam river plains in a seasonally dry climate.",
                Air = new Atmosphere { O2 = "~20-26%", O2Percent = 23f, CO2 = "~1,000-1,500 ppm", Temp = "~20-22 °C global mean", SeaLevel = "~+100 m above today", Note = "No polar ice caps." },
                Confidence = Confidence.Medium, ConfidenceNote = "Morrison skeletons are well known; herd structure, colour and exact postures remain debated."
            },
            [EraId.Eocene] = new EraInfo
            {
                Id = EraId.Eocene, Key = "eocene", Ma = 50, Title = "The Age of Mammals", Period = "Early Eocene",
                Summary = "A hothouse Earth, 16 million years after the asteroid. India is colliding with Asia, and along the shrinking Tethys Sea the first whales are wading in.",
                Air = new Atmosphere { O2 = "~21-23%", O2Percent = 22f, CO2 = "~1,000-2,000 ppm", Temp = "~23-27 °C global mean (Early Eocene Climatic Optimum)", SeaLevel = "~+70-100 m", Note = "Forests reached the Arctic; no permanent ice." },
                Confidence = Confidence.Medium, ConfidenceNote = "Pakicetus is known mainly from skulls and scattered bones; body shape is a reconstruction."
            },
            [EraId.Pliocene] = new EraInfo
            {
                Id = EraId.Pliocene, Key = "pliocene", Ma = 3, Title = "The Origins of Humanity", Period = "Pliocene",
                Summary = "East Africa is a patchwork of woodland, grassland, rivers and lakes. Australopithecus afarensis walks upright here - and still climbs trees.",
                Air = new Atmosphere { O2 = "~21%", O2Percent = 21f, CO2 = "~350-450 ppm", Temp = "~2-3 °C warmer than pre-industrial", SeaLevel = "~+10-20 m", Note = "The mid-Pliocene warm period is studied as an analogue for near-future climate." },
                Confidence = Confidence.High, ConfidenceNote = "Hadar has hundreds of hominin fossils and precisely dated volcanic ashes."
            },
            [FutureEra] = new EraInfo
            {
                Id = FutureEra, Key = "future", Ma = -250, Title = "The Next Supercontinent", Period = "~250 million years from now",
                Summary = "Plate models suggest the continents will gather again. Which supercontinent forms - Pangaea Proxima, Novopangaea or Amasia - is an open question.",
                Air = new Atmosphere { O2 = "unknown", O2Percent = -1f, CO2 = "model: possibly much higher (volcanism)", Temp = "model: hotter; the Sun is ~2.5% brighter", SeaLevel = "unknown", Note = "Climate models of a future supercontinent (e.g. Farnsworth et al. 2023) suggest a very hot, dry interior." },
                Confidence = Confidence.Low, ConfidenceNote = "A scenario from physical models - not a prediction. No attempt is made to predict future species."
            },
        };

        public static EraInfo Era(EraId id) => Eras.TryGetValue(id, out var e) ? e : Eras[EraId.Present];

        // ---------------------------------------------------------------- time chapters (station timeline)

        public class Chapter { public float Start, End; public string Title, Text; }

        public static readonly List<Chapter> Chapters = new List<Chapter>
        {
            new Chapter { Start = 359, End = 299, Title = "Carboniferous", Text = "Coal-swamp forests. Griffinflies with ~70 cm wingspans hunt overhead; Arthropleura, a millipede relative over 2.5 m long, walks the forest floor. Amphibians are widespread, early reptiles are evolving, and the ancestors of mammals are beginning to diversify." },
            new Chapter { Start = 299, End = 252, Title = "Permian", Text = "Pangaea is largely assembled and much of its interior is hot, dry desert. Synapsids - early relatives of mammals such as Dimetrodon - diversify long before the dinosaurs. At ~252 Ma the Great Dying, Earth's most severe known mass extinction, ends the period." },
            new Chapter { Start = 252, End = 201, Title = "Triassic", Text = "Life recovers from the Permian extinction. Around 230 Ma the first dinosaurs appear, and early mammals evolve. Pangaea is still connected, so animals can spread across enormous stretches of land. Late in the Triassic the supercontinent begins to break apart." },
            new Chapter { Start = 201, End = 145, Title = "Jurassic", Text = "Dinosaurs dominate many land ecosystems. Giant sauropods roam while predators such as Allosaurus hunt. The earliest known birds evolve from feathered dinosaurs, and the Atlantic opens as North America separates from Africa and Europe." },
            new Chapter { Start = 145, End = 66, Title = "Cretaceous", Text = "Tyrannosaurus, Triceratops and many famous dinosaurs live late in this period. Flowering plants spread across the planet. India moves north towards Asia. About 66 Ma an asteroid strikes near what is now Mexico, and all non-bird dinosaurs disappear." },
            new Chapter { Start = 66, End = 56, Title = "Paleocene", Text = "Ecosystems recover from the impact. Surviving mammals diversify into many ecological roles; most are still small, though some lineages grow larger." },
            new Chapter { Start = 56, End = 34, Title = "Eocene", Text = "A very warm world with forests reaching today's cold regions. Early horses, whales, bats and recognisable primates evolve or diversify. Some whale ancestors move from land into water, and India's collision with Asia begins raising the Himalaya." },
            new Chapter { Start = 34, End = 23, Title = "Oligocene", Text = "Earth cools and Antarctica grows a permanent ice sheet. Grasslands and open habitats spread. Early relatives of elephants and horses evolve, and anthropoid primates - monkeys, apes and our own lineage - diversify." },
            new Chapter { Start = 23, End = 5.3f, Title = "Miocene", Text = "Grasslands expand and grazing mammals diversify. Many kinds of ancient ape live across Africa, Europe and Asia. Around 7-6 Ma the lineages leading to humans and to chimpanzees separate." },
            new Chapter { Start = 5.3f, End = 2.58f, Title = "Pliocene", Text = "Australopithecus afarensis - Lucy's species - walks upright in East Africa while still climbing trees. The climate slowly cools and dries." },
            new Chapter { Start = 2.58f, End = 0, Title = "Pleistocene & Holocene", Text = "Ice ages come and go. The genus Homo appears (~2.8 Ma), Homo erectus spreads beyond Africa (~1.9 Ma), and Homo sapiens emerges in Africa ~300,000 years ago." },
            new Chapter { Start = 0, End = -300, Title = "The Future: supercontinent cycle", Text = "Continents have gathered and scattered repeatedly: Rodinia (~1.1 billion years ago), Pangaea (~300 Ma) and perhaps a new supercontinent in ~200-300 million years. Pangaea Proxima, Novopangaea and Amasia are hypotheses from plate models - not guaranteed predictions." },
        };

        public static readonly List<Chapter> HumanStory = new List<Chapter>
        {
            new Chapter { Start = 7, End = 6, Title = "Sahelanthropus tchadensis", Text = "Chad, ~7-6 Ma. A possible early member of the human lineage; its exact relationship to later humans is debated." },
            new Chapter { Start = 4.4f, End = 4.4f, Title = "Ardipithecus ramidus", Text = "Ethiopia, ~4.4 Ma. Walked upright on the ground but kept a grasping big toe for climbing." },
            new Chapter { Start = 3.9f, End = 2.9f, Title = "Australopithecus afarensis", Text = "East Africa, ~3.9-2.9 Ma. Lucy's species: upright walkers who retained adaptations for climbing." },
            new Chapter { Start = 2.8f, End = 2f, Title = "Early Homo", Text = "~2.8-2 Ma. The genus Homo appears; early humans develop new ways of obtaining food and use stone tools." },
            new Chapter { Start = 1.9f, End = 0.1f, Title = "Homo erectus", Text = "~1.9 Ma onward. Spreads beyond Africa and survives for an extraordinarily long time, making increasingly complex tools." },
            new Chapter { Start = 0.3f, End = 0, Title = "Homo sapiens", Text = "~300,000 years ago in Africa. Our species eventually spreads across the planet. Not a straight line from ape to human: several human relatives lived at the same time." },
        };

        public static Chapter ChapterAt(float ma, bool human = false)
        {
            var list = human ? HumanStory : Chapters;
            foreach (var c in list) if (ma <= c.Start + 0.001f && ma >= c.End - 0.001f) return c;
            Chapter best = list[0]; float bd = float.MaxValue;
            foreach (var c in list) { float d = Mathf.Min(Mathf.Abs(ma - c.Start), Mathf.Abs(ma - c.End)); if (d < bd) { bd = d; best = c; } }
            return best;
        }

        /// <summary>Life ribbon: which major groups exist at a given time (for the station timeline).</summary>
        public class LifeBand { public string Name; public float From, To; public Color Color; }
        public static readonly List<LifeBand> LifeBands = new List<LifeBand>
        {
            new LifeBand { Name = "Giant insects", From = 320, To = 250, Color = new Color(0.55f, 0.85f, 0.45f) },
            new LifeBand { Name = "Synapsids → mammals", From = 315, To = 0, Color = new Color(0.95f, 0.7f, 0.35f) },
            new LifeBand { Name = "Dinosaurs (non-bird)", From = 233, To = 66, Color = new Color(0.9f, 0.45f, 0.4f) },
            new LifeBand { Name = "Birds", From = 150, To = 0, Color = new Color(0.5f, 0.75f, 1f) },
            new LifeBand { Name = "Flowering plants", From = 130, To = 0, Color = new Color(1f, 0.6f, 0.85f) },
            new LifeBand { Name = "Whales", From = 50, To = 0, Color = new Color(0.4f, 0.9f, 0.9f) },
            new LifeBand { Name = "Hominins", From = 7, To = 0, Color = new Color(1f, 0.9f, 0.5f) },
        };

        /// <summary>Species shown as a small hologram beside the globe for a given time.</summary>
        public static string RepresentativeAt(float ma)
        {
            if (ma < 0) return null;
            if (ma > 290) return "meganeura";
            if (ma > 255) return "dimetrodon";
            if (ma > 190) return "eoraptor";
            if (ma > 100) return "stegosaurus";
            if (ma > 20) return "pakicetus";
            if (ma > 0.5f) return "afarensis";
            return "hawk";
        }
    }
}
