using System.Collections.Generic;
using UnityEngine;
using Warper.Data;

namespace Warper.Life
{
    /// <summary>Procedural animation for rigs made by CreatureBuilder: gaits, tail sway, head look, wing beats.</summary>
    public class CreatureRig : MonoBehaviour
    {
        public class Limb
        {
            public Transform Upper, Lower;
            public float Phase, Length;
            public int Side;
            public bool Fore;
            public Quaternion UpperBind, LowerBind;
        }

        public struct Pose
        {
            public float Speed;          // m/s over ground
            public float MaxSpeed;
            public Behavior Behavior;
            public Vector3? LookAt;      // world position
            public float HeadDown;       // 0..1 (grazing / drinking)
            public float HeadUp;         // 0..1 (high browsing)
            public float Alarm;          // 0..1 (defensive tail swings etc.)
            public float Turn;           // deg/s, for banking
        }

        public BodyPlan Plan;
        public Transform Body, Head;
        public readonly List<Transform> Neck = new List<Transform>(), Tail = new List<Transform>(), Segments = new List<Transform>(),
            Wings = new List<Transform>(), WingTips = new List<Transform>();
        public readonly List<Limb> ForeLegs = new List<Limb>(), HindLegs = new List<Limb>(), Arms = new List<Limb>();
        public SkinnedMeshRenderer Skin;
        public Bounds MeshBounds;

        readonly Dictionary<Transform, Quaternion> bind = new Dictionary<Transform, Quaternion>();
        Vector3 bodyBindPos;
        float phase, amp, time, headDown, headUp, alarm, yawLook, pitchLook;
        float seed;
        void Awake() => seed = Random.value * 10f;

        public float StrideLength
        {
            get
            {
                float leg = HindLegs.Count > 0 && HindLegs[0].Length > 0 ? HindLegs[0].Length : Mathf.Max(0.2f, Plan.HipHeight);
                return Mathf.Max(0.12f, leg * 1.5f);
            }
        }

        public void CaptureBind()
        {
            foreach (var t in GetComponentsInChildren<Transform>()) bind[t] = t.localRotation;
            foreach (var l in ForeLegs) { l.UpperBind = l.Upper.localRotation; if (l.Lower) l.LowerBind = l.Lower.localRotation; }
            foreach (var l in HindLegs) { l.UpperBind = l.Upper.localRotation; if (l.Lower) l.LowerBind = l.Lower.localRotation; }
            foreach (var l in Arms) { l.UpperBind = l.Upper.localRotation; if (l.Lower) l.LowerBind = l.Lower.localRotation; }
            if (Body) bodyBindPos = Body.localPosition;
        }

        Quaternion B(Transform t) => bind.TryGetValue(t, out var q) ? q : t.localRotation;

