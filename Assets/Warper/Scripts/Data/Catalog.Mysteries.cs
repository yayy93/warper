using System.Collections.Generic;

namespace Warper.Data
{
    /// <summary>
    /// Mysteries present a question, not a sequence of steps. Any clue from any era or region can
    /// support or refute a hypothesis; the player concludes when they have enough evidence.
    /// </summary>
    public static partial class Catalog
    {
        static Hypothesis H(string id, string text, bool correct, string verdict) => new Hypothesis { Id = id, Text = text, Correct = correct, Verdict = verdict };

        static Clue K(string id, ClueSource src, string target, string learned, string[] supports = null, string[] refutes = null, string[] leads = null, EraId? era = null, string site = null)
            => new Clue { Id = id, Source = src, Target = target, Learned = learned, Supports = supports ?? new string[0], Refutes = refutes ?? new string[0], Leads = leads ?? new string[0], Era = era, Site = site };

        static string[] A(params string[] s) => s;

        public static readonly Dictionary<string, Lead> Leads = BuildLeads();
        static Dictionary<string, Lead> BuildLeads()
        {
            var list = new List<Lead>
            {
                new Lead { Id = "lead_trackway", Text = "A strange trackway slab sits beside the present-day Mazon Creek camp.", SiteId = "mazon", Era = EraId.Present },
                new Lead { Id = "lead_forest_floor", Text = "Warp the Mazon Creek crust back to 300 Ma and look for a many-legged animal on the forest floor.", SiteId = "mazon", Era = EraId.Pangaea },
                new Lead { Id = "lead_fragment", Text = "Rain has exposed new fossils on the present-day Mazon Creek spoil heaps - check again.", SiteId = "mazon", Era = EraId.Present },
                new Lead { Id = "lead_other_makers", Text = "Rule out other trackmakers: study the amphibians and reptiles of the 300 Ma swamp.", SiteId = "mazon", Era = EraId.Pangaea },
                new Lead { Id = "lead_oxygen", Text = "Compare the Temporal Anchor's oxygen reading today and at 300 Ma.", SiteId = "mazon" },
                new Lead { Id = "lead_sky", Text = "Look up in the present-day sky: what hunts flying insects now?", SiteId = "mazon", Era = EraId.Present },
                new Lead { Id = "lead_globe", Text = "At the station, drag the timeline to 300 Ma and probe where Illinois was.", SiteId = null },
                new Lead { Id = "lead_jigsaw", Text = "Run the Continental Jigsaw simulation in the 300 Ma forest.", SiteId = "mazon", Era = EraId.Pangaea },
                new Lead { Id = "lead_hadar_ice", Text = "Ethiopia's crust at 300 Ma may hold signs of ice. Visit Hadar at 300 Ma.", SiteId = "hadar", Era = EraId.Pangaea },
                new Lead { Id = "lead_mountains", Text = "Sand in the coal swamp came from mountains to the east. Collect some.", SiteId = "mazon", Era = EraId.Pangaea },
                new Lead { Id = "lead_ischigualasto", Text = "Survivors of the Great Dying gave rise to the first dinosaurs. Visit Ischigualasto, 230 Ma.", SiteId = "ischigualasto", Era = EraId.Triassic },
                new Lead { Id = "lead_census", Text = "Take a census: scan the animals of the Triassic floodplain. Which are most common?", SiteId = "ischigualasto", Era = EraId.Triassic },
                new Lead { Id = "lead_strata", Text = "The present-day badlands record which fossils are common in each layer.", SiteId = "ischigualasto", Era = EraId.Present },
                new Lead { Id = "lead_quarry", Text = "The Carnegie Quarry wall preserves many giant species buried together.", SiteId = "morrison", Era = EraId.Present },
                new Lead { Id = "lead_browse", Text = "Watch how Brachiosaurus feeds, then compare Diplodocus.", SiteId = "morrison", Era = EraId.Jurassic },
                new Lead { Id = "lead_tethys", Text = "Whale ancestors lived on the shore of the Tethys Sea - now the hills of Pakistan.", SiteId = "kalachitta", Era = EraId.Eocene },
                new Lead { Id = "lead_ear", Text = "Look for a dense, whale-like ear bone on the Eocene shore.", SiteId = "kalachitta", Era = EraId.Eocene },
                new Lead { Id = "lead_limestone_pak", Text = "Marine limestone caps the present-day Kala Chitta Hills.", SiteId = "kalachitta", Era = EraId.Present },
                new Lead { Id = "lead_footprints", Text = "Follow the footprint trail at Hadar, 3 Ma.", SiteId = "hadar", Era = EraId.Pliocene },
                new Lead { Id = "lead_lucy", Text = "Visit Lucy's discovery site at present-day Hadar.", SiteId = "hadar", Era = EraId.Present },
                new Lead { Id = "lead_pollen", Text = "Pollen and sediment cores at Hadar, 3 Ma, record the vegetation.", SiteId = "hadar", Era = EraId.Pliocene },
                new Lead { Id = "lead_boulder", Text = "A shell-filled limestone boulder lies at the present-day Hadar camp.", SiteId = "hadar", Era = EraId.Present },
                new Lead { Id = "lead_hadar_sea", Text = "Warp Hadar's crust to 150 Ma.", SiteId = "hadar", Era = EraId.Jurassic },
                new Lead { Id = "lead_future", Text = "Push the Anchor forward: Mazon Creek, +250 million years (speculative).", SiteId = "mazon", Era = EraId.Future },
                new Lead { Id = "lead_globe_future", Text = "At the station, drag the timeline into the future and switch between supercontinent scenarios.", SiteId = null },
            };
            var d = new Dictionary<string, Lead>();
            foreach (var l in list) d[l.Id] = l;
            return d;
        }

