using System.Collections.Generic;
using UnityEngine;
using Warper.Life;

namespace Warper.Data
{
    public enum EraId { Present, Pangaea, Triassic, Jurassic, Eocene, Pliocene, Future }
    public enum Confidence { High, Medium, Low }

    public class Atmosphere
    {
        public string O2, CO2, Temp, SeaLevel, Note;
        public float O2Percent;
    }

    public class EraInfo
    {
        public EraId Id;
        public string Key;          // backend id: present, pangaea, ...
        public float Ma;
        public string Title;        // "The World of Pangaea"
        public string Period;       // "Late Carboniferous"
        public string Summary;
        public Atmosphere Air;
        public Confidence Confidence;
        public string ConfidenceNote;
    }

    public enum TerrainStyle { Swamp, Floodplain, RiverForest, Coast, LakeSavanna, Farmland, Badlands, DryHills, AridPlain, Glacial, Shoal }

    public enum PlantKind
    {
        Lepidodendron, Sigillaria, Calamites, TreeFern, SeedFern, GroundFern, Cordaites,
        Dicroidium, Conifer, Horsetail, Cycad, Ginkgo, Araucaria,
        Palm, Broadleaf, Nypa, Shrub, Acacia, GrassTuft, Reeds,
        Oak, CropRow, Sagebrush, Cactus, Thornbush, Lichen
    }

    public enum Weather { Clear, Haze, Mist, Rain, Dust, Snow }
    public enum Particles { None, Spores, Pollen, Dust, Snow, Embers, Fireflies }
    public enum PropSet { None, ResearchCamp, QuarryWall, FieldStation, SignPost }
    public enum Hazard { None, Wildfire }

    public class PlantSpawn
    {
        public PlantKind Kind; public float Density; public bool InWater; public float Cluster;
        public PlantSpawn(PlantKind k, float density, bool inWater = false, float cluster = 0) { Kind = k; Density = density; InWater = inWater; Cluster = cluster; }
    }

    public class CreatureSpawn
    {
        public string Species; public int Count; public int GroupSize; public float MinDist, MaxDist;
        public CreatureSpawn(string s, int count, int group = 1, float minDist = 15, float maxDist = 90) { Species = s; Count = count; GroupSize = group; MinDist = minDist; MaxDist = maxDist; }
    }

    /// <summary>Collectable item placement. Chance &lt; 1 makes a "newly exposed" find that varies between visits.</summary>
    public class ItemSpawn
    {
        public string Item; public float MinDist, MaxDist, Chance; public Vector2? At;
        public ItemSpawn(string item, float minDist = 8, float maxDist = 60, float chance = 1f, Vector2? at = null) { Item = item; MinDist = minDist; MaxDist = maxDist; Chance = chance; At = at; }
    }

    public enum ScanShape { TrackwaySlab, RockLayers, QuarryWall, Marker, PlantSpecimen, Footprints, Concretion, Limestone, Striations }

    /// <summary>A static thing in a layer you can scan (a fossil slab, rock layers, a site marker...).</summary>
    public class ScanPointDef
    {
        public string Id; public ScanShape Shape; public Vector2 At; public float Yaw;
        public ScanPointDef(string id, ScanShape shape, float x, float z, float yaw = 0) { Id = id; Shape = shape; At = new Vector2(x, z); Yaw = yaw; }
    }

    public class ReachDef
    {
        public string Id, Label; public Vector2 At;
        public ReachDef(string id, string label, float x, float z) { Id = id; Label = label; At = new Vector2(x, z); }
    }

    public class LayerLook
    {
        public Color SkyTint = new Color(0.5f, 0.5f, 0.5f), SkyGround = new Color(0.37f, 0.35f, 0.34f);
        public float Atmosphere = 1f, Exposure = 1.2f, SunSize = 0.04f;
        public Color SunColor = new Color(1f, 0.95f, 0.85f); public float SunIntensity = 1.2f;
        public float SunPitch = 45, SunYaw = 30;
        public Color FogColor = new Color(0.7f, 0.75f, 0.8f); public float FogDensity = 0.008f;
        public Color AmbientSky = new Color(0.45f, 0.5f, 0.6f), AmbientGround = new Color(0.25f, 0.22f, 0.18f);
        public Color Ground = new Color(0.35f, 0.3f, 0.2f), GroundAlt = new Color(0.3f, 0.35f, 0.2f), Wet = new Color(0.18f, 0.15f, 0.1f),
                     Rock = new Color(0.45f, 0.42f, 0.4f), Sand = new Color(0.7f, 0.62f, 0.45f);
        public Color WaterShallow = new Color(0.25f, 0.4f, 0.3f, 0.8f), WaterDeep = new Color(0.05f, 0.15f, 0.12f, 0.95f);
    }