        public void Animate(float dt, Pose pose)
        {
            if (Plan == null || Body == null) return;
            time += dt;
            float t = time + seed;
            float speed01 = pose.MaxSpeed > 0 ? Mathf.Clamp01(pose.Speed / pose.MaxSpeed) : 0;
            amp = Mathf.MoveTowards(amp, pose.Speed > 0.05f ? Mathf.Lerp(0.55f, 1f, speed01) : 0f, dt * 3f);
            phase += dt * pose.Speed / StrideLength;
            headDown = Mathf.MoveTowards(headDown, pose.HeadDown, dt * 0.8f);
            headUp = Mathf.MoveTowards(headUp, pose.HeadUp, dt * 0.6f);
            alarm = Mathf.MoveTowards(alarm, pose.Alarm, dt * 2f);

            switch (Plan.Kind)
            {
                case BodyKind.Insect: AnimateInsect(t, pose); return;
                case BodyKind.Flyer: AnimateFlyer(t, pose); break;
                case BodyKind.Swimmer: AnimateSwimmer(t, pose); break;
                case BodyKind.Ammonite:
                    Body.localPosition = bodyBindPos + Vector3.up * Mathf.Sin(t * 1.3f) * 0.02f;
                    Body.localRotation = B(Body) * Quaternion.Euler(Mathf.Sin(t * 0.9f) * 6f, 0, 0);
                    return;
                case BodyKind.Myriapod: AnimateMyriapod(t); return;
            }

            if (Plan.Kind != BodyKind.Flyer && Plan.Kind != BodyKind.Swimmer)
            {
                float stepAngle = Plan.Kind == BodyKind.Hominin ? 28f : Plan.Kind == BodyKind.Biped ? 32f : Mathf.Lerp(24f, 16f, Plan.Sprawl);
                foreach (var l in HindLegs) AnimateLeg(l, stepAngle);
                foreach (var l in ForeLegs) AnimateLeg(l, stepAngle);
                // body bob and sprawling side-to-side undulation
                float bob = Mathf.Abs(Mathf.Sin(phase * Mathf.PI * 2f)) * 0.025f * amp * Plan.HipHeight;
                Body.localPosition = bodyBindPos + Vector3.up * (bob + Mathf.Sin(t * 1.6f) * 0.004f);
                float lean = Plan.Kind == BodyKind.Hominin && pose.Behavior == Behavior.Foraging ? 35f : 0f;
                Body.localRotation = B(Body) * Quaternion.Euler(lean, Mathf.Sin(phase * Mathf.PI * 2f) * 7f * Plan.Sprawl * amp, Mathf.Sin(phase * Mathf.PI * 2f) * 2f * amp);
                foreach (var a in Arms)
                {
                    float s = Mathf.Sin((phase + a.Phase) * Mathf.PI * 2f) * 25f * amp;
                    float reach = pose.Behavior == Behavior.Foraging ? -40f : 0f;
                    a.Upper.localRotation = a.UpperBind * Quaternion.Euler(-s + reach, 0, 0);
                    if (a.Lower) a.Lower.localRotation = a.LowerBind * Quaternion.Euler(-10f - Mathf.Max(0, s) * 0.6f, 0, 0);
                }
            }

            // tail: idle sway plus a violent swing when defending
            for (int i = 0; i < Tail.Count; i++)
            {
                float idle = Mathf.Sin(t * 1.4f - i * 0.6f) * (3f + amp * 4f);
                float defend = Mathf.Sin(t * 3.2f - i * 0.35f) * 16f * alarm;
                float pitchT = Plan.Kind == BodyKind.Swimmer && Plan.Flukes ? Mathf.Sin(t * 3f - i * 0.8f) * 10f : 0f;
                float yawT = Plan.Kind == BodyKind.Swimmer && !Plan.Flukes ? Mathf.Sin(t * 3f - i * 0.8f) * 12f : idle + defend;
                Tail[i].localRotation = B(Tail[i]) * Quaternion.Euler(pitchT, yawT, 0);
            }

            // neck & head: graze (down), browse (up), look at target
            if (Neck.Count > 0 || Head)
            {
                float targetYaw = 0, targetPitch = 0;
                if (pose.LookAt.HasValue && Head)
                {
                    var local = Body.InverseTransformPoint(pose.LookAt.Value);
                    targetYaw = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -70, 70);
                    targetPitch = Mathf.Clamp(-Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg * 0.5f, -25, 25);
                }
                yawLook = Mathf.LerpAngle(yawLook, targetYaw, dt * 2.5f);
                pitchLook = Mathf.Lerp(pitchLook, targetPitch, dt * 2.5f);
                int n = Mathf.Max(1, Neck.Count);
                float down = headDown * (Plan.NeckPitch + 35f);
                float up = -headUp * 28f;
                float sway = Mathf.Sin(t * 0.7f) * 2f;
                foreach (var nb in Neck)
                    nb.localRotation = B(nb) * Quaternion.Euler((down + up + pitchLook) / n, (yawLook + sway) / n, 0);
                if (Head) Head.localRotation = B(Head) * Quaternion.Euler(headDown * 20f + Mathf.Sin(t * 2.1f) * 1.5f, Neck.Count == 0 ? yawLook : 0, 0);
            }
        }

