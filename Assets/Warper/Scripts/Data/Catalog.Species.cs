using System.Collections.Generic;
using UnityEngine;
using Warper.Life;

namespace Warper.Data
{
    public static partial class Catalog
    {
        static Color C(float r, float g, float b) => new Color(r, g, b);

        public static readonly Dictionary<string, SpeciesDef> Species = BuildSpecies();

        public static SpeciesDef GetSpecies(string id) => Species.TryGetValue(id, out var s) ? s : null;

        static Dictionary<string, SpeciesDef> BuildSpecies()
        {
            var list = new List<SpeciesDef>
            {
                // ======================================================== 300 Ma - coal forest
                new SpeciesDef
                {
                    Id = "meganeura", Name = "Meganeura", Scientific = "Meganeura monyi", Pronunciation = "meg-uh-NUR-uh",
                    Group = "Griffinfly (giant dragonfly relative)", EraKey = "Late Carboniferous, ~300 Ma", Size = "Wingspan ~65-70 cm", Diet = "Predator of other insects",
                    Facts = new[] { "Not a true dragonfly but a member of an extinct sister group, the Meganisoptera.", "High atmospheric oxygen is one explanation for giant insects; the absence of flying vertebrate predators is another. Both may have mattered.", "Known from exquisitely preserved wings found at Commentry, France." },
                    Confidence = Confidence.Medium, ConfidenceNote = "Wing venation known in detail; body colour and flight behaviour inferred from living dragonflies.",
                    Body = new BodyPlan { Kind = BodyKind.Insect, BodyLength = 0.38f, HipHeight = 0, WingSpan = 0.68f, WingChord = 0.08f, Base = C(0.22f, 0.3f, 0.2f), Accent = C(0.12f, 0.12f, 0.1f), Belly = C(0.3f, 0.35f, 0.25f), TailSegments = 6 },
                    Movement = Movement.Fly, WalkSpeed = 4.5f, RunSpeed = 7f, Sound = "tick", Behaviors = new[] { Behavior.Flying }
                },
                new SpeciesDef
                {
                    Id = "arthropleura", Name = "Arthropleura", Scientific = "Arthropleura armata", Pronunciation = "ar-thro-PLOOR-uh",
                    Group = "Giant myriapod (millipede relative)", EraKey = "Carboniferous-Early Permian", Size = "Up to ~2.6 m long", Diet = "Probably plant matter and forest-floor debris",
                    Facts = new[] { "The largest land arthropod known - more than 8 feet long.", "Its trackways (called Diplichnites) are up to ~50 cm wide: two parallel rows of many small footprints.", "Complete heads were only described in 2024, from juvenile fossils; they mix millipede- and centipede-like features." },
                    Confidence = Confidence.Medium, ConfidenceNote = "Body plates and trackways are well known; the adult head and colours are partly inferred.",
                    Body = new BodyPlan { Kind = BodyKind.Myriapod, BodyLength = 2.3f, BodyWidth = 0.5f, BodyHeight = 0.16f, HipHeight = 0.2f, Segments = 14, Base = C(0.36f, 0.28f, 0.2f), Accent = C(0.24f, 0.19f, 0.14f), Belly = C(0.55f, 0.45f, 0.3f) },
                    WalkSpeed = 0.45f, RunSpeed = 0.9f, Sound = "tick", Behaviors = new[] { Behavior.Wandering, Behavior.Foraging }
                },
                new SpeciesDef
                {
                    Id = "edaphosaurus", Name = "Edaphosaurus", Scientific = "Edaphosaurus", Pronunciation = "eh-DAF-oh-SORE-us",
                    Group = "Synapsid (early relative of mammals)", EraKey = "Late Carboniferous-Early Permian", Size = "~3 m long", Diet = "Plants",
                    Facts = new[] { "Synapsids are on the lineage that leads to mammals - they are not dinosaurs.", "The sail's spines carry little crossbars; what the sail was for (display, temperature control?) is still debated.", "One of the earliest large plant-eating land vertebrates." },
                    Confidence = Confidence.Medium, ConfidenceNote = "Skeleton well known; sail covering and colour are speculative.",
                    Body = new BodyPlan { Kind = BodyKind.Quadruped, BodyLength = 1.5f, BodyHeight = 0.55f, BodyWidth = 0.6f, HipHeight = 0.42f, Sprawl = 0.7f, NeckLength = 0.18f, NeckPitch = 5, HeadLength = 0.22f, HeadHeight = 0.13f, HeadWidth = 0.14f, TailLength = 1.2f, TailRadius = 0.13f, LegRadius = 0.07f, Sail = true, SailHeight = 0.7f, Base = C(0.45f, 0.4f, 0.3f), Belly = C(0.6f, 0.55f, 0.45f), Accent = C(0.6f, 0.3f, 0.2f), Pattern = Pattern.Stripes },
                    WalkSpeed = 0.55f, RunSpeed = 1.6f, FleeDistance = 4f, Sound = "hiss"
                },
                new SpeciesDef
                {
                    Id = "eryops", Name = "Eryops", Scientific = "Eryops megacephalus", Pronunciation = "EH-ree-ops",
                    Group = "Temnospondyl (early amphibian)", EraKey = "Latest Carboniferous-Early Permian", Size = "~1.5-2 m long", Diet = "Fish and small animals",
                    Facts = new[] { "A heavy, broad-headed amphibian that hunted in and around water.", "Its footprints come in sets: four-fingered hands and five-toed feet, often with a tail drag.", "Eryops itself is best known from rocks slightly younger than 300 Ma; we show a close relative." },
                    Confidence = Confidence.Medium, ConfidenceNote = "Skeleton well known; skin texture and colour inferred.",
                    Body = new BodyPlan { Kind = BodyKind.Quadruped, BodyLength = 0.9f, BodyHeight = 0.32f, BodyWidth = 0.45f, HipHeight = 0.26f, Sprawl = 0.9f, NeckLength = 0.08f, NeckPitch = 0, NeckSegments = 1, NeckRadius = 0.12f, HeadLength = 0.45f, HeadHeight = 0.12f, HeadWidth = 0.36f, Snout = 0.9f, TailLength = 0.6f, TailRadius = 0.12f, LegRadius = 0.06f, Base = C(0.33f, 0.34f, 0.24f), Belly = C(0.55f, 0.52f, 0.38f), Accent = C(0.22f, 0.24f, 0.16f), Pattern = Pattern.Spots },
                    Movement = Movement.Amphibious, WalkSpeed = 0.4f, RunSpeed = 1.2f, FleeDistance = 3f, Sound = "grunt"
                },
                new SpeciesDef
                {
                    Id = "petrolacosaurus", Name = "Petrolacosaurus", Scientific = "Petrolacosaurus kansensis", Pronunciation = "PET-roh-LAK-oh-SORE-us",
                    Group = "Early reptile (diapsid)", EraKey = "Late Carboniferous, ~302 Ma", Size = "~40 cm long", Diet = "Insects",
                    Facts = new[] { "One of the earliest diapsids - the reptile group that later includes lizards, crocodiles, dinosaurs and birds.", "Reptiles laid eggs with protective membranes, freeing them from water for breeding.", "Found in Kansas; fast and light-bodied." },
                    Confidence = Confidence.Medium, ConfidenceNote = "Complete skeletons known; colour speculative.",
                    Body = new BodyPlan { Kind = BodyKind.Quadruped, BodyLength = 0.16f, BodyHeight = 0.06f, BodyWidth = 0.06f, HipHeight = 0.05f, Sprawl = 0.8f, NeckLength = 0.04f, NeckRadius = 0.02f, HeadLength = 0.045f, HeadHeight = 0.025f, HeadWidth = 0.028f, TailLength = 0.2f, TailRadius = 0.018f, LegRadius = 0.008f, Base = C(0.4f, 0.38f, 0.25f), Belly = C(0.65f, 0.6f, 0.45f), Accent = C(0.25f, 0.2f, 0.12f), Pattern = Pattern.Bands },
                    WalkSpeed = 0.5f, RunSpeed = 2.5f, FleeDistance = 3f, Sound = "none"
                },
                new SpeciesDef
                {
                    Id = "dimetrodon", Name = "Dimetrodon", Scientific = "Dimetrodon", Pronunciation = "dye-MET-roh-don",
                    Group = "Synapsid (early relative of mammals)", EraKey = "Early Permian, ~295-272 Ma", Size = "~1.7-4.6 m long", Diet = "Predator",
                    Facts = new[] { "Lived about 40 million years before the first dinosaurs.", "More closely related to mammals than to any reptile alive today.", "Its name means 'two measures of teeth' - it had teeth of different shapes, like mammals." },
                    Confidence = Confidence.Medium, ConfidenceNote = "Skeleton well known; sail covering and colour speculative.",
                    Body = new BodyPlan { Kind = BodyKind.Quadruped, BodyLength = 1.5f, BodyHeight = 0.5f, BodyWidth = 0.5f, HipHeight = 0.45f, Sprawl = 0.6f, NeckLength = 0.2f, HeadLength = 0.45f, HeadHeight = 0.25f, HeadWidth = 0.18f, TailLength = 1.4f, TailRadius = 0.12f, LegRadius = 0.07f, Sail = true, SailHeight = 1f, Base = C(0.5f, 0.35f, 0.25f), Belly = C(0.65f, 0.55f, 0.4f), Accent = C(0.7f, 0.35f, 0.2f) },
                    Predator = true, Sound = "hiss"
                },

                // ======================================================== 230 Ma - Ischigualasto
                new SpeciesDef
                {
                    Id = "eoraptor", Name = "Eoraptor", Scientific = "Eoraptor lunensis", Pronunciation = "EE-oh-RAP-tor",
                    Group = "Early dinosaur", EraKey = "Late Triassic, ~231 Ma", Size = "~1 m long", Diet = "Probably omnivore",
                    Facts = new[] { "One of the earliest known dinosaurs, found in Ischigualasto in 1991.", "Where it sits on the dinosaur family tree is debated - early theropod or early sauropodomorph?", "Dinosaurs here were rare: only a small fraction of the fossils." },
                    Confidence = Confidence.Medium, ConfidenceNote = "Nearly complete skeleton; skin covering and colour unknown.",
                    Body = new BodyPlan { Kind = BodyKind.Biped, BodyLength = 0.42f, BodyHeight = 0.2f, BodyWidth = 0.16f, HipHeight = 0.38f, NeckLength = 0.2f, NeckRadius = 0.035f, NeckPitch = 35, HeadLength = 0.12f, HeadHeight = 0.06f, HeadWidth = 0.05f, TailLength = 0.55f, TailRadius = 0.05f, LegRadius = 0.025f, ArmLength = 0.16f, Base = C(0.55f, 0.45f, 0.3f), Belly = C(0.75f, 0.68f, 0.5f), Accent = C(0.35f, 0.25f, 0.18f), Pattern = Pattern.Stripes },
                    WalkSpeed = 1.1f, RunSpeed = 4.5f, FleeDistance = 7f, Sound = "chirp", Behaviors = new[] { Behavior.Wandering, Behavior.Foraging }
                },
                new SpeciesDef
                {
                    Id = "herrerasaurus", Name = "Herrerasaurus", Scientific = "Herrerasaurus ischigualastensis", Pronunciation = "heh-RARE-uh-SORE-us",
                    Group = "Early predatory dinosaur", EraKey = "Late Triassic, ~231 Ma", Size = "~4-6 m long", Diet = "Predator",
                    Facts = new[] { "One of the earliest large predatory dinosaurs.", "It was not the top predator here - big crocodile-line reptiles like Saurosuchus were larger.", "Named after Victorino Herrera, the goatherd who found the first specimen." },
                    Confidence = Confidence.Medium, ConfidenceNote = "Skull and skeleton well known; appearance of skin inferred.",
                    Body = new BodyPlan { Kind = BodyKind.Biped, BodyLength = 1.3f, BodyHeight = 0.55f, BodyWidth = 0.42f, HipHeight = 0.95f, NeckLength = 0.45f, NeckRadius = 0.1f, NeckPitch = 28, HeadLength = 0.5f, HeadHeight = 0.2f, HeadWidth = 0.14f, Snout = 0.6f, TailLength = 2.1f, TailRadius = 0.15f, LegRadius = 0.07f, ArmLength = 0.45f, Base = C(0.45f, 0.36f, 0.26f), Belly = C(0.68f, 0.6f, 0.45f), Accent = C(0.28f, 0.2f, 0.14f), Pattern = Pattern.Stripes },
                    Predator = true, WalkSpeed = 1.3f, RunSpeed = 5f, Sound = "growl", Behaviors = new[] { Behavior.Stalking, Behavior.Wandering }
                },
                new SpeciesDef
                {
                    Id = "hyperodapedon", Name = "Hyperodapedon", Scientific = "Hyperodapedon sanjuanensis", Pronunciation = "HY-per-oh-DAP-eh-don",
                    Group = "Rhynchosaur (beaked reptile)", EraKey = "Late Triassic", Size = "~1.3 m long", Diet = "Tough plants, sliced with tooth plates",
                    Facts = new[] { "In the lower Ischigualasto layers rhynchosaurs are by far the most common fossils - far more than dinosaurs.", "A hooked beak and grinding tooth plates made it a specialist plant-eater.", "Rhynchosaurs vanished soon after, around 225 Ma - one reason dinosaurs could spread." },
                    Confidence = Confidence.High, ConfidenceNote = "Hundreds of specimens; colour unknown.",
                    Body = new BodyPlan { Kind = BodyKind.Quadruped, BodyLength = 0.75f, BodyHeight = 0.38f, BodyWidth = 0.45f, HipHeight = 0.28f, Sprawl = 0.6f, NeckLength = 0.1f, NeckSegments = 1, NeckRadius = 0.12f, HeadLength = 0.28f, HeadHeight = 0.16f, HeadWidth = 0.3f, Snout = 0.7f, TailLength = 0.6f, TailRadius = 0.1f, LegRadius = 0.06f, Base = C(0.5f, 0.45f, 0.35f), Belly = C(0.7f, 0.65f, 0.5f), Accent = C(0.35f, 0.3f, 0.22f), Pattern = Pattern.Bands },
                    Herd = true, WalkSpeed = 0.45f, RunSpeed = 1.4f, FleeDistance = 3f, Sound = "grunt", Behaviors = new[] { Behavior.Grazing, Behavior.Herding }
                },
                new SpeciesDef
                {
                    Id = "exaeretodon", Name = "Exaeretodon", Scientific = "Exaeretodon argentinus", Pronunciation = "ex-AIR-et-oh-don",
                    Group = "Cynodont (close relative of mammals)", EraKey = "Late Triassic", Size = "~1.8 m long", Diet = "Plants",
                    Facts = new[] { "Cynodonts are the group from which true mammals evolved during the Triassic.", "It had mammal-like cheek teeth that met precisely for chewing.", "Whether it had fur is uncertain - some cynodonts may have had whiskers and hair." },
                    Confidence = Confidence.Medium, ConfidenceNote = "Skull and skeleton known; hair presence is debated.",
                    Body = new BodyPlan { Kind = BodyKind.Quadruped, BodyLength = 0.95f, BodyHeight = 0.42f, BodyWidth = 0.38f, HipHeight = 0.42f, Sprawl = 0.3f, NeckLength = 0.15f, NeckRadius = 0.1f, HeadLength = 0.35f, HeadHeight = 0.18f, HeadWidth = 0.18f, TailLength = 0.35f, TailRadius = 0.07f, LegRadius = 0.06f, Base = C(0.45f, 0.38f, 0.3f), Belly = C(0.62f, 0.55f, 0.45f), Accent = C(0.3f, 0.25f, 0.2f) },
                    WalkSpeed = 0.6f, RunSpeed = 2.2f, FleeDistance = 5f, Sound = "snort", Behaviors = new[] { Behavior.Grazing, Behavior.Wandering }
                },
                new SpeciesDef
                {
                    Id = "saurosuchus", Name = "Saurosuchus", Scientific = "Saurosuchus galilei", Pronunciation = "SORE-oh-SOOK-us",
                    Group = "Pseudosuchian (crocodile-line archosaur)", EraKey = "Late Triassic", Size = "~6-7 m long", Diet = "Apex predator",
                    Facts = new[] { "The largest predator in Ischigualasto - bigger than any dinosaur there.", "It belongs to the crocodile side of the archosaur family, not the dinosaur side.", "Walked with its legs held under the body, like a dinosaur." },
                    Confidence = Confidence.Medium, ConfidenceNote = "Skull and partial skeletons; armour arrangement partly reconstructed.",
                    Body = new BodyPlan { Kind = BodyKind.Quadruped, BodyLength = 2.4f, BodyHeight = 0.8f, BodyWidth = 0.7f, HipHeight = 0.9f, ShoulderHeight = 0.8f, Sprawl = 0.1f, NeckLength = 0.5f, NeckRadius = 0.2f, NeckPitch = 8, HeadLength = 0.85f, HeadHeight = 0.32f, HeadWidth = 0.25f, Snout = 0.6f, TailLength = 3f, TailRadius = 0.25f, LegRadius = 0.11f, Base = C(0.35f, 0.33f, 0.25f), Belly = C(0.55f, 0.5f, 0.38f), Accent = C(0.22f, 0.2f, 0.15f), Pattern = Pattern.Bands },
                    Predator = true, WalkSpeed = 1.1f, RunSpeed = 3.5f, Sound = "growl", Behaviors = new[] { Behavior.Stalking, Behavior.Resting }
                },
                new SpeciesDef
                {
                    Id = "ischigualastia", Name = "Ischigualastia", Scientific = "Ischigualastia jenseni", Pronunciation = "ISH-ee-gwa-LAS-tee-uh",
                    Group = "Dicynodont (beaked synapsid)", EraKey = "Late Triassic", Size = "~3 m long", Diet = "Plants",
                    Facts = new[] { "Dicynodonts survived the Great Dying and became common Triassic plant-eaters.", "A distant relative of mammals with a turtle-like beak.", "One of the last large dicynodonts." },
                    Confidence = Confidence.Medium, ConfidenceNote = "Good skulls; body proportions partly reconstructed.",
                    Body = new BodyPlan { Kind = BodyKind.Quadruped, BodyLength = 1.9f, BodyHeight = 0.95f, BodyWidth = 1f, HipHeight = 0.75f, Sprawl = 0.35f, NeckLength = 0.2f, NeckRadius = 0.25f, NeckSegments = 1, HeadLength = 0.6f, HeadHeight = 0.38f, HeadWidth = 0.45f, Snout = 0.8f, TailLength = 0.3f, TailRadius = 0.12f, LegRadius = 0.13f, Base = C(0.5f, 0.45f, 0.38f), Belly = C(0.65f, 0.6f, 0.5f), Accent = C(0.35f, 0.3f, 0.25f) },
                    Herd = true, WalkSpeed = 0.55f, RunSpeed = 1.5f, FleeDistance = 4f, Sound = "bellow", Behaviors = new[] { Behavior.Grazing, Behavior.Herding }
                },

                // ======================================================== 150 Ma - Morrison
                new SpeciesDef
                {
                    Id = "diplodocus", Name = "Diplodocus", Scientific = "Diplodocus carnegii", Pronunciation = "dih-PLOD-oh-kus",
                    Group = "Sauropod dinosaur", EraKey = "Late Jurassic", Size = "~25 m long", Diet = "Low-growing plants, stripped with peg-like teeth",
                    Facts = new[] { "Its long neck was probably held fairly low, sweeping across a wide feeding area.", "Trackways and bone beds suggest many sauropods moved in groups, sometimes grouped by age.", "The whip-like tail may have been used for display or defence - both are hypotheses." },
                    Confidence = Confidence.High, ConfidenceNote = "Many skeletons; neck posture and herd structure still debated.",
                    Body = new BodyPlan { Kind = BodyKind.Quadruped, BodyLength = 5.8f, BodyHeight = 2.4f, BodyWidth = 2.1f, HipHeight = 3.4f, ShoulderHeight = 3f, NeckLength = 7f, NeckRadius = 0.42f, NeckPitch = 12, NeckSegments = 6, HeadLength = 0.75f, HeadHeight = 0.32f, HeadWidth = 0.3f, Snout = 0.8f, TailLength = 12f, TailRadius = 0.6f, TailSegments = 9, TailPitch = -4, LegRadius = 0.34f, Base = C(0.5f, 0.48f, 0.42f), Belly = C(0.66f, 0.62f, 0.55f), Accent = C(0.38f, 0.36f, 0.32f), Pattern = Pattern.Bands, PatternScale = 3f },
                    Herd = true, WalkSpeed = 1.2f, RunSpeed = 2.2f, Sound = "rumble", Behaviors = new[] { Behavior.Herding, Behavior.Grazing }
                },
                new SpeciesDef
                {
                    Id = "brachiosaurus", Name = "Brachiosaurus", Scientific = "Brachiosaurus altithorax", Pronunciation = "BRAK-ee-oh-SORE-us",
                    Group = "Sauropod dinosaur", EraKey = "Late Jurassic", Size = "~22 m long, head up to ~12 m high", Diet = "High tree foliage",
                    Facts = new[] { "Longer front legs and a steep neck let it browse far higher than Diplodocus.", "Feeding at different heights (niche partitioning) helps explain how several giant sauropods shared one landscape.", "Rare in the Morrison compared with Camarasaurus and Diplodocus." },
                    Confidence = Confidence.Medium, ConfidenceNote = "Known from few North American specimens; much is inferred from its African relative Giraffatitan.",
                    Body = new BodyPlan { Kind = BodyKind.Quadruped, BodyLength = 6.5f, BodyHeight = 3f, BodyWidth = 2.7f, HipHeight = 4f, ShoulderHeight = 5.4f, NeckLength = 8.5f, NeckRadius = 0.5f, NeckPitch = 55, NeckSegments = 6, HeadLength = 1f, HeadHeight = 0.5f, HeadWidth = 0.42f, Snout = 0.75f, TailLength = 6f, TailRadius = 0.55f, TailSegments = 7, LegRadius = 0.45f, ForeLegScale = 1.1f, Base = C(0.45f, 0.47f, 0.42f), Belly = C(0.62f, 0.63f, 0.58f), Accent = C(0.35f, 0.36f, 0.32f) },
                    HighBrowser = true, WalkSpeed = 1f, RunSpeed = 2f, Sound = "rumble", Behaviors = new[] { Behavior.HighBrowsing, Behavior.Wandering }
                },
                new SpeciesDef
                {
                    Id = "camarasaurus", Name = "Camarasaurus", Scientific = "Camarasaurus lentus", Pronunciation = "KAM-ar-uh-SORE-us",
                    Group = "Sauropod dinosaur", EraKey = "Late Jurassic", Size = "~15-18 m long", Diet = "Coarse vegetation, mid-height",
                    Facts = new[] { "The most common sauropod in the Morrison Formation.", "Spoon-shaped teeth could handle tougher plants than Diplodocus's pegs.", "A nearly complete juvenile Camarasaurus is exposed in the Carnegie Quarry wall at Dinosaur National Monument." },
                    Confidence = Confidence.High, ConfidenceNote = "Many complete skeletons.",
                    Body = new BodyPlan { Kind = BodyKind.Quadruped, BodyLength = 4.8f, BodyHeight = 2.2f, BodyWidth = 2f, HipHeight = 2.8f, ShoulderHeight = 3.1f, NeckLength = 4.5f, NeckRadius = 0.42f, NeckPitch = 30, NeckSegments = 5, HeadLength = 0.8f, HeadHeight = 0.5f, HeadWidth = 0.42f, Snout = 0.9f, TailLength = 5f, TailRadius = 0.5f, TailSegments = 7, LegRadius = 0.36f, Base = C(0.52f, 0.45f, 0.38f), Belly = C(0.68f, 0.6f, 0.52f), Accent = C(0.4f, 0.33f, 0.28f) },
                    Herd = true, WalkSpeed = 1.1f, RunSpeed = 2f, Sound = "rumble", Behaviors = new[] { Behavior.Herding, Behavior.Grazing }
                },
                new SpeciesDef
                {
                    Id = "stegosaurus", Name = "Stegosaurus", Scientific = "Stegosaurus stenops", Pronunciation = "STEG-oh-SORE-us",
                    Group = "Stegosaur (armoured dinosaur)", EraKey = "Late Jurassic", Size = "~7-9 m long", Diet = "Low plants",
                    Facts = new[] { "An Allosaurus tail vertebra with a wound matching a Stegosaurus spike shows the 'thagomizer' was used in defence.", "The plates were probably for display; their role in temperature control is doubted.", "Its brain was small, but not walnut-sized as often claimed." },
                    Confidence = Confidence.High, ConfidenceNote = "Complete skeletons (e.g. 'Sophie'); plate colour unknown.",
                    Body = new BodyPlan { Kind = BodyKind.Quadruped, BodyLength = 3.4f, BodyHeight = 1.6f, BodyWidth = 1.3f, HipHeight = 2f, ShoulderHeight = 1.2f, NeckLength = 0.8f, NeckRadius = 0.22f, NeckPitch = -8, NeckSegments = 2, HeadLength = 0.5f, HeadHeight = 0.2f, HeadWidth = 0.18f, Snout = 0.6f, TailLength = 3.2f, TailRadius = 0.35f, TailSegments = 6, LegRadius = 0.2f, Plates = true, TailSpikes = true, Base = C(0.45f, 0.46f, 0.3f), Belly = C(0.62f, 0.6f, 0.45f), Accent = C(0.62f, 0.36f, 0.26f), Pattern = Pattern.Spots },
                    CanDefend = true, WalkSpeed = 0.8f, RunSpeed = 1.8f, Sound = "bellow", Behaviors = new[] { Behavior.Grazing, Behavior.Defensive }
                },
                new SpeciesDef
                {
                    Id = "allosaurus", Name = "Allosaurus", Scientific = "Allosaurus fragilis", Pronunciation = "AL-oh-SORE-us",
                    Group = "Theropod dinosaur", EraKey = "Late Jurassic", Size = "~8.5 m long", Diet = "Apex predator",
                    Facts = new[] { "The most common large predator of the Morrison Formation.", "Its skull was light and strong; it may have attacked with a hatchet-like bite.", "Whether Allosaurus hunted in groups is debated - bone beds could also be scavenger traps." },
                    Confidence = Confidence.High, ConfidenceNote = "Many skeletons (e.g. 'Big Al'); skin and colour inferred.",
                    Body = new BodyPlan { Kind = BodyKind.Biped, BodyLength = 3.2f, BodyHeight = 1.3f, BodyWidth = 0.95f, HipHeight = 2.1f, NeckLength = 1f, NeckRadius = 0.25f, NeckPitch = 28, NeckSegments = 3, HeadLength = 0.95f, HeadHeight = 0.45f, HeadWidth = 0.32f, Snout = 0.55f, TailLength = 4.2f, TailRadius = 0.42f, TailSegments = 7, LegRadius = 0.2f, ArmLength = 0.8f, Base = C(0.42f, 0.34f, 0.25f), Belly = C(0.66f, 0.58f, 0.45f), Accent = C(0.27f, 0.2f, 0.14f), Pattern = Pattern.Stripes, PatternScale = 1.6f },
                    Predator = true, WalkSpeed = 1.4f, RunSpeed = 5f, Sound = "growl", Behaviors = new[] { Behavior.Stalking, Behavior.Wandering }
                },
                new SpeciesDef
                {
                    Id = "dryosaurus", Name = "Dryosaurus", Scientific = "Dryosaurus altus", Pronunciation = "DRY-oh-SORE-us",
                    Group = "Ornithopod dinosaur", EraKey = "Late Jurassic", Size = "~3 m long", Diet = "Plants",
                    Facts = new[] { "A fast, light plant-eater that relied on speed to escape predators.", "Growth rings in its bones show it grew quickly.", "Its name means 'oak lizard', from its leaf-shaped teeth." },
                    Confidence = Confidence.High, ConfidenceNote = "Well-known skeletons; colour inferred.",
                    Body = new BodyPlan { Kind = BodyKind.Biped, BodyLength = 1.1f, BodyHeight = 0.48f, BodyWidth = 0.38f, HipHeight = 0.85f, NeckLength = 0.45f, NeckRadius = 0.07f, NeckPitch = 40, HeadLength = 0.24f, HeadHeight = 0.12f, HeadWidth = 0.1f, TailLength = 1.4f, TailRadius = 0.12f, LegRadius = 0.06f, ArmLength = 0.3f, Base = C(0.45f, 0.5f, 0.35f), Belly = C(0.72f, 0.7f, 0.55f), Accent = C(0.3f, 0.32f, 0.22f), Pattern = Pattern.Stripes },
                    Herd = true, WalkSpeed = 1.1f, RunSpeed = 6f, FleeDistance = 10f, Sound = "chirp"
                },
                new SpeciesDef
                {
                    Id = "pterosaur", Name = "Harpactognathus", Scientific = "Harpactognathus gentryii", Pronunciation = "har-PAK-tog-NATH-us",
                    Group = "Pterosaur (flying reptile)", EraKey = "Late Jurassic", Size = "Wingspan ~2.5 m", Diet = "Probably fish and small animals",
                    Facts = new[] { "Pterosaurs were the first vertebrates to fly - they are not dinosaurs.", "Their wings were skin membranes stretched from a hugely elongated fourth finger.", "Harpactognathus is known only from part of its snout; the rest is modelled on related rhamphorhynchids." },
                    Confidence = Confidence.Low, ConfidenceNote = "Very incomplete fossil; most of the body is an educated reconstruction.",
                    Body = new BodyPlan { Kind = BodyKind.Flyer, BodyLength = 0.35f, BodyHeight = 0.16f, BodyWidth = 0.15f, HipHeight = 0, NeckLength = 0.18f, NeckRadius = 0.035f, NeckPitch = 15, NeckSegments = 2, HeadLength = 0.32f, HeadHeight = 0.08f, HeadWidth = 0.06f, Snout = 0.4f, Crest = true, TailLength = 0.4f, TailRadius = 0.02f, WingSpan = 2.5f, WingChord = 0.35f, Base = C(0.45f, 0.38f, 0.32f), Belly = C(0.7f, 0.65f, 0.58f), Accent = C(0.5f, 0.32f, 0.28f) },
                    Movement = Movement.Fly, WalkSpeed = 5f, RunSpeed = 7f, Sound = "screech", Behaviors = new[] { Behavior.Flying }
                },

                // ======================================================== 50 Ma - Tethys coast
                new SpeciesDef
                {
                    Id = "pakicetus", Name = "Pakicetus", Scientific = "Pakicetus attocki", Pronunciation = "PAK-ih-SEE-tus",
                    Group = "Early whale (cetacean)", EraKey = "Early Eocene, ~50 Ma", Size = "~1-2 m long", Diet = "Small animals, probably fish",
                    Facts = new[] { "One of the earliest whales - it lived mostly on land and waded in shallow streams.", "Its skull has the thick, dense ear bone (involucrum) found only in whales.", "Its ankle bones show it belongs with hoofed mammals: whales are related to hippos." },
                    Confidence = Confidence.Medium, ConfidenceNote = "Known from skulls and scattered bones; body shape reconstructed from related forms.",
                    Body = new BodyPlan { Kind = BodyKind.Quadruped, BodyLength = 0.85f, BodyHeight = 0.34f, BodyWidth = 0.3f, HipHeight = 0.42f, NeckLength = 0.2f, NeckRadius = 0.08f, NeckPitch = 12, HeadLength = 0.35f, HeadHeight = 0.14f, HeadWidth = 0.12f, Snout = 0.55f, TailLength = 0.8f, TailRadius = 0.07f, LegRadius = 0.04f, Base = C(0.45f, 0.38f, 0.3f), Belly = C(0.65f, 0.58f, 0.48f), Accent = C(0.3f, 0.25f, 0.2f) },
                    Movement = Movement.Amphibious, WalkSpeed = 0.9f, RunSpeed = 3.2f, FleeDistance = 6f, Sound = "snort", Behaviors = new[] { Behavior.Wading, Behavior.Wandering }
                },
                new SpeciesDef
                {
                    Id = "indohyus", Name = "Indohyus", Scientific = "Indohyus indirae", Pronunciation = "IN-doh-HY-us",
                    Group = "Raoellid (close relative of whales)", EraKey = "Eocene, ~48 Ma", Size = "~50 cm long", Diet = "Plants",
                    Facts = new[] { "A small hoofed mammal - yet it shares the whale ear feature, the involucrum.", "Thick, heavy limb bones suggest it waded, perhaps hiding in water from predators, like today's mouse-deer.", "Found in Kashmir, close to this region." },
                    Confidence = Confidence.Medium, ConfidenceNote = "Many bones; coat colour speculative (modelled on mouse-deer).",
                    Body = new BodyPlan { Kind = BodyKind.Quadruped, BodyLength = 0.33f, BodyHeight = 0.16f, BodyWidth = 0.13f, HipHeight = 0.24f, NeckLength = 0.08f, NeckRadius = 0.04f, NeckPitch = 20, HeadLength = 0.13f, HeadHeight = 0.06f, HeadWidth = 0.05f, TailLength = 0.25f, TailRadius = 0.025f, LegRadius = 0.015f, Base = C(0.5f, 0.4f, 0.28f), Belly = C(0.8f, 0.75f, 0.65f), Accent = C(0.85f, 0.82f, 0.75f), Pattern = Pattern.Spots },
                    Movement = Movement.Amphibious, WalkSpeed = 0.7f, RunSpeed = 3f, FleeDistance = 7f, Sound = "chirp", Behaviors = new[] { Behavior.Grazing, Behavior.Wading }
                },
                new SpeciesDef
                {
                    Id = "ambulocetus", Name = "Ambulocetus", Scientific = "Ambulocetus natans", Pronunciation = "AM-byoo-loh-SEE-tus",
                    Group = "Early whale (cetacean)", EraKey = "Eocene, ~49-48 Ma", Size = "~3 m long", Diet = "Ambush predator in shallow water",
                    Facts = new[] { "Its name means 'walking, swimming whale'.", "Big hind feet and a strong tail suggest it swam by undulating its body, like an otter.", "Chemistry of its teeth suggests it lived in brackish-to-fresh coastal water." },
                    Confidence = Confidence.Medium, ConfidenceNote = "A substantial partial skeleton; swimming style inferred.",
                    Body = new BodyPlan { Kind = BodyKind.Quadruped, BodyLength = 1.5f, BodyHeight = 0.48f, BodyWidth = 0.5f, HipHeight = 0.36f, Sprawl = 0.5f, NeckLength = 0.3f, NeckRadius = 0.15f, NeckPitch = 5, HeadLength = 0.6f, HeadHeight = 0.22f, HeadWidth = 0.22f, Snout = 0.55f, TailLength = 1.2f, TailRadius = 0.2f, LegRadius = 0.06f, Base = C(0.35f, 0.33f, 0.3f), Belly = C(0.55f, 0.52f, 0.46f), Accent = C(0.24f, 0.22f, 0.2f) },
                    Movement = Movement.Amphibious, Predator = false, WalkSpeed = 0.9f, RunSpeed = 2.5f, Sound = "grunt", Behaviors = new[] { Behavior.Swimming, Behavior.Wading, Behavior.Resting }
                },
                new SpeciesDef
                {
                    Id = "anthracobune", Name = "Anthracobune", Scientific = "Anthracobune pinfoldi", Pronunciation = "AN-thrak-oh-BYOON",
                    Group = "Anthracobunid (hoofed mammal)", EraKey = "Eocene, ~50 Ma", Size = "~2 m long", Diet = "Plants",
                    Facts = new[] { "Once thought to be an early elephant relative; a 2014 study placed it near horses and rhinos instead.", "Bone chemistry suggests it spent time in water, like a tapir or hippo.", "A reminder that classifications change as evidence accumulates." },
                    Confidence = Confidence.Low, ConfidenceNote = "Known mostly from teeth and jaws; body shape is a hypothesis.",
                    Body = new BodyPlan { Kind = BodyKind.Quadruped, BodyLength = 1.5f, BodyHeight = 0.75f, BodyWidth = 0.7f, HipHeight = 0.75f, NeckLength = 0.3f, NeckRadius = 0.2f, HeadLength = 0.5f, HeadHeight = 0.25f, HeadWidth = 0.22f, TailLength = 0.2f, TailRadius = 0.05f, LegRadius = 0.09f, Base = C(0.4f, 0.35f, 0.3f), Belly = C(0.55f, 0.5f, 0.45f), Accent = C(0.3f, 0.25f, 0.2f) },
                    Movement = Movement.Amphibious, Herd = true, WalkSpeed = 0.8f, RunSpeed = 2.5f, FleeDistance = 5f, Sound = "snort"
                },

                // ======================================================== 3 Ma - Hadar
                new SpeciesDef
                {
                    Id = "afarensis", Name = "Australopithecus afarensis", Scientific = "Australopithecus afarensis", Pronunciation = "OSS-truh-loh-PITH-eh-kus af-ar-EN-sis",
                    Group = "Hominin (human relative)", EraKey = "Pliocene, ~3.9-2.9 Ma", Size = "~1.1-1.5 m tall", Diet = "Mostly plants; fruit, leaves, roots, some animal food",
                    Facts = new[] { "Lucy's species. Her pelvis, knee angle and the Laetoli footprints show habitual upright walking.", "Long arms and curved fingers suggest they still climbed trees - for food or safety.", "Brains were ape-sized (~400-550 cm³); the upright walking came long before big brains." },
                    Confidence = Confidence.Medium, ConfidenceNote = "Skeleton well known from many individuals; hair, skin colour and facial soft tissue are artistic reconstruction.",
                    Body = new BodyPlan { Kind = BodyKind.Hominin, BodyLength = 0.46f, BodyHeight = 0.22f, BodyWidth = 0.34f, HipHeight = 0.52f, TorsoPitch = 6, NeckLength = 0.08f, NeckRadius = 0.05f, NeckSegments = 1, HeadLength = 0.18f, HeadHeight = 0.17f, HeadWidth = 0.14f, Snout = 0.8f, ArmLength = 0.55f, LegRadius = 0.045f, Hair = true, Base = C(0.28f, 0.2f, 0.14f), Belly = C(0.45f, 0.35f, 0.28f), Accent = C(0.2f, 0.15f, 0.1f) },
                    Herd = true, WalkSpeed = 0.9f, RunSpeed = 3f, FleeDistance = 8f, Sound = "hoot", Behaviors = new[] { Behavior.BipedalWalking, Behavior.Foraging }
                },
                new SpeciesDef
                {
                    Id = "hipparion", Name = "Eurygnathohippus", Scientific = "Eurygnathohippus (hipparionin horse)", Pronunciation = "yoo-rig-NATH-oh-HIP-us",
                    Group = "Three-toed horse", EraKey = "Pliocene", Size = "~1.4 m at the shoulder", Diet = "Grasses and leaves",
                    Facts = new[] { "Horses of this lineage still had three toes, though they walked mostly on the middle one.", "Its high-crowned teeth were suited to gritty grasses - a clue that grasslands were present.", "Abundant fossils at Hadar help reconstruct the habitat." },
                    Confidence = Confidence.Medium, ConfidenceNote = "Skeleton known; coat pattern speculative.",
                    Body = new BodyPlan { Kind = BodyKind.Quadruped, BodyLength = 1.1f, BodyHeight = 0.55f, BodyWidth = 0.4f, HipHeight = 1f, NeckLength = 0.6f, NeckRadius = 0.12f, NeckPitch = 45, HeadLength = 0.5f, HeadHeight = 0.2f, HeadWidth = 0.16f, TailLength = 0.5f, TailRadius = 0.05f, LegRadius = 0.05f, Base = C(0.55f, 0.45f, 0.32f), Belly = C(0.75f, 0.68f, 0.55f), Accent = C(0.3f, 0.24f, 0.18f) },
                    Herd = true, WalkSpeed = 1.2f, RunSpeed = 7f, FleeDistance = 12f, Sound = "whinny", Behaviors = new[] { Behavior.Grazing, Behavior.Herding }
                },
                new SpeciesDef
                {
                    Id = "deinotherium", Name = "Deinotherium", Scientific = "Deinotherium bozasi", Pronunciation = "DY-noh-THEER-ee-um",
                    Group = "Proboscidean (elephant relative)", EraKey = "Miocene-Pleistocene", Size = "~3.5-4 m at the shoulder", Diet = "Tree leaves",
                    Facts = new[] { "Its tusks grew from the lower jaw and curved down and back.", "One of the largest land mammals of its time.", "A browser: it stripped leaves from trees rather than grazing grass." },
                    Confidence = Confidence.Medium, ConfidenceNote = "Skeleton known; trunk length inferred from skull shape.",
                    Body = new BodyPlan { Kind = BodyKind.Quadruped, BodyLength = 3f, BodyHeight = 2f, BodyWidth = 1.8f, HipHeight = 2.2f, ShoulderHeight = 2.4f, NeckLength = 0.4f, NeckRadius = 0.5f, NeckPitch = 0, NeckSegments = 1, HeadLength = 1f, HeadHeight = 0.75f, HeadWidth = 0.7f, Snout = 0.8f, Trunk = true, TusksDown = true, TailLength = 1f, TailRadius = 0.1f, LegRadius = 0.34f, Base = C(0.45f, 0.42f, 0.4f), Belly = C(0.52f, 0.48f, 0.45f), Accent = C(0.35f, 0.32f, 0.3f) },
                    WalkSpeed = 1f, RunSpeed = 2.2f, Sound = "bellow", Behaviors = new[] { Behavior.HighBrowsing, Behavior.Wandering }, HighBrowser = true
                },
                new SpeciesDef
                {
                    Id = "giraffa", Name = "Giraffe (Giraffa)", Scientific = "Giraffa jumae", Pronunciation = "ji-RAF-uh",
                    Group = "Giraffid", EraKey = "Pliocene", Size = "~4.5 m tall", Diet = "Tree leaves",
                    Facts = new[] { "Browsers and grazers living side by side show this was a mosaic of trees and grass.", "Giraffe relatives here were slightly shorter-necked than today's giraffe.", "Like all mammals, giraffes have seven neck vertebrae - just very long ones." },
                    Confidence = Confidence.Medium, ConfidenceNote = "Skeleton known; coat pattern modelled on living giraffes.",
                    Body = new BodyPlan { Kind = BodyKind.Quadruped, BodyLength = 1.7f, BodyHeight = 1.05f, BodyWidth = 0.8f, HipHeight = 1.6f, ShoulderHeight = 2f, NeckLength = 1.8f, NeckRadius = 0.14f, NeckPitch = 60, NeckSegments = 4, HeadLength = 0.55f, HeadHeight = 0.24f, HeadWidth = 0.2f, Ossicones = true, TailLength = 0.9f, TailRadius = 0.05f, LegRadius = 0.08f, Base = C(0.8f, 0.64f, 0.4f), Belly = C(0.88f, 0.82f, 0.7f), Accent = C(0.45f, 0.28f, 0.15f), Pattern = Pattern.Spots, PatternScale = 0.7f },
                    HighBrowser = true, WalkSpeed = 1.1f, RunSpeed = 5f, FleeDistance = 10f, Sound = "snort", Behaviors = new[] { Behavior.HighBrowsing, Behavior.Wandering }
                },
                new SpeciesDef
                {
                    Id = "dinofelis", Name = "Dinofelis", Scientific = "Dinofelis", Pronunciation = "DY-noh-FEE-lis",
                    Group = "Machairodont cat ('false sabre-tooth')", EraKey = "Pliocene-Pleistocene", Size = "~1.2 m body length", Diet = "Predator",
                    Facts = new[] { "A leopard- to jaguar-sized cat with flattened, dagger-like canines.", "Some researchers have suggested cats like Dinofelis preyed on early hominins - the evidence is debated.", "Its coat pattern is unknown; spots are a guess based on forest-dwelling cats." },
                    Confidence = Confidence.Medium, ConfidenceNote = "Good skeletons; coat is speculative.",
                    Body = new BodyPlan { Kind = BodyKind.Quadruped, BodyLength = 1.1f, BodyHeight = 0.5f, BodyWidth = 0.42f, HipHeight = 0.72f, NeckLength = 0.3f, NeckRadius = 0.12f, NeckPitch = 18, HeadLength = 0.3f, HeadHeight = 0.2f, HeadWidth = 0.2f, Snout = 0.7f, TailLength = 0.8f, TailRadius = 0.05f, LegRadius = 0.07f, Base = C(0.7f, 0.55f, 0.35f), Belly = C(0.85f, 0.78f, 0.65f), Accent = C(0.3f, 0.22f, 0.14f), Pattern = Pattern.Spots },
                    Predator = true, WalkSpeed = 1.1f, RunSpeed = 6f, Sound = "growl", Behaviors = new[] { Behavior.Stalking, Behavior.Resting }
                },
                new SpeciesDef
                {
                    Id = "aepyceros", Name = "Impala (Aepyceros)", Scientific = "Aepyceros", Pronunciation = "ee-PISS-er-os",
                    Group = "Antelope (bovid)", EraKey = "Pliocene-today", Size = "~0.9 m at the shoulder", Diet = "Grass and leaves",
                    Facts = new[] { "Impala-like antelopes prefer the edges between woodland and grassland - an 'ecotone' indicator.", "Bovid fossils are among the most useful tools for reconstructing past habitats.", "The impala lineage has changed little in millions of years." },
                    Confidence = Confidence.High, ConfidenceNote = "Close to living impala.",
                    Body = new BodyPlan { Kind = BodyKind.Quadruped, BodyLength = 0.9f, BodyHeight = 0.42f, BodyWidth = 0.3f, HipHeight = 0.82f, NeckLength = 0.45f, NeckRadius = 0.07f, NeckPitch = 45, HeadLength = 0.28f, HeadHeight = 0.12f, HeadWidth = 0.1f, TailLength = 0.2f, TailRadius = 0.03f, LegRadius = 0.03f, Base = C(0.7f, 0.5f, 0.3f), Belly = C(0.92f, 0.9f, 0.85f), Accent = C(0.35f, 0.22f, 0.12f) },
                    Herd = true, WalkSpeed = 1.2f, RunSpeed = 8f, FleeDistance = 15f, Sound = "snort", Behaviors = new[] { Behavior.Grazing, Behavior.Herding }
                },
                new SpeciesDef
                {
                    Id = "hippo", Name = "Hippopotamus", Scientific = "Hippopotamidae", Pronunciation = "HIP-oh-POT-uh-mus",
                    Group = "Hippopotamid", EraKey = "Pliocene", Size = "~3 m long", Diet = "Grass (grazes at night)",
                    Facts = new[] { "Hippos are the closest living relatives of whales.", "Their fossils mark permanent rivers and lakes.", "Hippos spend the day in water to stay cool." },
                    Confidence = Confidence.High, ConfidenceNote = "Close to living hippos.",
                    Body = new BodyPlan { Kind = BodyKind.Quadruped, BodyLength = 2.6f, BodyHeight = 1.3f, BodyWidth = 1.35f, HipHeight = 0.85f, NeckLength = 0.3f, NeckRadius = 0.4f, NeckSegments = 1, HeadLength = 0.9f, HeadHeight = 0.5f, HeadWidth = 0.55f, Snout = 1f, TailLength = 0.3f, TailRadius = 0.06f, LegRadius = 0.18f, Base = C(0.42f, 0.36f, 0.36f), Belly = C(0.62f, 0.45f, 0.42f), Accent = C(0.3f, 0.25f, 0.25f) },
                    Movement = Movement.Amphibious, WalkSpeed = 0.7f, RunSpeed = 3f, Sound = "honk", Behaviors = new[] { Behavior.Wading, Behavior.Resting }
                },

                // ======================================================== 150 Ma - Ethiopian shallow sea
                new SpeciesDef
                {
                    Id = "ammonite", Name = "Ammonite", Scientific = "Ammonoidea", Pronunciation = "AM-oh-nite",
                    Group = "Cephalopod (squid & octopus relative)", EraKey = "Devonian-Cretaceous", Size = "Shell ~20-40 cm here", Diet = "Plankton and small animals",
                    Facts = new[] { "Coiled shells with gas-filled chambers let ammonites control buoyancy.", "They evolved so fast that geologists use them to date rocks.", "Their soft bodies are almost never preserved - the tentacles are inferred from living relatives." },
                    Confidence = Confidence.Medium, ConfidenceNote = "Shells abundant; soft body inferred.",
                    Body = new BodyPlan { Kind = BodyKind.Ammonite, BodyLength = 0.3f, HipHeight = 0, Base = C(0.75f, 0.68f, 0.55f), Belly = C(0.85f, 0.8f, 0.7f), Accent = C(0.5f, 0.4f, 0.3f) },
                    Movement = Movement.Swim, WalkSpeed = 0.4f, RunSpeed = 0.8f, Sound = "none", Behaviors = new[] { Behavior.Swimming }
                },
                new SpeciesDef
                {
                    Id = "ichthyosaur", Name = "Ophthalmosaurus-like ichthyosaur", Scientific = "Ophthalmosauridae", Pronunciation = "ICK-thee-oh-sore",
                    Group = "Ichthyosaur (marine reptile)", EraKey = "Jurassic", Size = "~4 m long", Diet = "Squid-like animals and fish",
                    Facts = new[] { "Ichthyosaurs gave birth to live young at sea - fossils preserve babies being born.", "Huge eyes suggest they hunted in deep or dim water.", "We place one here as a plausible visitor; none are yet known from this exact Ethiopian sea." },
                    Confidence = Confidence.Low, ConfidenceNote = "The group is well known, but its presence at this spot is an inference.",
                    Body = new BodyPlan { Kind = BodyKind.Swimmer, BodyLength = 2f, BodyHeight = 0.65f, BodyWidth = 0.55f, HipHeight = 0, NeckLength = 0.1f, NeckSegments = 1, NeckRadius = 0.25f, HeadLength = 0.9f, HeadHeight = 0.25f, HeadWidth = 0.22f, Snout = 0.35f, TailLength = 1.5f, TailRadius = 0.22f, TailSegments = 5, DorsalFin = true, Base = C(0.3f, 0.35f, 0.4f), Belly = C(0.8f, 0.8f, 0.78f), Accent = C(0.2f, 0.24f, 0.28f) },
                    Movement = Movement.Swim, WalkSpeed = 2.5f, RunSpeed = 5f, Sound = "none", Behaviors = new[] { Behavior.Swimming }
                },

                // ======================================================== present-day birds (living dinosaurs)
                Bird("hawk", "Red-tailed hawk", "Buteo jamaicensis", C(0.45f, 0.32f, 0.22f), C(0.85f, 0.8f, 0.7f), C(0.6f, 0.3f, 0.2f), 1.2f,
                    "Birds are living dinosaurs - descendants of small feathered theropods.", "Birds (and later bats) now fill the skies that giant insects once had to themselves."),
                Bird("condor", "Andean condor", "Vultur gryphus", C(0.12f, 0.12f, 0.12f), C(0.85f, 0.85f, 0.82f), C(0.2f, 0.2f, 0.2f), 3f,
                    "One of the largest flying birds alive, soaring over the Ischigualasto badlands today.", "Birds are living dinosaurs; the first dinosaurs lived in these very rocks."),
                Bird("vulture", "White-backed vulture", "Gyps africanus", C(0.5f, 0.42f, 0.35f), C(0.8f, 0.75f, 0.65f), C(0.3f, 0.25f, 0.2f), 2.2f,
                    "Vultures ride thermals rising from sun-heated ground.", "Birds are living dinosaurs - the only dinosaurs to survive the asteroid 66 million years ago."),
            };
            var d = new Dictionary<string, SpeciesDef>();
            foreach (var s in list) d[s.Id] = s;
            return d;
        }

        static SpeciesDef Bird(string id, string name, string sci, Color b, Color belly, Color accent, float span, string f1, string f2) => new SpeciesDef
        {
            Id = id, Name = name, Scientific = sci, Group = "Bird (living dinosaur)", EraKey = "Present day", Size = $"Wingspan ~{span:0.0} m", Diet = "Varies",
            Facts = new[] { f1, f2 }, Confidence = Confidence.High, ConfidenceNote = "Living species.",
            Body = new BodyPlan { Kind = BodyKind.Flyer, BodyLength = span * 0.3f, BodyHeight = span * 0.12f, BodyWidth = span * 0.1f, HipHeight = 0, NeckLength = span * 0.05f, NeckRadius = span * 0.04f, NeckSegments = 1, HeadLength = span * 0.1f, HeadHeight = span * 0.06f, HeadWidth = span * 0.05f, TailLength = span * 0.15f, TailRadius = span * 0.03f, TailSegments = 1, WingSpan = span, WingChord = span * 0.2f, Base = b, Belly = belly, Accent = accent },
            Movement = Movement.Fly, WalkSpeed = 6f, RunSpeed = 9f, Sound = "screech", Behaviors = new[] { Behavior.Flying }
        };
    }
}
