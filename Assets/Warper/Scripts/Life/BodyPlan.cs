using UnityEngine;

namespace Warper.Life
{
    public enum BodyKind { Quadruped, Biped, Hominin, Insect, Myriapod, Flyer, Swimmer, Ammonite }
    public enum Pattern { None, Stripes, Spots, Bands }

    /// <summary>Parametric body description (metres). CreatureBuilder turns it into a skinned mesh + rig.</summary>
    public class BodyPlan
    {
        public BodyKind Kind = BodyKind.Quadruped;

        public float BodyLength = 2f, BodyHeight = 0.8f, BodyWidth = 0.7f;
        public float HipHeight = 1f;
        public float ShoulderHeight = -1f;       // < 0 = same as hip
        public float TorsoPitch = 0f;            // hominins: 0 = upright, ~60 = knuckle-walking ape

        public float NeckLength = 0.4f, NeckRadius = 0.15f, NeckPitch = 15f;
        public int NeckSegments = 3;
        public float HeadLength = 0.45f, HeadHeight = 0.25f, HeadWidth = 0.22f, Snout = 0.55f;

        public float TailLength = 1.2f, TailRadius = 0.18f, TailPitch = -8f;
        public int TailSegments = 5;

        public float LegRadius = 0.1f, ForeLegScale = 1f, Sprawl = 0f;
        public float ArmLength = 0.6f;           // bipeds/hominins
        public float WingSpan = 0f, WingChord = 0.2f;
        public int Segments = 10;                // myriapods

        public bool Sail, Plates, TailSpikes, Trunk, TusksDown, Ossicones, Crest, Flukes, DorsalFin, Hair;
        public float SailHeight = 0.8f;

        public Color Base = new Color(0.45f, 0.4f, 0.32f), Belly = new Color(0.7f, 0.65f, 0.55f), Accent = new Color(0.3f, 0.25f, 0.2f);
        public Pattern Pattern = Pattern.None;
        public float PatternScale = 1f;

        public float Shoulder => ShoulderHeight < 0 ? HipHeight : ShoulderHeight;
    }
}