        public static readonly List<Mystery> Mysteries = new List<Mystery>
        {
            new Mystery
            {
                Id = "tracks", SiteId = "mazon", Title = "The Mazon Creek Trackway", Question = "What made these tracks?",
                Hook = "A slab from the spoil heaps shows two rows of tiny prints, half a metre apart. The field team is stumped.",
                StartLeads = A("lead_trackway"), CluesNeeded = 3,
                Hypotheses =
                {
                    H("amphibian", "A big amphibian, like Eryops", false, "Eryops walked on four legs: its prints come in sets of four- and five-toed feet, usually with a tail drag. This trackway has far too many small prints and no drag."),
                    H("reptile", "An early reptile", false, "Early reptiles here, like Petrolacosaurus, were small - their trackways are a few centimetres wide, not fifty."),
                    H("griffinfly", "A giant griffinfly walking after landing", false, "Meganeura's legs were built for grabbing prey and perching, not for long walks. And six legs cannot make rows this dense."),
                    H("arthropleura", "A giant many-legged arthropod - Arthropleura", true, "Correct. Two parallel rows of many small prints up to ~50 cm apart is the trackway called Diplichnites, attributed to Arthropleura. You saw the maker alive at 300 Ma."),
                },
                Clues =
                {
                    K("tracks_slab", ClueSource.Scan, "mazon_trackway", "Two parallel rows, dozens of small imprints, ~50 cm wide, no tail drag.", A("arthropleura"), A("amphibian"), A("lead_forest_floor", "lead_fragment")),
                    K("arthropleura_seen", ClueSource.Observe, "arthropleura:*", "Watched Arthropleura walking: dozens of legs in waves, two neat rows of footfalls.", A("arthropleura"), null, A("lead_trackway")),
                    K("arthropleura_scan", ClueSource.Scan, "arthropleura", "Arthropleura: up to 2.6 m long, ~50 cm wide, many pairs of legs.", A("arthropleura"), null, A("lead_trackway")),
                    K("eryops_scan", ClueSource.Scan, "eryops", "Eryops: four legs and a heavy tail - it would leave toe prints in sets, with drag marks.", null, A("amphibian"), A("lead_other_makers")),
                    K("reptile_scan", ClueSource.Scan, "petrolacosaurus", "Petrolacosaurus: only ~40 cm long - its trackway would be a few centimetres wide.", null, A("reptile")),
                    K("meganeura_legs", ClueSource.Scan, "meganeura", "Meganeura: six legs, basket-like for catching prey in flight.", null, A("griffinfly"), A("lead_oxygen")),
                    K("fragment", ClueSource.Collect, "arthropleura_fragment", "A segmented body-plate fossil from an arthropod about half a metre wide - found in the same rocks as the slab.", A("arthropleura")),
                    K("cyclothem", ClueSource.Scan, "mazon_cyclothem", "The slab's sandstone belongs to ~300 Ma coal measures: the maker lived then.", null, null, A("lead_forest_floor")),
                },
                Conclusion = "The Mazon Creek slab records an Arthropleura crossing a sandy stream bank 300 million years ago."
            },
            new Mystery
            {
                Id = "connected", SiteId = "mazon", Title = "Joined Continents", Question = "How were Earth's continents connected 300 million years ago?",
                Hook = "Sand in the coal swamp came from mountains that now lie on three different continents.",
                StartLeads = A("lead_globe", "lead_jigsaw"), CluesNeeded = 3,
                Hypotheses =
                {
                    H("fixed", "They have always been where they are now", false, "Paleomagnetism, matching fossils and mountain belts, and the plates you watched moving all show otherwise."),
                    H("bridges", "Separate continents linked by narrow land bridges", false, "Land bridges cannot explain why coastlines, mountain belts and glacial scratches line up so exactly when the continents are fitted together."),
                    H("pangaea", "Joined into one supercontinent, Pangaea", true, "Correct. By ~300 Ma the continents were assembling into Pangaea. The Appalachian, Little Atlas and Caledonian mountains were one belt, and Gondwana's ice left matching scratches across today's southern continents."),
                },
                Clues =
                {
                    K("jigsaw", ClueSource.Simulation, "continent_jigsaw", "Coastlines fit, and fossil zones (Mesosaurus, Glossopteris, Lystrosaurus) run continuously across the joined continents.", A("pangaea"), A("fixed", "bridges")),
                    K("sandstone", ClueSource.Collect, "mountain_sandstone", "Sediment from the Central Pangean Mountains - a range now split between North America, Africa and Europe.", A("pangaea"), A("fixed"), A("lead_hadar_ice")),
                    K("paleo_mazon", ClueSource.Visit, "mazon", "The Anchor shows this crust near the equator at 300 Ma; today it lies at 41°N. The land itself moved.", A("pangaea"), A("fixed"), A("lead_globe"), EraId.Pangaea),
                    K("striations", ClueSource.Scan, "glacial_striations", "Glacial scratches in Ethiopia, 300 Ma - part of one ice sheet across joined southern continents.", A("pangaea"), A("bridges", "fixed"), A("lead_jigsaw")),
                    K("globe_probe", ClueSource.Scan, "globe_pangaea", "On the globe at 300 Ma, North America, Europe and Africa touch - no ocean between them.", A("pangaea"), A("fixed")),
                    K("dicroidium_south", ClueSource.Collect, "dicroidium_leaf", "Dicroidium fossils occur on every southern continent.", A("pangaea"), A("fixed")),
                },
                Conclusion = "300 million years ago the continents were assembling into Pangaea; they have since split and drifted to where they are now."
            },
            new Mystery
            {
                Id = "giants", SiteId = "mazon", Title = "Giant Insects", Question = "Why could insects grow so large 300 million years ago?",
                Hook = "A griffinfly with a 70 cm wingspan just flew past your head.",
                StartLeads = A("lead_oxygen"), CluesNeeded = 3,
                Hypotheses =
                {
                    H("oxygen", "Only because oxygen was higher", false, "Oxygen probably helped - insects breathe through tubes that work better in oxygen-rich air - but it can't explain everything: some giant insects lived when oxygen was lower."),
                    H("predators", "Only because nothing flying could eat them", false, "The lack of flying vertebrates mattered: insect size maximums dropped when birds evolved. But higher oxygen likely played a part too."),
                    H("both", "Probably both - and scientists still debate the balance", true, "The best current answer. High oxygen relaxed the limits of insect breathing, and with no birds, bats or pterosaurs yet, large fliers faced little aerial competition. Researchers still argue about how much each mattered."),
                },
                Clues =
                {
                    K("o2_past", ClueSource.Atmosphere, "pangaea", "Anchor reading at 300 Ma: oxygen ~30% (estimates range ~26-35%).", A("oxygen", "both")),
                    K("o2_now", ClueSource.Atmosphere, "present", "Anchor reading today: oxygen 20.9%.", A("oxygen", "both")),
                    K("empty_sky", ClueSource.Observe, "meganeura:Flying", "Watched Meganeura hunting - the only large fliers in this sky are insects.", A("predators", "both"), null, A("lead_sky")),
                    K("birds_now", ClueSource.Scan, "hawk", "Today's skies belong to birds - agile vertebrate hunters that did not exist 300 Ma.", A("predators", "both")),
                    K("meganeura_giant", ClueSource.Scan, "meganeura", "Meganeura: wingspan ~70 cm - bigger than any insect alive today.", A("both")),
                    K("wildfire", ClueSource.Reach, "wildfire_escape", "Escaped a fast-moving wildfire. Charcoal is common in coal of this age: fires thrived in oxygen-rich air.", A("oxygen", "both")),
                },
                Conclusion = "Giant Paleozoic insects probably owed their size to both high oxygen and an empty sky - an open research question."
            },
            new Mystery
            {
                Id = "recovery", SiteId = "ischigualasto", Title = "After the Great Dying", Question = "Who ruled the land 20 million years after the Great Dying?",
                Hook = "The first dinosaurs lived here - but were they in charge?",
                StartLeads = A("lead_ischigualasto", "lead_census"), CluesNeeded = 3,
                Hypotheses =
                {
                    H("dinosaurs", "Dinosaurs already dominated", false, "Not yet. Dinosaurs make up only a few percent of Ischigualasto fossils; they rose to dominance after later extinctions."),
                    H("mix", "A mix: rhynchosaurs, synapsids and crocodile-line reptiles were most common; dinosaurs were rare newcomers", true, "Correct. Rhynchosaurs like Hyperodapedon are the most common fossils, the top predator was the crocodile-line Saurosuchus, and cynodonts - mammal relatives - thrived. Dinosaurs were small players."),
                    H("mammals", "Mammals took over", false, "True mammals were tiny and only just evolving from cynodonts."),
                },
                Clues =
                {
                    K("hyper", ClueSource.Scan, "hyperodapedon", "Hyperodapedon: in lower Ischigualasto layers rhynchosaurs are the most common fossils.", A("mix"), A("dinosaurs")),
                    K("eoraptor", ClueSource.Scan, "eoraptor", "Eoraptor: small, rare, one of the first dinosaurs.", A("mix"), A("dinosaurs")),
                    K("sauro", ClueSource.Scan, "saurosuchus", "Saurosuchus: the top predator is on the crocodile side of the family.", A("mix"), A("dinosaurs")),
                    K("cynodont", ClueSource.Scan, "exaeretodon", "Exaeretodon: a cynodont - mammal relatives thrived here, but true mammals were tiny.", A("mix"), A("mammals")),
                    K("herrera", ClueSource.Scan, "herrerasaurus", "Herrerasaurus: an early predatory dinosaur - but not the biggest predator around.", A("mix")),
                    K("dying_sim", ClueSource.Simulation, "great_dying", "~80% of marine species vanished at 252 Ma; recovery on land took millions of years.", A("mix")),
                    K("strata", ClueSource.Scan, "ischigualasto_strata", "Fossil counts by layer: dinosaurs only a few percent of specimens.", A("mix"), A("dinosaurs")),
                    K("ash", ClueSource.Collect, "ash_sample", "Ash dated to 231.4 Ma pins down when these animals lived.", null, null, A("lead_strata")),
                },
                Conclusion = "At 230 Ma, dinosaurs were rare newcomers among rhynchosaurs, synapsids and crocodile-line reptiles."
            },
            new Mystery
            {
                Id = "sharing", SiteId = "morrison", Title = "A Landscape of Giants", Question = "How did so many giant plant-eaters share one landscape?",
                Hook = "Several species of 20-metre sauropods lived side by side. Surely they competed?",
                StartLeads = A("lead_quarry", "lead_browse"), CluesNeeded = 3,
                Hypotheses =
                {
                    H("compete", "They ate the same plants and simply competed", false, "Their teeth, necks and postures differ in ways that suggest they fed differently."),
                    H("partition", "They fed at different heights and on different plants", true, "Correct - 'niche partitioning'. Brachiosaurus browsed high, Diplodocus swept low with peg-like teeth, Camarasaurus chewed tougher mid-level plants, and Stegosaurus fed near the ground."),
                    H("separate", "They never lived in the same place at the same time", false, "The Carnegie Quarry shows many species buried together in the same river deposit."),
                },
                Clues =
                {
                    K("brachio_high", ClueSource.Observe, "brachiosaurus:HighBrowsing", "Brachiosaurus feeding with its head high in the conifers.", A("partition"), A("compete")),
                    K("diplo_low", ClueSource.Observe, "diplodocus:Grazing", "Diplodocus sweeping its neck low across ferns and horsetails.", A("partition"), A("compete")),
                    K("herd", ClueSource.Observe, "diplodocus:Herding", "A Diplodocus herd on the move - many giants in one place.", null, A("separate")),
                    K("cama", ClueSource.Scan, "camarasaurus", "Camarasaurus: spoon-shaped teeth for tougher plants.", A("partition")),
                    K("quarry", ClueSource.Scan, "carnegie_quarry", "The quarry wall: Diplodocus, Camarasaurus, Stegosaurus and Allosaurus buried together.", null, A("separate")),
                    K("stego_def", ClueSource.Observe, "stegosaurus:Defensive", "A Stegosaurus turned its spiked tail towards a predator - low feeders needed defences too.", A("partition")),
                    K("breakup", ClueSource.Simulation, "pangaea_breakup", "As Pangaea split, the Morrison lay in a seasonally dry basin - plants clustered along rivers.", A("partition")),
                },
                Conclusion = "Morrison giants shared their world by feeding at different heights and on different plants."
            },
            new Mystery
            {
                Id = "whales", SiteId = "kalachitta", Title = "Walking Whales", Question = "How did a land mammal become a whale?",
                Hook = "These red river beds hold skulls of whales that had legs.",
                StartLeads = A("lead_tethys", "lead_ear"), CluesNeeded = 3,
                Hypotheses =
                {
                    H("fish", "Whales descend from fish", false, "Whales are mammals: they breathe air, nurse young and have mammal skeletons. Their ancestors' ankles are those of hoofed mammals."),
                    H("hoofed", "From hoofed land mammals that gradually took to the water", true, "Correct. Indohyus and Pakicetus share the whale ear bone; Pakicetus waded, Ambulocetus swam like an otter, and later whales lost their hind legs. Whales' closest living relatives are hippos."),
                    H("seals", "From seal-like carnivores", false, "Seals evolved separately, from dog-like carnivores, much later."),
                },
                Clues =
                {
                    K("ear", ClueSource.Collect, "involucrum", "Pakicetus ear bone with the thick involucrum - a feature unique to whales.", A("hoofed"), A("fish")),
                    K("paki_wade", ClueSource.Observe, "pakicetus:Wading", "Pakicetus wading on four legs in the shallows.", A("hoofed"), A("fish")),
                    K("ambulo_swim", ClueSource.Observe, "ambulocetus:Swimming", "Ambulocetus swimming by flexing its body and big hind feet.", A("hoofed")),
                    K("indohyus", ClueSource.Scan, "indohyus", "Indohyus: a tiny hoofed mammal with the whale ear feature and heavy wading bones.", A("hoofed"), A("seals")),
                    K("sequence", ClueSource.Simulation, "land_to_sea", "The fossil sequence: legs shrink, nostrils move back, tail flukes appear.", A("hoofed"), A("fish", "seals")),
                    K("tethys_rock", ClueSource.Scan, "nummulite_limestone", "Today's hills hold marine limestone: this was the Tethys shore.", null, null, A("lead_tethys")),
                    K("hippo_link", ClueSource.Scan, "hippo", "Hippos are the closest living relatives of whales.", A("hoofed")),
                },
                Conclusion = "Whales evolved from small hoofed mammals that took to shallow water ~50 million years ago."
            },
            new Mystery
            {
                Id = "walkers", SiteId = "hadar", Title = "Lucy's Walk", Question = "What kind of walker was Australopithecus afarensis?",
                Hook = "Footprints, bones and living animals - three kinds of evidence, one question.",
                StartLeads = A("lead_footprints", "lead_lucy"), CluesNeeded = 3,
                Hypotheses =
                {
                    H("knuckle", "A knuckle-walker, like a chimpanzee", false, "The pelvis, the angled knee and the footprints all show upright walking."),
                    H("modern", "A walker exactly like us who never climbed", false, "Long arms and curved finger bones suggest they still climbed trees; the body proportions differ from ours."),
                    H("mosaic", "An habitual upright walker that could still climb", true, "Correct. A. afarensis walked upright on the ground but kept climbing abilities - a mosaic of old and new features."),
                },
                Clues =
                {
                    K("prints", ClueSource.Scan, "hominin_trackway", "Footprints: heel strike, arch and an in-line big toe.", A("mosaic", "modern"), A("knuckle")),
                    K("walk_obs", ClueSource.Observe, "afarensis:BipedalWalking", "Watched A. afarensis walking upright between the trees.", A("mosaic", "modern"), A("knuckle")),
                    K("forage", ClueSource.Observe, "afarensis:Foraging", "Watched them foraging, using long arms to reach and pull.", A("mosaic")),
                    K("afar_scan", ClueSource.Scan, "afarensis", "Long arms, curved fingers, ape-sized brain.", A("mosaic"), A("modern")),
                    K("lucy", ClueSource.Scan, "lucy_site", "Lucy's pelvis and knee angle: built for upright walking.", A("mosaic", "modern"), A("knuckle")),
                    K("sim_walk", ClueSource.Simulation, "walking_upright", "Compared skeletons: afarensis has a human-like pelvis and knee, but ape-like arms.", A("mosaic"), A("knuckle", "modern")),
                    K("trail_end", ClueSource.Reach, "trail_3", "Followed the trail to its end: a steady upright stride.", A("mosaic", "modern"), A("knuckle")),
                },
                Conclusion = "Australopithecus afarensis walked upright on the ground and still climbed - a mosaic of old and new."
            },
            new Mystery
            {
                Id = "habitat", SiteId = "hadar", Title = "A Changing Landscape", Question = "What was Lucy's world like - and why did it change?",
                Hook = "Today Hadar is desert. It wasn't always.",
                StartLeads = A("lead_pollen"), CluesNeeded = 3,
                Hypotheses =
                {
                    H("rainforest", "Dense rainforest", false, "Grazers like three-toed horses and grass pollen show open, grassy areas too."),
                    H("desert", "A desert, like today", false, "Hippos, lake sediments and tree pollen rule this out."),
                    H("mosaic", "A mosaic of woodland, grassland and water that grew drier over time", true, "Correct. Pollen, animals and sediments show a shifting patchwork, and rift uplift and cooling gradually dried East Africa."),
                },
                Clues =
                {
                    K("pollen", ClueSource.Collect, "pollen_sample", "Pollen from grasses and trees together.", A("mosaic"), A("rainforest", "desert")),
                    K("core", ClueSource.Collect, "sediment_core", "Lake layers alternate with dry-land soils: wet and dry cycles.", A("mosaic"), A("desert")),
                    K("climate_sim", ClueSource.Simulation, "changing_climate", "Rift uplift blocks moist air; the region dries in pulses.", A("mosaic")),
                    K("grazer", ClueSource.Observe, "hipparion:Grazing", "Three-toed horses grazing - grass is here.", A("mosaic"), A("rainforest")),
                    K("browser", ClueSource.Observe, "giraffa:HighBrowsing", "Giraffes browsing acacias - trees are here too.", A("mosaic"), A("desert")),
                    K("today", ClueSource.Visit, "hadar", "Present-day Hadar: arid scrub. The landscape changed.", A("mosaic"), null, null, EraId.Present),
                },
                Conclusion = "Lucy lived in a mosaic of woodland, grassland and water that later dried out."
            },
            new Mystery
            {
                Id = "seashells", SiteId = "hadar", Title = "Shells in the Highlands", Question = "Why is there seashell limestone high in the Ethiopian highlands?",
                Hook = "A boulder at the camp is full of marine shells - carried down from 2,000 m up.",
                StartLeads = A("lead_boulder"), CluesNeeded = 2,
                Hypotheses =
                {
                    H("flood", "A single great flood carried them there", false, "The limestone is hundreds of metres thick, built up layer by layer over millions of years - not one event."),
                    H("sea", "The region was once covered by a shallow sea, later uplifted", true, "Correct. In the Jurassic a shallow sea covered much of Ethiopia; its sediments became the Antalo Limestone, later lifted high by uplift linked to the East African rift and volcanism."),
                    H("birds", "Animals carried the shells there", false, "Whole limestone layers of marine organisms can't be carried in."),
                },
                Clues =
                {
                    K("boulder", ClueSource.Scan, "limestone_boulder", "Shell fragments and ooids - shallow warm-sea features.", A("sea"), A("birds"), A("lead_hadar_sea")),
                    K("visit_sea", ClueSource.Visit, "hadar", "At 150 Ma, this crust lies under a shallow sea.", A("sea"), A("flood"), null, EraId.Jurassic),
                    K("ooids", ClueSource.Collect, "oolite_sand", "Ooid sand forming today in the Jurassic shallows - future oolitic limestone.", A("sea"), A("flood")),
                    K("ammonites", ClueSource.Scan, "ammonite", "Ammonites swimming overhead - their shells end up in the limestone.", A("sea")),
                    K("sea_level", ClueSource.Atmosphere, "jurassic", "Sea level ~100 m higher than today in the Late Jurassic.", A("sea")),
                },
                Conclusion = "The shells formed in a Jurassic sea; the rock was later lifted into the highlands."
            },
            new Mystery
            {
                Id = "future", SiteId = "mazon", Title = "The Next Supercontinent", Question = "What will happen to this crust in 250 million years?",
                Hook = "Plates move a few centimetres a year. Run the film forward.",
                StartLeads = A("lead_globe_future", "lead_future"), CluesNeeded = 2,
                Hypotheses =
                {
                    H("same", "Nothing much - continents will stay put", false, "Plates are moving today at centimetres per year - the same speed that built and broke Pangaea."),
                    H("super", "It will probably be part of a new supercontinent - but which one is uncertain", true, "The honest answer. Models agree the continents will likely gather again, but Pangaea Proxima, Novopangaea and Amasia remain competing hypotheses."),
                    H("stop", "Plate tectonics will stop", false, "Earth's interior is still hot enough to drive plate tectonics for far longer than 250 million years."),
                },
                Clues =
                {
                    K("globe_future", ClueSource.Scan, "globe_future", "Three scenarios on the globe: each gathers the continents differently.", A("super"), A("same", "stop")),
                    K("visit_future", ClueSource.Visit, "mazon", "Scenario view: this crust deep in a supercontinent interior.", A("super"), A("same"), null, EraId.Future),
                    K("cycle_sim", ClueSource.Simulation, "supercontinent_cycle", "Rodinia, Pangaea, and a possible next one: the supercontinent cycle.", A("super"), A("same", "stop")),
                    K("air", ClueSource.Collect, "future_air_sample", "Climate models: a hot, dry interior.", A("super")),
                },
                Conclusion = "This crust will probably join a future supercontinent - but which one is an open scientific question."
            },
        };