        void AnimateLeg(Limb l, float stepAngle)
        {
            float cyc = (phase + l.Phase) * Mathf.PI * 2f;
            float swing = Mathf.Sin(cyc) * stepAngle * amp;
            float lift = Mathf.Max(0, Mathf.Cos(cyc)) * stepAngle * 1.3f * amp;
            l.Upper.localRotation = l.UpperBind * Quaternion.Euler(-swing, 0, 0);
            if (l.Lower) l.Lower.localRotation = l.LowerBind * Quaternion.Euler(l.Fore ? -lift * 0.8f : lift, 0, 0);
        }

        void AnimateInsect(float t, Pose pose)
        {
            // griffinflies beat fore and hind wings out of phase
            for (int i = 0; i < Wings.Count; i++)
            {
                int side = (i % 2 == 0) ? -1 : 1;
                float ph = (i < 2) ? 0 : Mathf.PI * 0.6f;
                float flap = Mathf.Sin(t * 26f + ph) * 38f;
                Wings[i].localRotation = B(Wings[i]) * Quaternion.Euler(0, 0, side * flap);
            }
            for (int i = 0; i < Tail.Count; i++)
                Tail[i].localRotation = B(Tail[i]) * Quaternion.Euler(Mathf.Sin(t * 2f - i) * 2f, Mathf.Sin(t * 1.3f - i * 0.5f) * 2f, 0);
            Body.localRotation = B(Body) * Quaternion.Euler(0, 0, -pose.Turn * 0.25f);
        }

        void AnimateFlyer(float t, Pose pose)
        {
            bool gliding = Mathf.Sin(t * 0.35f) > 0.2f;
            float flap = gliding ? Mathf.Sin(t * 2f) * 4f : Mathf.Sin(t * 5.5f) * 32f;
            for (int i = 0; i < Wings.Count; i++)
            {
                int side = i == 0 ? -1 : 1;
                Wings[i].localRotation = B(Wings[i]) * Quaternion.Euler(0, 0, side * -flap);
            }
            for (int i = 0; i < WingTips.Count; i++)
            {
                int side = i == 0 ? -1 : 1;
                WingTips[i].localRotation = B(WingTips[i]) * Quaternion.Euler(0, 0, side * -flap * 0.5f);
            }
            Body.localRotation = B(Body) * Quaternion.Euler(0, 0, -pose.Turn * 0.4f);
        }

        void AnimateSwimmer(float t, Pose pose)
        {
            for (int i = 0; i < Wings.Count; i++)
                Wings[i].localRotation = B(Wings[i]) * Quaternion.Euler(Mathf.Sin(t * 1.5f + i) * 12f, 0, 0);
            float wave = Plan.Flukes ? 0 : Mathf.Sin(t * 3f + 1f) * 4f;
            Body.localRotation = B(Body) * Quaternion.Euler(Plan.Flukes ? Mathf.Sin(t * 3f + 1f) * 3f : 0, wave, -pose.Turn * 0.2f);
        }

        void AnimateMyriapod(float t)
        {
            for (int i = 0; i < Segments.Count; i++)
                Segments[i].localRotation = B(Segments[i]) * Quaternion.Euler(0, Mathf.Sin(phase * Mathf.PI * 2f - i * 0.45f) * 5f * (0.3f + amp), 0);
            foreach (var l in HindLegs)
            {
                float cyc = (phase * 1.6f + l.Phase) * Mathf.PI * 2f;
                l.Upper.localRotation = l.UpperBind * Quaternion.Euler(Mathf.Max(0, Mathf.Cos(cyc)) * -12f * amp, Mathf.Sin(cyc) * 28f * amp * l.Side, 0);
            }
            if (Head) Head.localRotation = B(Head) * Quaternion.Euler(Mathf.Sin(t * 1.1f) * 3f, Mathf.Sin(t * 0.7f) * 6f, 0);
        }
    }
}
