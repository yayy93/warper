using System.Collections.Generic;
using UnityEngine;

namespace Warper.Data
{
    public static partial class Catalog
    {
        public static readonly List<SiteDef> Sites = BuildSites();
        public static SiteDef Site(string id) => Sites.Find(s => s.Id == id);

        static LayerLook Look(Color sky, Color fog, float fogDensity, Color sun, float sunI, float sunPitch, Color ambSky, Color ambGround,
            Color ground, Color groundAlt, Color wet, Color rock, Color sand, float atmosphere = 1f, float exposure = 1.2f)
            => new LayerLook
            {
                SkyTint = sky, FogColor = fog, FogDensity = fogDensity, SunColor = sun, SunIntensity = sunI, SunPitch = sunPitch,
                AmbientSky = ambSky, AmbientGround = ambGround, Ground = ground, GroundAlt = groundAlt, Wet = wet, Rock = rock, Sand = sand,
                Atmosphere = atmosphere, Exposure = exposure
            };

        static List<SiteDef> BuildSites()
        {
            var sites = new List<SiteDef>();

            // ================================================================= MAZON CREEK (flagship)
            var mazon = new SiteDef
            {
                Id = "mazon", Name = "Mazon Creek", Region = "Illinois, USA", Lat = 41.25, Lon = -88.2,
                Description = "Coal-mine spoil heaps here yield world-famous 309-million-year-old fossils. Follow this crust from the coal swamps, to today's farmland, to a possible future supercontinent."
            };
            mazon.Layers.Add(new LayerDef
            {
                SiteId = "mazon", Era = EraId.Present, Name = "Illinois farmland & fossil camp", Terrain = TerrainStyle.Farmland, WaterLevel = 0.9f,
                Look = Look(C(0.3f, 0.5f, 0.82f), C(0.72f, 0.8f, 0.88f), 0.006f, C(1f, 0.96f, 0.88f), 1.25f, 48, C(0.5f, 0.58f, 0.7f), C(0.3f, 0.3f, 0.22f),
                    C(0.38f, 0.5f, 0.22f), C(0.5f, 0.55f, 0.28f), C(0.25f, 0.22f, 0.15f), C(0.45f, 0.43f, 0.4f), C(0.55f, 0.5f, 0.38f)),
                Plants = { new PlantSpawn(PlantKind.GrassTuft, 55), new PlantSpawn(PlantKind.Oak, 2.2f, cluster: 0.6f), new PlantSpawn(PlantKind.Shrub, 4), new PlantSpawn(PlantKind.CropRow, 30), new PlantSpawn(PlantKind.Horsetail, 5) },
                Creatures = { new CreatureSpawn("hawk", 2) },
                Items = { new ItemSpawn("mazon_fern_fossil", 6, 30), new ItemSpawn("coal_sample", 8, 40), new ItemSpawn("arthropleura_fragment", 10, 45, 0.6f) },
                ScanPoints = { new ScanPointDef("mazon_trackway", ScanShape.TrackwaySlab, 5.5f, 6.5f, 20), new ScanPointDef("mazon_concretion", ScanShape.Concretion, -7f, 9f), new ScanPointDef("mazon_cyclothem", ScanShape.RockLayers, 16f, 22f, -30), new ScanPointDef("equisetum", ScanShape.PlantSpecimen, -12f, -8f) },
                Props = PropSet.ResearchCamp, WeatherOptions = new[] { Weather.Clear, Weather.Clear, Weather.Haze, Weather.Rain },
                Ambience = new[] { "wind", "birds", "insects" }, Confidence = Confidence.High, ConfidenceNote = "Present day.",
                Arrival = new[] { "Mazon Creek, Illinois - present day. The coal mines are gone; their spoil heaps still give up fossils.", "Someone has left a slab with a strange trackway by the camp. What made it?" },
                Evidence = "Observed."
            });
            mazon.Layers.Add(new LayerDef
            {
                SiteId = "mazon", Era = EraId.Pangaea, Name = "Coal-swamp forest", Terrain = TerrainStyle.Swamp, WaterLevel = 0f,
                Look = Look(C(0.42f, 0.55f, 0.62f), C(0.6f, 0.66f, 0.58f), 0.02f, C(1f, 0.92f, 0.75f), 1.05f, 62, C(0.42f, 0.5f, 0.42f), C(0.2f, 0.22f, 0.14f),
                    C(0.24f, 0.26f, 0.14f), C(0.3f, 0.32f, 0.16f), C(0.14f, 0.12f, 0.08f), C(0.35f, 0.33f, 0.3f), C(0.4f, 0.38f, 0.3f), 1.3f, 1.1f),
                Plants = { new PlantSpawn(PlantKind.Lepidodendron, 3.5f, true, 0.4f), new PlantSpawn(PlantKind.Sigillaria, 1.8f, true), new PlantSpawn(PlantKind.Calamites, 4.5f, true, 0.7f), new PlantSpawn(PlantKind.TreeFern, 4f), new PlantSpawn(PlantKind.SeedFern, 8f), new PlantSpawn(PlantKind.GroundFern, 30f), new PlantSpawn(PlantKind.Cordaites, 1.2f) },
                Creatures = { new CreatureSpawn("meganeura", 7, 1, 6, 60), new CreatureSpawn("arthropleura", 4, 1, 10, 55), new CreatureSpawn("edaphosaurus", 4, 2, 18, 80), new CreatureSpawn("eryops", 4, 1, 12, 70), new CreatureSpawn("petrolacosaurus", 6, 1, 5, 40) },
                Items = { new ItemSpawn("lepido_bark", 6, 30), new ItemSpawn("neuropteris_frond", 5, 30), new ItemSpawn("meganeura_wing", 10, 45, 0.7f), new ItemSpawn("peat_sample", 8, 35), new ItemSpawn("mountain_sandstone", 20, 60, 0.8f) },
                ScanPoints = { new ScanPointDef("calamites_specimen", ScanShape.PlantSpecimen, -12f, -8f) },
                Sims = { "continent_jigsaw" },
                WeatherOptions = new[] { Weather.Mist, Weather.Haze, Weather.Rain }, Particles = Particles.Spores, Hazard = Hazard.Wildfire,
                Ambience = new[] { "swamp", "insects", "buzz", "wind" }, Confidence = Confidence.Medium,
                ConfidenceNote = "Plants and animals from Euramerican coal measures; exact mix at this spot is inferred.",
                Evidence = "Coal-ball permineralised plants, Mazon Creek and Commentry fossils, Diplichnites trackways, paleosols.",
                Arrival = new[] { "Temporal destination reached: 300 million years ago. The same crust - now near the equator.", "No grass, no flowers, no birds. The trees are giant clubmosses, and the air holds far more oxygen than today." }
            });
            mazon.Layers.Add(new LayerDef
            {
                SiteId = "mazon", Era = FutureEra, Name = "Supercontinent interior (speculative)", Terrain = TerrainStyle.AridPlain, WaterLevel = -6f, Relief = 1.4f,
                Look = Look(C(0.55f, 0.52f, 0.55f), C(0.85f, 0.68f, 0.52f), 0.012f, C(1f, 0.85f, 0.6f), 1.55f, 70, C(0.7f, 0.55f, 0.45f), C(0.4f, 0.28f, 0.2f),
                    C(0.62f, 0.48f, 0.36f), C(0.56f, 0.4f, 0.3f), C(0.4f, 0.3f, 0.22f), C(0.5f, 0.38f, 0.3f), C(0.7f, 0.58f, 0.44f), 2.2f, 1.4f),
                Plants = { new PlantSpawn(PlantKind.Lichen, 6), new PlantSpawn(PlantKind.Thornbush, 1.2f) },
                Items = { new ItemSpawn("future_air_sample", 5, 20) },
                ScanPoints = { new ScanPointDef("future_scenario", ScanShape.Marker, 4f, 7f) },
                Sims = { "supercontinent_cycle" },
                WeatherOptions = new[] { Weather.Dust, Weather.Haze }, Particles = Particles.Dust,
                Ambience = new[] { "wind" }, Confidence = Confidence.Low,
                ConfidenceNote = "Speculative scenario. Plate models suggest this crust ends up deep inside a supercontinent; climate models suggest a very hot, dry interior.",
                Evidence = "Plate-motion extrapolation and climate modelling of future supercontinents. Life shown only as generic hardy ground cover - future species are not predicted.",
                Arrival = new[] { "Temporal destination: about 250 million years in the future. This is a model scenario, not a prediction.", "If the oceans close again, this crust could sit thousands of kilometres from any sea. The Sun is a little brighter than today." }
            });
            sites.Add(mazon);

            // ================================================================= ISCHIGUALASTO
            var isch = new SiteDef
            {
                Id = "ischigualasto", Name = "Ischigualasto", Region = "San Juan, Argentina", Lat = -30.0, Lon = -67.9,
                Description = "The 'Valley of the Moon' preserves some of the earliest dinosaurs, in rocks dated by volcanic ash to ~231 Ma."
            };
            isch.Layers.Add(new LayerDef
            {
                SiteId = "ischigualasto", Era = EraId.Present, Name = "Valley of the Moon badlands", Terrain = TerrainStyle.Badlands, WaterLevel = -8f,
                Look = Look(C(0.28f, 0.5f, 0.88f), C(0.8f, 0.82f, 0.85f), 0.004f, C(1f, 0.95f, 0.85f), 1.4f, 55, C(0.55f, 0.62f, 0.75f), C(0.45f, 0.38f, 0.32f),
                    C(0.65f, 0.55f, 0.48f), C(0.6f, 0.45f, 0.38f), C(0.4f, 0.35f, 0.3f), C(0.78f, 0.75f, 0.7f), C(0.75f, 0.7f, 0.6f)),
                Plants = { new PlantSpawn(PlantKind.Thornbush, 3), new PlantSpawn(PlantKind.Cactus, 0.8f), new PlantSpawn(PlantKind.GrassTuft, 8) },
                Creatures = { new CreatureSpawn("condor", 2) },
                Items = { new ItemSpawn("triassic_bone_fragment", 8, 40, 0.6f) },
                ScanPoints = { new ScanPointDef("ischigualasto_strata", ScanShape.RockLayers, 10f, 12f, -20), new ScanPointDef("eoraptor_site", ScanShape.Marker, -6f, 8f) },
                Props = PropSet.ResearchCamp, WeatherOptions = new[] { Weather.Clear, Weather.Dust },
                Ambience = new[] { "wind" }, Confidence = Confidence.High, ConfidenceNote = "Present day.",
                Arrival = new[] { "Ischigualasto, Argentina - present day. The coloured layers are river and floodplain sediments laid down 231-229 million years ago." }
            });
            isch.Layers.Add(new LayerDef
            {
                SiteId = "ischigualasto", Era = EraId.Triassic, Name = "Triassic floodplain", Terrain = TerrainStyle.Floodplain, WaterLevel = 0f,
                Look = Look(C(0.4f, 0.52f, 0.72f), C(0.82f, 0.74f, 0.64f), 0.008f, C(1f, 0.9f, 0.72f), 1.45f, 58, C(0.6f, 0.58f, 0.6f), C(0.4f, 0.3f, 0.22f),
                    C(0.52f, 0.36f, 0.26f), C(0.42f, 0.4f, 0.24f), C(0.28f, 0.2f, 0.15f), C(0.55f, 0.42f, 0.35f), C(0.7f, 0.58f, 0.42f), 1.1f, 1.3f),
                Plants = { new PlantSpawn(PlantKind.Dicroidium, 3.5f, cluster: 0.5f), new PlantSpawn(PlantKind.Conifer, 1.5f), new PlantSpawn(PlantKind.Horsetail, 6f, true), new PlantSpawn(PlantKind.GroundFern, 10f), new PlantSpawn(PlantKind.Cycad, 1f) },
                Creatures = { new CreatureSpawn("hyperodapedon", 12, 4, 12, 80), new CreatureSpawn("eoraptor", 3, 1, 14, 60), new CreatureSpawn("herrerasaurus", 2, 1, 30, 90), new CreatureSpawn("exaeretodon", 5, 2, 15, 70), new CreatureSpawn("saurosuchus", 1, 1, 45, 95), new CreatureSpawn("ischigualastia", 4, 4, 25, 85) },
                Items = { new ItemSpawn("dicroidium_leaf", 5, 30), new ItemSpawn("rhynchosaur_tooth", 8, 45), new ItemSpawn("ash_sample", 10, 50), new ItemSpawn("red_mudstone", 6, 35, 0.7f) },
                Sims = { "great_dying" },
                WeatherOptions = new[] { Weather.Clear, Weather.Haze, Weather.Rain }, Particles = Particles.Pollen,
                Ambience = new[] { "wind", "water", "insects" }, Confidence = Confidence.Medium,
                ConfidenceNote = "Animal mix based on fossil counts from the Ischigualasto Formation; vegetation from its plant fossils.",
                Evidence = "U-Pb dated ash beds (231.4-225.9 Ma), >1,000 vertebrate specimens, Dicroidium flora.",
                Arrival = new[] { "Temporal destination reached: 230 million years ago. About 20 million years after the Great Dying.", "Look around: most of the animals here are not dinosaurs. The first dinosaurs are still rare newcomers." }
            });
            sites.Add(isch);

            // ================================================================= MORRISON
            var morrison = new SiteDef
            {
                Id = "morrison", Name = "Dinosaur National Monument", Region = "Utah-Colorado, USA", Lat = 40.44, Lon = -109.3,
                Description = "The Morrison Formation's Carnegie Quarry holds ~1,500 dinosaur bones still in the rock."
            };
            morrison.Layers.Add(new LayerDef
            {
                SiteId = "morrison", Era = EraId.Present, Name = "Quarry & sagebrush", Terrain = TerrainStyle.Badlands, WaterLevel = -6f, Relief = 0.8f,
                Look = Look(C(0.27f, 0.48f, 0.86f), C(0.8f, 0.83f, 0.87f), 0.004f, C(1f, 0.96f, 0.9f), 1.35f, 50, C(0.55f, 0.62f, 0.78f), C(0.4f, 0.36f, 0.3f),
                    C(0.6f, 0.52f, 0.42f), C(0.5f, 0.52f, 0.46f), C(0.4f, 0.35f, 0.3f), C(0.72f, 0.65f, 0.55f), C(0.72f, 0.66f, 0.55f)),
                Plants = { new PlantSpawn(PlantKind.Sagebrush, 22), new PlantSpawn(PlantKind.Conifer, 0.6f), new PlantSpawn(PlantKind.GrassTuft, 12) },
                Creatures = { new CreatureSpawn("hawk", 2) },
                Items = { new ItemSpawn("morrison_bone", 8, 40, 0.7f) },
                ScanPoints = { new ScanPointDef("carnegie_quarry", ScanShape.QuarryWall, 0f, 14f, 0), new ScanPointDef("morrison_strata", ScanShape.RockLayers, -14f, 6f, 60) },
                Props = PropSet.ResearchCamp, WeatherOptions = new[] { Weather.Clear, Weather.Haze },
                Ambience = new[] { "wind", "birds" }, Confidence = Confidence.High, ConfidenceNote = "Present day.",
                Arrival = new[] { "Dinosaur National Monument - present day. Ahead of you: the Carnegie Quarry wall, packed with Jurassic bones." }
            });
            morrison.Layers.Add(new LayerDef
            {
                SiteId = "morrison", Era = EraId.Jurassic, Name = "Morrison river plain", Terrain = TerrainStyle.RiverForest, WaterLevel = 0f,
                Look = Look(C(0.35f, 0.52f, 0.75f), C(0.74f, 0.77f, 0.75f), 0.007f, C(1f, 0.94f, 0.8f), 1.35f, 52, C(0.55f, 0.6f, 0.62f), C(0.32f, 0.3f, 0.22f),
                    C(0.4f, 0.42f, 0.25f), C(0.52f, 0.46f, 0.32f), C(0.25f, 0.22f, 0.16f), C(0.55f, 0.5f, 0.42f), C(0.68f, 0.6f, 0.45f)),
                Plants = { new PlantSpawn(PlantKind.Araucaria, 1.4f, cluster: 0.5f), new PlantSpawn(PlantKind.Conifer, 1.6f), new PlantSpawn(PlantKind.Ginkgo, 1f), new PlantSpawn(PlantKind.Cycad, 3f), new PlantSpawn(PlantKind.TreeFern, 1.8f), new PlantSpawn(PlantKind.Horsetail, 8f, true), new PlantSpawn(PlantKind.GroundFern, 18f) },
                Creatures = { new CreatureSpawn("diplodocus", 5, 5, 35, 95), new CreatureSpawn("brachiosaurus", 2, 1, 40, 95), new CreatureSpawn("camarasaurus", 4, 4, 35, 95), new CreatureSpawn("stegosaurus", 3, 1, 22, 80), new CreatureSpawn("allosaurus", 2, 1, 45, 100), new CreatureSpawn("dryosaurus", 6, 3, 15, 70), new CreatureSpawn("pterosaur", 3) },
                Items = { new ItemSpawn("araucaria_cone", 6, 35), new ItemSpawn("gastrolith", 10, 50), new ItemSpawn("bentonite_sample", 8, 45), new ItemSpawn("allosaurus_tooth", 12, 60, 0.6f) },
                Sims = { "pangaea_breakup" },
                WeatherOptions = new[] { Weather.Clear, Weather.Haze, Weather.Mist }, Particles = Particles.Pollen,
                Ambience = new[] { "wind", "water", "insects" }, Confidence = Confidence.Medium,
                ConfidenceNote = "Fauna and flora from the Morrison Formation; group sizes and behaviours are interpretations.",
                Evidence = "Carnegie Quarry and other bone beds, sauropod trackways, fossil soils showing a seasonally dry climate.",
                Arrival = new[] { "Temporal destination reached: 150 million years ago. This crust has drifted since Pangaea - the Atlantic is opening far to the east.", "Keep your distance and watch: how do so many giants share one landscape?" }
            });
            sites.Add(morrison);

            // ================================================================= KALA CHITTA / KULDANA
            var pak = new SiteDef
            {
                Id = "kalachitta", Name = "Kala Chitta Hills", Region = "Punjab, Pakistan", Lat = 33.6, Lon = 72.4,
                Description = "Red river sediments of the Kuldana Formation preserve Pakicetus, one of the earliest whales, beside marine limestones of the vanished Tethys Sea."
            };
            pak.Layers.Add(new LayerDef
            {
                SiteId = "kalachitta", Era = EraId.Present, Name = "Dry foothills", Terrain = TerrainStyle.DryHills, WaterLevel = -9f,
                Look = Look(C(0.32f, 0.5f, 0.82f), C(0.84f, 0.8f, 0.74f), 0.005f, C(1f, 0.95f, 0.85f), 1.4f, 55, C(0.6f, 0.62f, 0.72f), C(0.45f, 0.38f, 0.3f),
                    C(0.62f, 0.5f, 0.38f), C(0.55f, 0.52f, 0.36f), C(0.4f, 0.32f, 0.25f), C(0.68f, 0.62f, 0.55f), C(0.75f, 0.68f, 0.55f)),
                Plants = { new PlantSpawn(PlantKind.Thornbush, 5), new PlantSpawn(PlantKind.GrassTuft, 18), new PlantSpawn(PlantKind.Acacia, 0.6f) },
                Creatures = { new CreatureSpawn("vulture", 2) },
                Items = { new ItemSpawn("nummulitic_chip", 6, 35) },
                ScanPoints = { new ScanPointDef("nummulite_limestone", ScanShape.Limestone, 9f, 10f), new ScanPointDef("kuldana_redbeds", ScanShape.RockLayers, -10f, 8f, 40) },
                Props = PropSet.ResearchCamp, WeatherOptions = new[] { Weather.Clear, Weather.Dust, Weather.Haze },
                Ambience = new[] { "wind", "birds" }, Confidence = Confidence.High, ConfidenceNote = "Present day.",
                Arrival = new[] { "The Kala Chitta Hills, Pakistan - present day, over 1,000 km from the sea. Yet that grey limestone is packed with marine fossils." }
            });
            pak.Layers.Add(new LayerDef
            {
                SiteId = "kalachitta", Era = EraId.Eocene, Name = "Tethys coastal plain", Terrain = TerrainStyle.Coast, WaterLevel = 0f,
                Look = Look(C(0.38f, 0.56f, 0.7f), C(0.76f, 0.82f, 0.8f), 0.009f, C(1f, 0.93f, 0.8f), 1.4f, 60, C(0.55f, 0.62f, 0.6f), C(0.3f, 0.3f, 0.2f),
                    C(0.4f, 0.4f, 0.22f), C(0.55f, 0.35f, 0.25f), C(0.25f, 0.2f, 0.14f), C(0.5f, 0.45f, 0.4f), C(0.82f, 0.75f, 0.58f), 1.2f, 1.25f),
                Plants = { new PlantSpawn(PlantKind.Palm, 2.5f, cluster: 0.4f), new PlantSpawn(PlantKind.Nypa, 6f, true), new PlantSpawn(PlantKind.Broadleaf, 2f), new PlantSpawn(PlantKind.Shrub, 6f), new PlantSpawn(PlantKind.GroundFern, 14f) },
                Creatures = { new CreatureSpawn("pakicetus", 5, 1, 10, 60), new CreatureSpawn("indohyus", 5, 2, 8, 55), new CreatureSpawn("ambulocetus", 3, 1, 20, 70), new CreatureSpawn("anthracobune", 3, 3, 25, 80) },
                Items = { new ItemSpawn("involucrum", 8, 40), new ItemSpawn("nummulites", 12, 55), new ItemSpawn("red_bed_mud", 6, 30, 0.8f) },
                Sims = { "land_to_sea" },
                WeatherOptions = new[] { Weather.Haze, Weather.Mist, Weather.Rain, Weather.Clear }, Particles = Particles.Fireflies,
                Ambience = new[] { "surf", "insects", "birds" }, Confidence = Confidence.Medium,
                ConfidenceNote = "Pakicetus and relatives from the Kuldana Formation; the tropical coastal vegetation is inferred from regional plant fossils and climate models.",
                Evidence = "Kuldana red beds (river deposits), Pakicetus skulls with involucrum, Nummulites limestones, isotopes from teeth.",
                Arrival = new[] { "Temporal destination reached: 50 million years ago. A hothouse world - and this crust sits on the shore of the Tethys Sea.", "Watch the water's edge. Some of these mammals are spending more and more time in it." }
            });
            sites.Add(pak);

            // ================================================================= HADAR (four eras on one piece of crust)
            var hadar = new SiteDef
            {
                Id = "hadar", Name = "Hadar", Region = "Afar, Ethiopia", Lat = 11.1, Lon = 40.6,
                Description = "Where Lucy was found. Follow this crust through four eras: Gondwanan ice, a Jurassic sea, Lucy's woodland, and today's desert."
            };
            hadar.Layers.Add(new LayerDef
            {
                SiteId = "hadar", Era = EraId.Present, Name = "Afar desert & field camp", Terrain = TerrainStyle.AridPlain, WaterLevel = -1.5f,
                Look = Look(C(0.35f, 0.52f, 0.8f), C(0.86f, 0.82f, 0.74f), 0.005f, C(1f, 0.95f, 0.85f), 1.55f, 62, C(0.62f, 0.65f, 0.72f), C(0.5f, 0.42f, 0.32f),
                    C(0.72f, 0.62f, 0.48f), C(0.62f, 0.55f, 0.42f), C(0.45f, 0.38f, 0.3f), C(0.5f, 0.45f, 0.42f), C(0.8f, 0.72f, 0.58f)),
                Plants = { new PlantSpawn(PlantKind.Acacia, 1.2f), new PlantSpawn(PlantKind.Thornbush, 5f), new PlantSpawn(PlantKind.GrassTuft, 10f) },
                Creatures = { new CreatureSpawn("vulture", 2) },
                Items = { new ItemSpawn("bovid_tooth", 8, 40, 0.6f), new ItemSpawn("basalt_chip", 6, 30) },
                ScanPoints = { new ScanPointDef("lucy_site", ScanShape.Marker, 6f, 9f), new ScanPointDef("hadar_formation", ScanShape.RockLayers, -12f, 12f, 30), new ScanPointDef("limestone_boulder", ScanShape.Limestone, -8f, -9f) },
                Props = PropSet.ResearchCamp, WeatherOptions = new[] { Weather.Clear, Weather.Dust },
                Ambience = new[] { "wind" }, Confidence = Confidence.High, ConfidenceNote = "Present day.",
                Arrival = new[] { "Hadar, Ethiopia - present day. In 1974, a partial skeleton nicknamed Lucy was found in these gullies.", "Hot, dry and eroding - the erosion is what exposes the fossils." }
            });
            hadar.Layers.Add(new LayerDef
            {
                SiteId = "hadar", Era = EraId.Pliocene, Name = "Lucy's woodland mosaic", Terrain = TerrainStyle.LakeSavanna, WaterLevel = 0f,
                Look = Look(C(0.33f, 0.52f, 0.8f), C(0.84f, 0.82f, 0.74f), 0.006f, C(1f, 0.92f, 0.78f), 1.45f, 40, C(0.6f, 0.62f, 0.66f), C(0.4f, 0.35f, 0.25f),
                    C(0.58f, 0.52f, 0.3f), C(0.42f, 0.45f, 0.22f), C(0.3f, 0.25f, 0.18f), C(0.5f, 0.45f, 0.4f), C(0.72f, 0.65f, 0.5f)),
                Plants = { new PlantSpawn(PlantKind.Acacia, 2.2f, cluster: 0.5f), new PlantSpawn(PlantKind.Broadleaf, 1f, cluster: 0.8f), new PlantSpawn(PlantKind.GrassTuft, 70f), new PlantSpawn(PlantKind.Shrub, 3f), new PlantSpawn(PlantKind.Reeds, 8f, true) },
                Creatures = { new CreatureSpawn("afarensis", 6, 6, 18, 45), new CreatureSpawn("hipparion", 8, 4, 30, 90), new CreatureSpawn("deinotherium", 2, 1, 40, 95), new CreatureSpawn("giraffa", 3, 3, 35, 90), new CreatureSpawn("aepyceros", 8, 4, 25, 90), new CreatureSpawn("dinofelis", 1, 1, 60, 100), new CreatureSpawn("hippo", 3, 1, 30, 90) },
                Items = { new ItemSpawn("sidi_hakoma_tuff", 8, 40), new ItemSpawn("sediment_core", 6, 30), new ItemSpawn("pollen_sample", 10, 45), new ItemSpawn("hipparion_tooth", 12, 60, 0.6f) },
                ScanPoints = { new ScanPointDef("hominin_trackway", ScanShape.Footprints, 3f, 12f, 10) },
                Reach = { new ReachDef("trail_1", "Footprint trail - marker 1", 6f, 24f), new ReachDef("trail_2", "Footprint trail - marker 2", 14f, 38f), new ReachDef("trail_3", "Footprint trail - end", 26f, 50f) },
                Sims = { "walking_upright", "changing_climate" },
                WeatherOptions = new[] { Weather.Clear, Weather.Haze, Weather.Dust }, Particles = Particles.Dust,
                Ambience = new[] { "wind", "birds", "insects" }, Confidence = Confidence.High,
                ConfidenceNote = "Fauna from Hadar's fossil record; habitat from pollen, soil carbonates and the animals themselves. Footprint trail modelled on Laetoli, Tanzania (3.66 Ma).",
                Evidence = "A.L. 288-1 'Lucy', A.L. 333 'First Family', Sidi Hakoma and Kada Hadar tuffs, Laetoli trackways.",
                Arrival = new[] { "Temporal destination reached: 3 million years ago. Woodland, grass and a lake - not the desert you just left.", "There - at the edge of the trees. They are walking upright." }
            });
            hadar.Layers.Add(new LayerDef
            {
                SiteId = "hadar", Era = EraId.Jurassic, Name = "Shallow Tethyan sea", Terrain = TerrainStyle.Shoal, WaterLevel = 0f,
                Look = Look(C(0.3f, 0.52f, 0.85f), C(0.78f, 0.86f, 0.9f), 0.005f, C(1f, 0.96f, 0.88f), 1.45f, 60, C(0.6f, 0.72f, 0.8f), C(0.55f, 0.55f, 0.45f),
                    C(0.68f, 0.64f, 0.52f), C(0.62f, 0.6f, 0.5f), C(0.5f, 0.48f, 0.4f), C(0.6f, 0.58f, 0.52f), C(0.72f, 0.68f, 0.56f)),
                Plants = { },
                Creatures = { new CreatureSpawn("ammonite", 12, 1, 8, 60), new CreatureSpawn("ichthyosaur", 2, 1, 25, 90), new CreatureSpawn("pterosaur", 2) },
                Items = { new ItemSpawn("ammonite_shell", 5, 20), new ItemSpawn("oolite_sand", 4, 18) },
                WeatherOptions = new[] { Weather.Clear, Weather.Haze },
                Ambience = new[] { "surf", "wind" }, Confidence = Confidence.Medium,
                ConfidenceNote = "Marine limestones of this age (Antalo Limestone) cover much of Ethiopia; this exact shoal and its animals are illustrative.",
                Evidence = "Antalo Limestone and Adigrat Sandstone successions; ammonite and bivalve faunas of the Ethiopian Jurassic.",
                Arrival = new[] { "Temporal destination reached: 150 million years ago. The Anchor found a small shoal to keep you dry.", "Everything around you will one day be limestone - the same kind of rock now found high in the Ethiopian highlands." }
            });
            hadar.Layers.Add(new LayerDef
            {
                SiteId = "hadar", Era = EraId.Pangaea, Name = "Gondwanan ice margin", Terrain = TerrainStyle.Glacial, WaterLevel = -2f,
                Look = Look(C(0.42f, 0.55f, 0.75f), C(0.8f, 0.85f, 0.9f), 0.012f, C(0.95f, 0.95f, 1f), 1.1f, 22, C(0.7f, 0.78f, 0.88f), C(0.55f, 0.58f, 0.62f),
                    C(0.78f, 0.8f, 0.84f), C(0.66f, 0.72f, 0.8f), C(0.5f, 0.55f, 0.6f), C(0.45f, 0.45f, 0.48f), C(0.62f, 0.62f, 0.64f), 1f, 1.1f),
                Plants = { new PlantSpawn(PlantKind.Lichen, 2f) },
                Items = { new ItemSpawn("tillite_sample", 5, 25), new ItemSpawn("dropstone", 8, 35) },
                ScanPoints = { new ScanPointDef("glacial_striations", ScanShape.Striations, 5f, 7f, 25) },
                WeatherOptions = new[] { Weather.Snow, Weather.Clear, Weather.Mist }, Particles = Particles.Snow,
                Ambience = new[] { "wind" }, Confidence = Confidence.Low,
                ConfidenceNote = "Late Paleozoic glacial deposits (Edaga Arbi Glacials) occur in northern Ethiopia; the extent of ice at this exact spot is uncertain.",
                Evidence = "Glacial tillites and striated pavements across Gondwana: southern Africa, South America, India, Antarctica, Australia - and Ethiopia.",
                Arrival = new[] { "Temporal destination reached: 300 million years ago. The same crust as Lucy's woodland - but here it lies far to the south, in Gondwana, near an ice sheet.", "At this moment, the Mazon Creek crust is a steaming equatorial swamp. Same planet, same time." }
            });
            sites.Add(hadar);

            return sites;
        }
    }
}