        public static Mystery GetMystery(string id) => Mysteries.Find(m => m.Id == id);

        // ================================================================ expeditions

        public static readonly List<Expedition> Expeditions = new List<Expedition>
        {
            new Expedition { Number = 1, Title = "The World of Pangaea", SiteId = "mazon", Era = EraId.Pangaea, MysteryId = "tracks", Blurb = "Explore enormous prehistoric forests, encounter giant arthropods and early relatives of mammals - and find out how the continents were connected." },
            new Expedition { Number = 2, Title = "The Rise of the Dinosaurs", SiteId = "ischigualasto", Era = EraId.Triassic, MysteryId = "recovery", Blurb = "Observe some of the earliest dinosaurs and discover how life recovered after the Permian mass extinction." },
            new Expedition { Number = 3, Title = "The Age of Giants", SiteId = "morrison", Era = EraId.Jurassic, MysteryId = "sharing", Blurb = "Walk Jurassic river plains among sauropods and study dinosaur behaviour as Pangaea breaks apart." },
            new Expedition { Number = 4, Title = "The Age of Mammals", SiteId = "kalachitta", Era = EraId.Eocene, MysteryId = "whales", Blurb = "A warm world after the dinosaurs: watch land mammals take the first steps towards becoming whales." },
            new Expedition { Number = 5, Title = "The Origins of Humanity", SiteId = "hadar", Era = EraId.Pliocene, MysteryId = "walkers", Blurb = "Prehistoric Africa: investigate upright walking, changing environments and our deep family history." },
            new Expedition { Number = 6, Title = "The Next Supercontinent", SiteId = "mazon", Era = EraId.Future, MysteryId = "future", Blurb = "Run plate motions forward 250 million years. A scenario, not a prediction." },
        };