    public class LayerDef
    {
        public string SiteId;
        public EraId Era;
        public string Name;                 // "Coal-swamp forest"
        public TerrainStyle Terrain;
        public float Relief = 1f;
        public float WaterLevel = 0f;
        public LayerLook Look = new LayerLook();
        public List<PlantSpawn> Plants = new List<PlantSpawn>();
        public List<CreatureSpawn> Creatures = new List<CreatureSpawn>();
        public List<ItemSpawn> Items = new List<ItemSpawn>();
        public List<ScanPointDef> ScanPoints = new List<ScanPointDef>();
        public List<ReachDef> Reach = new List<ReachDef>();
        public List<string> Sims = new List<string>();
        public PropSet Props = PropSet.None;
        public Weather[] WeatherOptions = { Weather.Clear };
        public Particles Particles = Particles.None;
        public Hazard Hazard = Hazard.None;
        public string[] Ambience = { "wind" };
        public string[] Arrival = new string[0];
        public Confidence Confidence = Confidence.Medium;
        public string ConfidenceNote = "";
        public string Evidence = "";        // what the reconstruction is based on
    }

    public class SiteDef
    {
        public string Id, Name, Region, Description;
        public double Lat, Lon;
        public List<LayerDef> Layers = new List<LayerDef>();
        public LayerDef Layer(EraId era) => Layers.Find(l => l.Era == era);
    }

    public class Expedition
    {
        public int Number;
        public string Title, SiteId, Blurb, MysteryId;
        public EraId Era;
    }

    public enum Movement { Walk, Fly, Swim, Amphibious }

    public enum Behavior { None, Wandering, Grazing, HighBrowsing, Herding, Stalking, Fleeing, Defensive, Resting, Flying, Swimming, Wading, Foraging, BipedalWalking, Climbing, Drinking }

    public class SpeciesDef
    {
        public string Id, Name, Scientific, Group, EraKey, Size, Diet, Pronunciation;
        public string[] Facts;
        public Confidence Confidence; public string ConfidenceNote;
        public BodyPlan Body;
        public Movement Movement = Movement.Walk;
        public float WalkSpeed = 1.2f, RunSpeed = 4f;
        public float FleeDistance = 0;      // flee from the player if closer than this
        public bool Predator, Herd, CanDefend, HighBrowser, Curious;
        public string Sound = "grunt";
        public Behavior[] Behaviors = { Behavior.Wandering, Behavior.Grazing, Behavior.Resting };
    }

    public enum ItemKind { Fossil, Specimen, Rock, Sediment }
    public enum ItemShape { LeafSlab, WingSlab, Bark, Bone, Tooth, RockChunk, SedimentCore, Cone, Shells, Ash, Concretion, EarBone, Pollen }

    public class ItemDef
    {
        public string Id, Name, Description, Fact;
        public ItemKind Kind; public ItemShape Shape;
        public Color Color = new Color(0.5f, 0.45f, 0.4f), Accent = new Color(0.25f, 0.22f, 0.2f);
        public Confidence Confidence = Confidence.High;
    }

    public class ScanInfo
    {
        public string Id, Title, Subtitle, Body;
        public Confidence Confidence = Confidence.High; public string ConfidenceNote = "";
        /// <summary>Optional: shown instead once the named clue has been found (e.g. an identified fossil).</summary>
        public string RevealClue, RevealTitle, RevealBody;
    }

    // ---------------------------------------------------------------- mysteries & journal

    public enum ClueSource { Scan, Collect, Observe, Simulation, Visit, Reach, Atmosphere, Conclude }

    public class Hypothesis
    {
        public string Id, Text, Verdict; public bool Correct;
    }

    public class Clue
    {
        public string Id, Mystery;
        public ClueSource Source;
        public string Target;       // species/item/scan/sim id, "species:Behavior" for Observe, site id for Visit, era key for Atmosphere
        public EraId? Era;          // only counts in this era (null = any)
        public string Site;         // only counts at this site (null = any)
        public string Learned;      // journal text
        public string[] Supports = new string[0];
        public string[] Refutes = new string[0];
        public string[] Leads = new string[0];
    }

    public class Mystery
    {
        public string Id, Title, Question, Hook, SiteId, Conclusion;
        public int CluesNeeded = 3;
        public List<Hypothesis> Hypotheses = new List<Hypothesis>();
        public List<Clue> Clues = new List<Clue>();
        public string[] StartLeads = new string[0];
    }

    public class Lead
    {
        public string Id, Text, SiteId; public EraId? Era;
    }

    public class QuizQuestion
    {
        public string Id, Prompt, Explanation; public string[] Choices; public int Correct;
    }
}