        // ================================================================ quizzes (offline fallback; the backend can override)

        static QuizQuestion Q(string id, string prompt, int correct, string explanation, params string[] choices) => new QuizQuestion { Id = id, Prompt = prompt, Correct = correct, Explanation = explanation, Choices = choices };

        public static readonly Dictionary<string, List<QuizQuestion>> Quizzes = new Dictionary<string, List<QuizQuestion>>
        {
            ["pangaea"] = new List<QuizQuestion>
            {
                Q("p1", "Which animal made the Mazon Creek trackway?", 2, "Two rows of many small prints (Diplichnites) are attributed to Arthropleura.", "Eryops", "Meganeura", "Arthropleura", "Edaphosaurus"),
                Q("p2", "Roughly how much oxygen was in the air 300 million years ago?", 1, "Estimates are ~26-35%, compared with 21% today.", "About 10%", "About 30%", "About 21%", "About 50%"),
                Q("p3", "What are the Appalachian and Little Atlas mountains evidence of?", 0, "They are pieces of one mountain belt from Pangaea's assembly.", "Continents that were once joined", "A meteorite impact", "Ice-age glaciers", "Volcanic hotspots"),
                Q("p4", "Edaphosaurus is most closely related to...", 3, "Synapsids are on the mammal line.", "Dinosaurs", "Lizards", "Frogs", "Mammals"),
            },
            ["triassic"] = new List<QuizQuestion>
            {
                Q("t1", "What were the most common fossils in lower Ischigualasto layers?", 1, "Rhynchosaurs such as Hyperodapedon dominate; dinosaurs are rare.", "Dinosaurs", "Rhynchosaurs", "Mammals", "Pterosaurs"),
                Q("t2", "When was the end-Permian extinction (the Great Dying)?", 2, "About 252 million years ago.", "66 Ma", "201 Ma", "252 Ma", "300 Ma"),
                Q("t3", "Saurosuchus belonged to which group?", 0, "It was a crocodile-line archosaur.", "Crocodile-line archosaurs", "Dinosaurs", "Synapsids", "Amphibians"),
                Q("t4", "How is the Ischigualasto Formation dated so precisely?", 3, "Uranium-lead dating of zircons in volcanic ash beds.", "Counting tree rings", "Carbon-14", "Magnetic stripes", "Zircons in volcanic ash"),
            },
            ["jurassic"] = new List<QuizQuestion>
            {
                Q("j1", "How did several giant sauropods share one landscape?", 2, "Niche partitioning: feeding at different heights and on different plants.", "They hibernated in turns", "They ate each other", "They fed at different heights", "Only one species lived at a time"),
                Q("j2", "What evidence shows Stegosaurus used its tail spikes in defence?", 0, "An Allosaurus vertebra with a spike-shaped puncture wound.", "A wounded Allosaurus tail bone", "Cave paintings", "Tooth marks on plates", "Footprints"),
                Q("j3", "Which ocean was opening 150 million years ago?", 1, "The Central Atlantic opened from ~180 Ma.", "Pacific", "Atlantic", "Indian", "Arctic"),
                Q("j4", "Which is the most common Morrison sauropod?", 3, "Camarasaurus.", "Brachiosaurus", "Diplodocus", "Apatosaurus", "Camarasaurus"),
            },
            ["eocene"] = new List<QuizQuestion>
            {
                Q("e1", "Which ear feature links Pakicetus to whales?", 0, "The thick, dense involucrum.", "The involucrum", "A hole behind the eye", "Horns", "Gills"),
                Q("e2", "Whales' closest living relatives are...", 2, "Hippos (both are artiodactyls).", "Seals", "Sharks", "Hippos", "Dolphins' fish cousins"),
                Q("e3", "The Early Eocene was...", 1, "The Early Eocene Climatic Optimum was a hothouse.", "An ice age", "Much warmer than today", "Exactly like today", "Covered in glaciers"),
                Q("e4", "What was forming as India collided with Asia?", 3, "The Himalaya and Tibetan Plateau.", "The Alps", "The Andes", "The Rockies", "The Himalaya"),
            },
            ["pliocene"] = new List<QuizQuestion>
            {
                Q("l1", "How old is Lucy?", 1, "About 3.2 million years.", "300,000 years", "3.2 million years", "32 million years", "7 million years"),
                Q("l2", "What do the Laetoli footprints show?", 0, "Upright walking with an in-line big toe, 3.66 Ma.", "Upright walking", "Knuckle-walking", "Swimming", "Tree climbing only"),
                Q("l3", "Which features suggest A. afarensis still climbed?", 2, "Long arms and curved finger bones.", "A big brain", "Flat feet", "Curved fingers and long arms", "Short arms"),
                Q("l4", "Lucy's landscape was...", 3, "A mosaic of woodland, grassland and water.", "Rainforest", "Desert", "Tundra", "A mosaic of woodland and grassland"),
            },
        };
    }
}
