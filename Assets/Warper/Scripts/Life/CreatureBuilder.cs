using System.Collections.Generic;
using UnityEngine;
using Warper.Rendering;

namespace Warper.Life
{
    /// <summary>
    /// Builds a creature from a BodyPlan: a bone hierarchy plus one skinned mesh in which every part is
    /// rigidly bound to its bone (one draw call per animal, animated procedurally by CreatureRig).
    /// </summary>
    public static class CreatureBuilder
    {
        class Ctx
        {
            public BodyPlan P;
            public Transform Root;
            public MeshKit Kit = new MeshKit();
            public List<Transform> Bones = new List<Transform>();
            public CreatureRig Rig;
            public System.Random Rnd;
            public Color Tint = Color.white;

            public Transform Bone(string name, Transform parent, Vector3 worldPos, Quaternion worldRot)
            {
                var t = new GameObject(name).transform;
                t.SetParent(parent, false);
                t.position = worldPos;
                t.rotation = worldRot;
                Bones.Add(t);
                return t;
            }

            public void Part(Transform bone)
            {
                Kit.M = Root.worldToLocalMatrix * bone.localToWorldMatrix;
                Kit.CurrentBone = Bones.IndexOf(bone);
            }
        }

        public static CreatureRig Build(BodyPlan p, Material mat, string name, int seed = 0, bool shadows = true)
        {
            var root = new GameObject(name).transform;
            var ctx = new Ctx { P = p, Root = root, Rnd = new System.Random(seed) };
            float v = 0.9f + 0.2f * (float)ctx.Rnd.NextDouble();
            ctx.Tint = new Color(v, v * (0.97f + 0.06f * (float)ctx.Rnd.NextDouble()), v);
            ctx.Rig = root.gameObject.AddComponent<CreatureRig>();
            ctx.Rig.Plan = p;
            ctx.Kit.Paint = (wp, c) => Paint(p, wp, c, ctx.Tint);

            switch (p.Kind)
            {
                case BodyKind.Quadruped: BuildQuadruped(ctx); break;
                case BodyKind.Biped: BuildBiped(ctx); break;
                case BodyKind.Hominin: BuildHominin(ctx); break;
                case BodyKind.Insect: BuildInsect(ctx); break;
                case BodyKind.Myriapod: BuildMyriapod(ctx); break;
                case BodyKind.Flyer: BuildFlyer(ctx); break;
                case BodyKind.Swimmer: BuildSwimmer(ctx); break;
                case BodyKind.Ammonite: BuildAmmonite(ctx); break;
            }

            Finish(ctx, mat, shadows);
            return ctx.Rig;
        }

        // ------------------------------------------------------------------ colouring

        static Color Paint(BodyPlan p, Vector3 wp, Color c, Color tint)
        {
            // parts coloured with the base colour get belly shading + pattern; other colours pass through
            if (!Approximately(c, p.Base)) return c * tint;
            float mid = p.Kind == BodyKind.Hominin ? 0 : Mathf.Max(p.HipHeight, 0.01f);
            float belly = p.Kind == BodyKind.Hominin || p.Kind == BodyKind.Insect ? 0f :
                Mathf.SmoothStep(0, 1, Mathf.Clamp01((mid - wp.y) / Mathf.Max(0.05f, p.BodyHeight * 0.45f) + 0.2f));
            var col = Color.Lerp(p.Base, p.Belly, belly);
            float f = 5f / Mathf.Max(0.1f, p.PatternScale);
            switch (p.Pattern)
            {
                case Pattern.Stripes:
                    if (Mathf.Sin(wp.z * f * 3f + Mathf.Sin(wp.y * 4f)) > 0.35f && belly < 0.5f) col = Color.Lerp(col, p.Accent, 0.75f);
                    break;
                case Pattern.Spots:
                    if (Hash(Mathf.Floor(wp.x * f * 2), Mathf.Floor(wp.y * f * 2), Mathf.Floor(wp.z * f * 2)) > 0.72f && belly < 0.6f) col = Color.Lerp(col, p.Accent, 0.8f);
                    break;
                case Pattern.Bands:
                    if (Mathf.Sin(wp.z * f * 4f) > 0.55f) col = Color.Lerp(col, p.Accent, 0.7f);
                    break;
            }
            col.a = 1;
            return col * tint;
        }

        static bool Approximately(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.001f;
        static float Hash(float x, float y, float z) => Mathf.Abs(Mathf.Sin(x * 127.1f + y * 311.7f + z * 74.7f) * 43758.5453f) % 1f;

        // ------------------------------------------------------------------ shared parts

        static Transform BuildNeckAndHead(Ctx c, Transform body, Vector3 startWorld, Vector3 dirWorld, float headPitch)
        {
            var p = c.P;
            Transform parent = body;
            Vector3 pos = startWorld;
            int n = Mathf.Max(1, p.NeckSegments);
            float seg = p.NeckLength / n;
            dirWorld.Normalize();
            for (int i = 0; i < n; i++)
            {
                var b = c.Bone("Neck" + i, parent, pos, Quaternion.LookRotation(dirWorld, Vector3.up));
                c.Rig.Neck.Add(b);
                c.Part(b);
                float r0 = Mathf.Lerp(p.NeckRadius * 1.25f, p.NeckRadius * 0.75f, i / (float)n);
                float r1 = Mathf.Lerp(p.NeckRadius * 1.25f, p.NeckRadius * 0.75f, (i + 1) / (float)n);
                c.Kit.Tube(new[] { Vector3.zero, new Vector3(0, 0, seg) }, new[] { r0, r1 }, p.Base, p.Base, 8, false);
                c.Kit.Ellipsoid(Vector3.zero, Vector3.one * r0, p.Base, 8, 5);
                parent = b;
                pos += dirWorld * seg;
            }
            var headDir = Quaternion.AngleAxis(headPitch, Vector3.Cross(Vector3.up, dirWorld).sqrMagnitude > 0.001f ? Vector3.Cross(Vector3.up, dirWorld).normalized : Vector3.right) * new Vector3(dirWorld.x, 0, dirWorld.z).normalized;
            if (float.IsNaN(headDir.x) || headDir.sqrMagnitude < 0.01f) headDir = Vector3.forward;
            var head = c.Bone("Head", parent, pos, Quaternion.LookRotation(headDir, Vector3.up));
            c.Rig.Head = head;
            BuildHead(c, head);
            return head;
        }

        static void BuildHead(Ctx c, Transform head)
        {
            var p = c.P;
            c.Part(head);
            float L = p.HeadLength, H = p.HeadHeight, W = p.HeadWidth;
            c.Kit.Ellipsoid(new Vector3(0, 0, L * 0.25f), new Vector3(W * 0.5f, H * 0.5f, L * 0.32f), p.Base, 10, 7);
            c.Kit.Ellipsoid(new Vector3(0, -H * 0.1f, L * 0.62f), new Vector3(W * 0.5f * p.Snout, H * 0.38f, L * 0.38f), p.Base, 10, 6);
            // eyes
            var eye = new Color(0.05f, 0.04f, 0.03f);
            float er = Mathf.Max(0.008f, H * 0.12f);
            c.Kit.Ellipsoid(new Vector3(W * 0.42f, H * 0.18f, L * 0.36f), Vector3.one * er, eye, 6, 4);
            c.Kit.Ellipsoid(new Vector3(-W * 0.42f, H * 0.18f, L * 0.36f), Vector3.one * er, eye, 6, 4);
            if (p.Ossicones)
            {
                c.Kit.Cylinder(new Vector3(W * 0.2f, H * 0.4f, L * 0.15f), new Vector3(W * 0.25f, H * 1.2f, L * 0.1f), W * 0.08f, W * 0.07f, p.Accent, 5);
                c.Kit.Cylinder(new Vector3(-W * 0.2f, H * 0.4f, L * 0.15f), new Vector3(-W * 0.25f, H * 1.2f, L * 0.1f), W * 0.08f, W * 0.07f, p.Accent, 5);
            }
            if (p.Crest)
            {
                c.Kit.DoubleQuad(new Vector3(0, H * 0.4f, L * 0.05f), new Vector3(0, H * 0.4f, L * 0.7f), new Vector3(0, H * 1.1f, L * 0.2f), new Vector3(0, H * 1.0f, -L * 0.3f), p.Accent, p.Accent);
            }
            if (p.Trunk)
            {
                var pts = new List<Vector3>(); var rr = new List<float>();
                for (int i = 0; i <= 6; i++)
                {
                    float t = i / 6f;
                    pts.Add(new Vector3(0, -H * 0.1f - t * L * 1.3f, L * 0.95f + Mathf.Sin(t * 1.4f) * L * 0.25f));
                    rr.Add(Mathf.Lerp(W * 0.22f, W * 0.1f, t));
                }
                c.Kit.Tube(pts, rr, p.Base, p.Base, 7, true, Vector3.forward);
            }
            if (p.TusksDown)
            {
                var ivory = new Color(0.9f, 0.86f, 0.75f);
                c.Kit.Cone(new Vector3(W * 0.2f, -H * 0.45f, L * 0.7f), new Vector3(W * 0.22f, -H * 1.9f, L * 0.45f), W * 0.08f, ivory, ivory, 6);
                c.Kit.Cone(new Vector3(-W * 0.2f, -H * 0.45f, L * 0.7f), new Vector3(-W * 0.22f, -H * 1.9f, L * 0.45f), W * 0.08f, ivory, ivory, 6);
            }
        }

        static void BuildTail(Ctx c, Transform body, Vector3 startWorld, Vector3 dirWorld, bool spikes, bool plates)
        {
            var p = c.P;
            if (p.TailLength <= 0.01f) return;
            int n = Mathf.Max(1, p.TailSegments);
            float seg = p.TailLength / n;
            Transform parent = body;
            Vector3 pos = startWorld;
            dirWorld.Normalize();
            for (int i = 0; i < n; i++)
            {
                var b = c.Bone("Tail" + i, parent, pos, Quaternion.LookRotation(dirWorld, Vector3.up));
                c.Rig.Tail.Add(b);
                c.Part(b);
                float r0 = p.TailRadius * Mathf.Lerp(1f, 0.12f, i / (float)n);
                float r1 = p.TailRadius * Mathf.Lerp(1f, 0.12f, (i + 1) / (float)n);
                c.Kit.Tube(new[] { Vector3.zero, new Vector3(0, 0, seg * 1.05f) }, new[] { r0, r1 }, p.Base, p.Base, 7, i == n - 1);
                if (plates && i < n - 1)
                {
                    float h = r0 * 2.2f;
                    Plate(c, new Vector3(0, r0 * 0.8f, seg * 0.5f), h, seg * 0.8f, (i % 2 == 0) ? 0.06f : -0.06f);
                }
                if (spikes && i == n - 1)
                {
                    var bone = new Color(0.85f, 0.8f, 0.7f);
                    for (int s = 0; s < 4; s++)
                    {
                        float side = s % 2 == 0 ? 1 : -1; float z = s < 2 ? seg * 0.2f : seg * 0.7f;
                        c.Kit.Cone(new Vector3(side * r0 * 0.6f, r0 * 0.5f, z), new Vector3(side * r0 * 5.5f, r0 * 3.2f, z - seg * 0.5f), r0 * 0.45f, bone, bone, 6);
                    }
                }
                parent = b;
                pos += dirWorld * seg;
            }
        }

        static void Plate(Ctx c, Vector3 basePos, float height, float length, float lean)
        {
            var col = c.P.Accent;
            var a = basePos + new Vector3(0, 0, -length * 0.5f);
            var b = basePos + new Vector3(0, 0, length * 0.5f);
            var top = basePos + new Vector3(lean, height, 0);
            var n = Vector3.right;
            int i0 = c.Kit.Add(a, n, col); int i1 = c.Kit.Add(b, n, col); int i2 = c.Kit.Add(top, n, col * 1.2f);
            c.Kit.Tri(i0, i2, i1);
            int j0 = c.Kit.Add(a, -n, col); int j1 = c.Kit.Add(b, -n, col); int j2 = c.Kit.Add(top, -n, col * 1.2f);
            c.Kit.Tri(j0, j1, j2);
        }

        static CreatureRig.Limb Leg(Ctx c, Transform parent, Vector3 attachWorld, float sideSign, float sprawlDeg, float kneeDeg, float radius, float phase, bool fore, bool digitigrade)
        {
            float h = Mathf.Max(0.02f, attachWorld.y);
            float a = sprawlDeg * Mathf.Deg2Rad;
            float k = kneeDeg * Mathf.Deg2Rad;
            float upper, lower;
            Quaternion hipRot, kneeRot;
            if (digitigrade)
            {
                upper = lower = h / (2f * Mathf.Cos(k));
                hipRot = Quaternion.Euler(-kneeDeg, 0, sideSign * sprawlDeg * 0.3f);
                kneeRot = Quaternion.Euler(kneeDeg, 0, 0);
            }
            else
            {
                upper = lower = h / (Mathf.Cos(a) + 1f);
                hipRot = Quaternion.Euler(0, 0, sideSign * sprawlDeg);
                kneeRot = Quaternion.identity;
            }
            var hip = c.Bone(fore ? "ForeLeg" : "HindLeg", parent, attachWorld, hipRot);
            c.Part(hip);
            c.Kit.Tube(new[] { Vector3.zero, new Vector3(0, -upper, 0) }, new[] { radius * 1.35f, radius }, c.P.Base, c.P.Base, 7, false);
            c.Kit.Ellipsoid(Vector3.zero, Vector3.one * radius * 1.35f, c.P.Base, 7, 5);
            var knee = c.Bone("Knee", hip, hip.TransformPoint(new Vector3(0, -upper, 0)), kneeRot);
            c.Part(knee);
            c.Kit.Tube(new[] { Vector3.zero, new Vector3(0, -lower, 0) }, new[] { radius, radius * 0.75f }, c.P.Base, c.P.Accent * 0.9f + c.P.Base * 0.1f, 7, false);
            c.Kit.Ellipsoid(Vector3.zero, Vector3.one * radius, c.P.Base, 6, 4);
            // foot sits flat on the ground whatever the knee angle
            var footLocal = new Vector3(0, -lower, 0);
            var footRot = Quaternion.Inverse(kneeRot);
            c.Kit.Ellipsoid(footLocal + footRot * new Vector3(0, radius * 0.2f, radius * 0.8f), new Vector3(radius * 1.2f, radius * 0.45f, radius * 1.9f), c.P.Accent, 7, 4, footRot);
            var limb = new CreatureRig.Limb { Upper = hip, Lower = knee, Phase = phase, Side = (int)sideSign, Fore = fore, Length = upper + lower };
            (fore ? c.Rig.ForeLegs : c.Rig.HindLegs).Add(limb);
            return limb;
        }

        // ------------------------------------------------------------------ body kinds

        static void BuildQuadruped(Ctx c)
        {
            var p = c.P;
            float L = p.BodyLength, H = p.BodyHeight, W = p.BodyWidth;
            float hip = p.HipHeight, sh = p.Shoulder;
            float pitch = Mathf.Atan2(sh - hip, L * 0.64f) * Mathf.Rad2Deg;
            var body = c.Bone("Body", c.Root, new Vector3(0, (hip + sh) * 0.5f + H * 0.18f, 0), Quaternion.Euler(-pitch, 0, 0));
            c.Rig.Body = body;
            c.Part(body);
            c.Kit.Ellipsoid(Vector3.zero, new Vector3(W * 0.5f, H * 0.5f, L * 0.5f), p.Base, 14, 9);
            // shoulder and hip masses soften the silhouette
            c.Kit.Ellipsoid(new Vector3(0, 0, L * 0.3f), new Vector3(W * 0.48f, H * 0.52f, L * 0.22f), p.Base, 10, 7);
            c.Kit.Ellipsoid(new Vector3(0, 0, -L * 0.3f), new Vector3(W * 0.47f, H * 0.5f, L * 0.22f), p.Base, 10, 7);

            if (p.Sail) Sail(c, L, H);
            if (p.Plates)
                for (int i = 0; i < 7; i++)
                {
                    float z = Mathf.Lerp(-L * 0.4f, L * 0.35f, i / 6f);
                    float hh = H * Mathf.Lerp(0.55f, 0.95f, Mathf.Sin(i / 6f * Mathf.PI));
                    Plate(c, new Vector3(0, H * 0.42f, z), hh, L * 0.13f, (i % 2 == 0) ? 0.05f : -0.05f);
                }

            var front = body.TransformPoint(new Vector3(0, H * 0.12f, L * 0.47f));
            var neckDir = Quaternion.AngleAxis(-p.NeckPitch, Vector3.right) * Vector3.forward;
            BuildNeckAndHead(c, body, front, neckDir, 15f);
            var back = body.TransformPoint(new Vector3(0, H * 0.05f, -L * 0.47f));
            var tailDir = Quaternion.AngleAxis(-p.TailPitch, Vector3.right) * Vector3.back;
            BuildTail(c, body, back, tailDir, p.TailSpikes, p.Plates);

            float sprawl = p.Sprawl * 55f;
            float r = p.LegRadius;
            Leg(c, body, body.TransformPoint(new Vector3(-W * 0.36f, -H * 0.18f, -L * 0.3f)), -1, sprawl, 0, r, 0f, false, false);
            Leg(c, body, body.TransformPoint(new Vector3(W * 0.36f, -H * 0.18f, -L * 0.3f)), 1, sprawl, 0, r, 0.5f, false, false);
            Leg(c, body, body.TransformPoint(new Vector3(-W * 0.36f, -H * 0.18f, L * 0.3f)), -1, sprawl, 0, r * p.ForeLegScale, 0.25f, true, false);
            Leg(c, body, body.TransformPoint(new Vector3(W * 0.36f, -H * 0.18f, L * 0.3f)), 1, sprawl, 0, r * p.ForeLegScale, 0.75f, true, false);
        }

        static void Sail(Ctx c, float L, float H)
        {
            var p = c.P;
            int n = 11;
            var spine = new Color(0.8f, 0.72f, 0.6f);
            Vector3 prevBase = Vector3.zero, prevTop = Vector3.zero;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)(n - 1);
                float z = Mathf.Lerp(-L * 0.38f, L * 0.4f, t);
                float h = p.SailHeight * Mathf.Sin(Mathf.Lerp(0.15f, 0.95f, t) * Mathf.PI);
                var b = new Vector3(0, H * 0.4f, z);
                var top = b + new Vector3(0, h, -h * 0.12f);
                c.Kit.Cylinder(b, top, 0.012f + h * 0.012f, 0.006f, spine, 4, false);
                if (i > 0) c.Kit.DoubleQuad(prevBase, b, top, prevTop, p.Accent, Color.Lerp(p.Accent, p.Belly, 0.4f));
                prevBase = b; prevTop = top;
            }
        }

        static void BuildBiped(Ctx c)
        {
            var p = c.P;
            float L = p.BodyLength, H = p.BodyHeight, W = p.BodyWidth, hip = p.HipHeight;
            var body = c.Bone("Body", c.Root, new Vector3(0, hip + H * 0.12f, L * 0.12f), Quaternion.Euler(-6, 0, 0));
            c.Rig.Body = body;
            c.Part(body);
            c.Kit.Ellipsoid(Vector3.zero, new Vector3(W * 0.5f, H * 0.5f, L * 0.5f), p.Base, 14, 9);
            c.Kit.Ellipsoid(new Vector3(0, -H * 0.05f, -L * 0.3f), new Vector3(W * 0.52f, H * 0.52f, L * 0.25f), p.Base, 10, 7);

            var front = body.TransformPoint(new Vector3(0, H * 0.15f, L * 0.46f));
            var neckDir = Quaternion.AngleAxis(-p.NeckPitch, Vector3.right) * Vector3.forward;
            BuildNeckAndHead(c, body, front, neckDir, 10f);
            var back = body.TransformPoint(new Vector3(0, H * 0.05f, -L * 0.46f));
            BuildTail(c, body, back, Quaternion.AngleAxis(-p.TailPitch, Vector3.right) * Vector3.back, false, false);

            Leg(c, body, body.TransformPoint(new Vector3(-W * 0.34f, -H * 0.2f, -L * 0.22f)), -1, 8, 28, p.LegRadius, 0f, false, true);
            Leg(c, body, body.TransformPoint(new Vector3(W * 0.34f, -H * 0.2f, -L * 0.22f)), 1, 8, 28, p.LegRadius, 0.5f, false, true);

            // small forelimbs
            for (int s = -1; s <= 1; s += 2)
            {
                var sh = c.Bone("Arm", body, body.TransformPoint(new Vector3(s * W * 0.42f, -H * 0.12f, L * 0.36f)), Quaternion.Euler(35, 0, 0));
                c.Part(sh);
                float a = p.ArmLength * 0.5f, ar = p.LegRadius * 0.55f;
                c.Kit.Tube(new[] { Vector3.zero, new Vector3(0, -a, 0) }, new[] { ar, ar * 0.8f }, p.Base, p.Base, 6, false);
                var el = c.Bone("Forearm", sh, sh.TransformPoint(new Vector3(0, -a, 0)), Quaternion.Euler(-30, 0, 0));
                c.Part(el);
                c.Kit.Tube(new[] { Vector3.zero, new Vector3(0, -a, 0) }, new[] { ar * 0.8f, ar * 0.5f }, p.Base, p.Accent, 6, true);
                c.Rig.Arms.Add(new CreatureRig.Limb { Upper = sh, Lower = el, Phase = s < 0 ? 0.5f : 0f, Side = s, Length = a * 2 });
            }
        }

        static void BuildHominin(Ctx c)
        {
            var p = c.P;
            float torso = p.BodyLength, depth = p.BodyHeight, W = p.BodyWidth, hip = p.HipHeight;
            var body = c.Bone("Body", c.Root, new Vector3(0, hip, 0), Quaternion.Euler(p.TorsoPitch, 0, 0));
            c.Rig.Body = body;
            c.Part(body);
            c.Kit.Ellipsoid(new Vector3(0, torso * 0.12f, 0), new Vector3(W * 0.42f, torso * 0.2f, depth * 0.45f), p.Base, 10, 7);   // pelvis / belly
            c.Kit.Ellipsoid(new Vector3(0, torso * 0.58f, 0), new Vector3(W * 0.5f, torso * 0.36f, depth * 0.5f), p.Base, 12, 8);   // chest (funnel-shaped in australopiths)

            var neckBase = body.TransformPoint(new Vector3(0, torso * 0.92f, 0));
            var up = body.rotation * Vector3.up;
            var neckDir = Vector3.Slerp(up, Vector3.forward, p.TorsoPitch > 30 ? 0.6f : 0.08f);
            BuildNeckAndHead(c, body, neckBase, neckDir, 5);

            float legLen = hip;
            for (int s = -1; s <= 1; s += 2)
            {
                var attach = body.TransformPoint(new Vector3(s * W * 0.22f, 0, 0));
                Leg(c, body, new Vector3(attach.x, hip, attach.z), s, 3, p.TorsoPitch > 30 ? 12 : 4, p.LegRadius, s < 0 ? 0f : 0.5f, false, true);
            }

            bool knuckle = p.TorsoPitch > 30;
            for (int s = -1; s <= 1; s += 2)
            {
                var shoulder = body.TransformPoint(new Vector3(s * W * 0.55f, torso * 0.8f, 0));
                float arm = knuckle ? shoulder.y * 0.98f : p.ArmLength;
                var sh = c.Bone("Arm", body, shoulder, Quaternion.Euler(0, 0, s * 6));
                c.Part(sh);
                float a = arm * 0.5f, ar = p.LegRadius * 0.7f;
                c.Kit.Ellipsoid(Vector3.zero, Vector3.one * ar * 1.3f, p.Base, 6, 4);
                c.Kit.Tube(new[] { Vector3.zero, new Vector3(0, -a, 0) }, new[] { ar, ar * 0.8f }, p.Base, p.Base, 6, false);
                var el = c.Bone("Forearm", sh, sh.TransformPoint(new Vector3(0, -a, 0)), Quaternion.Euler(0, 0, s * 6));
                c.Part(el);
                c.Kit.Tube(new[] { Vector3.zero, new Vector3(0, -a, 0) }, new[] { ar * 0.8f, ar * 0.6f }, p.Base, p.Base, 6, false);
                c.Kit.Ellipsoid(new Vector3(0, -a - ar * 0.6f, 0), new Vector3(ar * 0.9f, ar * 1.3f, ar * 0.6f), p.Belly, 6, 4);
                var limb = new CreatureRig.Limb { Upper = sh, Lower = el, Phase = s < 0 ? 0.5f : 0f, Side = s, Length = arm, Fore = knuckle };
                if (knuckle) { limb.Phase = s < 0 ? 0.25f : 0.75f; c.Rig.ForeLegs.Add(limb); }
                else c.Rig.Arms.Add(limb);
            }
        }

        static void BuildInsect(Ctx c)
        {
            var p = c.P;
            float L = p.BodyLength;
            var body = c.Bone("Thorax", c.Root, Vector3.zero, Quaternion.identity);
            c.Rig.Body = body;
            c.Part(body);
            c.Kit.Ellipsoid(Vector3.zero, new Vector3(L * 0.07f, L * 0.08f, L * 0.11f), p.Base, 8, 6);
            // legs folded under the thorax
            var legCol = p.Accent;
            for (int i = 0; i < 3; i++)
                for (int s = -1; s <= 1; s += 2)
                {
                    float z = (i - 1) * L * 0.05f;
                    c.Kit.Tube(new[] { new Vector3(s * L * 0.04f, -L * 0.05f, z), new Vector3(s * L * 0.1f, -L * 0.1f, z + L * 0.03f), new Vector3(s * L * 0.08f, -L * 0.16f, z + L * 0.06f) },
                        new[] { L * 0.01f, L * 0.008f, L * 0.005f }, legCol, legCol, 4, false);
                }
            // head with huge compound eyes
            var head = c.Bone("Head", body, body.TransformPoint(new Vector3(0, L * 0.01f, L * 0.13f)), Quaternion.identity);
            c.Rig.Head = head;
            c.Part(head);
            c.Kit.Ellipsoid(Vector3.zero, new Vector3(L * 0.06f, L * 0.05f, L * 0.045f), p.Base, 8, 6);
            var eye = new Color(0.2f, 0.45f, 0.35f);
            c.Kit.Ellipsoid(new Vector3(L * 0.045f, L * 0.02f, L * 0.01f), new Vector3(L * 0.035f, L * 0.04f, L * 0.035f), eye, 8, 6);
            c.Kit.Ellipsoid(new Vector3(-L * 0.045f, L * 0.02f, L * 0.01f), new Vector3(L * 0.035f, L * 0.04f, L * 0.035f), eye, 8, 6);
            // long segmented abdomen = tail chain
            p.TailRadius = L * 0.035f;
            p.TailLength = L * 0.7f;
            BuildTail(c, body, body.TransformPoint(new Vector3(0, 0, -L * 0.1f)), Vector3.back, false, false);
            // four wings
            for (int pair = 0; pair < 2; pair++)
                for (int s = -1; s <= 1; s += 2)
                {
                    var w = c.Bone("Wing", body, body.TransformPoint(new Vector3(s * L * 0.05f, L * 0.06f, pair == 0 ? L * 0.04f : -L * 0.04f)), Quaternion.identity);
                    c.Part(w);
                    Wing(c, s, p.WingSpan * 0.5f, p.WingChord * (pair == 0 ? 1f : 1.15f), new Color(0.75f, 0.68f, 0.5f), p.Accent, true);
                    c.Rig.Wings.Add(w);
                }
        }

        static void Wing(Ctx c, int side, float span, float chord, Color membrane, Color veins, bool insect)
        {
            int n = 8;
            var lead = new List<Vector3>(); var trail = new List<Vector3>();
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n;
                float x = side * span * t;
                float ch = insect ? chord * Mathf.Sqrt(Mathf.Max(0.02f, Mathf.Sin(Mathf.Lerp(0.1f, 1f, t) * Mathf.PI * 0.95f))) : chord * (1 - t * 0.85f);
                lead.Add(new Vector3(x, 0, ch * 0.2f));
                trail.Add(new Vector3(x, 0, -ch * 0.8f));
            }
            for (int i = 0; i < n; i++)
            {
                var col = (i % 2 == 0) ? membrane : Color.Lerp(membrane, veins, 0.35f);
                if (side > 0) c.Kit.DoubleQuad(lead[i], lead[i + 1], trail[i + 1], trail[i], col, col);
                else c.Kit.DoubleQuad(lead[i + 1], lead[i], trail[i], trail[i + 1], col, col);
            }
        }

        static void BuildMyriapod(Ctx c)
        {
            var p = c.P;
            int n = Mathf.Max(4, p.Segments);
            float segLen = p.BodyLength / n, W = p.BodyWidth, H = p.BodyHeight;
            float y = p.HipHeight;
            Transform parent = c.Root;
            // head
            var head = c.Bone("Head", c.Root, new Vector3(0, y, p.BodyLength * 0.5f), Quaternion.identity);
            c.Rig.Head = head;
            c.Part(head);
            c.Kit.Ellipsoid(Vector3.zero, new Vector3(W * 0.35f, H * 0.4f, segLen * 0.5f), p.Accent, 8, 6);
            c.Kit.Tube(new[] { new Vector3(W * 0.1f, 0, segLen * 0.3f), new Vector3(W * 0.35f, H * 0.3f, segLen * 1.5f) }, new[] { W * 0.02f, W * 0.01f }, p.Accent, p.Accent, 4, false);
            c.Kit.Tube(new[] { new Vector3(-W * 0.1f, 0, segLen * 0.3f), new Vector3(-W * 0.35f, H * 0.3f, segLen * 1.5f) }, new[] { W * 0.02f, W * 0.01f }, p.Accent, p.Accent, 4, false);
            parent = head;
            for (int i = 0; i < n; i++)
            {
                var seg = c.Bone("Segment" + i, parent, new Vector3(0, y, p.BodyLength * 0.5f - segLen * (i + 0.8f)), Quaternion.identity);
                c.Rig.Segments.Add(seg);
                c.Part(seg);
                float taper = i > n - 3 ? Mathf.Lerp(1f, 0.6f, (i - (n - 3)) / 2f) : 1f;
                c.Kit.Ellipsoid(Vector3.zero, new Vector3(W * 0.5f * taper, H * 0.5f, segLen * 0.62f), p.Base, 10, 6);
                // paranota (side flanges) and tergite ridge
                c.Kit.Ellipsoid(new Vector3(0, H * 0.25f, 0), new Vector3(W * 0.56f * taper, H * 0.18f, segLen * 0.5f), p.Accent, 8, 4);
                c.Kit.Ellipsoid(new Vector3(W * 0.2f, H * 0.38f, 0), new Vector3(W * 0.06f, H * 0.12f, segLen * 0.3f), p.Belly, 5, 3);
                c.Kit.Ellipsoid(new Vector3(-W * 0.2f, H * 0.38f, 0), new Vector3(W * 0.06f, H * 0.12f, segLen * 0.3f), p.Belly, 5, 3);
                for (int s = -1; s <= 1; s += 2)
                {
                    var lg = c.Bone("Leg", seg, seg.TransformPoint(new Vector3(s * W * 0.3f, -H * 0.2f, 0)), Quaternion.identity);
                    c.Part(lg);
                    c.Kit.Tube(new[] { Vector3.zero, new Vector3(s * W * 0.25f, -y * 0.3f, 0), new Vector3(s * W * 0.35f, -(y - H * 0.2f) + 0.01f, segLen * 0.1f) },
                        new[] { W * 0.035f, W * 0.03f, W * 0.018f }, p.Accent, p.Accent * 0.8f, 4, false);
                    c.Rig.HindLegs.Add(new CreatureRig.Limb { Upper = lg, Phase = (i * 0.13f + (s > 0 ? 0.5f : 0f)) % 1f, Side = s });
                }
                parent = seg;
            }
            c.Rig.Body = head;
        }

        static void BuildFlyer(Ctx c)
        {
            var p = c.P;
            float L = p.BodyLength, H = p.BodyHeight, W = p.BodyWidth;
            var body = c.Bone("Body", c.Root, Vector3.zero, Quaternion.identity);
            c.Rig.Body = body;
            c.Part(body);
            c.Kit.Ellipsoid(Vector3.zero, new Vector3(W * 0.5f, H * 0.5f, L * 0.5f), p.Base, 10, 7);
            BuildNeckAndHead(c, body, body.TransformPoint(new Vector3(0, H * 0.2f, L * 0.45f)), Quaternion.AngleAxis(-p.NeckPitch, Vector3.right) * Vector3.forward, 5f);
            BuildTail(c, body, body.TransformPoint(new Vector3(0, 0, -L * 0.45f)), Vector3.back, false, false);
            for (int s = -1; s <= 1; s += 2)
            {
                var inner = c.Bone("Wing", body, body.TransformPoint(new Vector3(s * W * 0.45f, H * 0.2f, L * 0.2f)), Quaternion.identity);
                c.Part(inner);
                Wing(c, s, p.WingSpan * 0.22f, p.WingChord, p.Accent, p.Base, false);
                c.Rig.Wings.Add(inner);
                var outer = c.Bone("WingTip", inner, inner.TransformPoint(new Vector3(s * p.WingSpan * 0.22f, 0, 0)), Quaternion.identity);
                c.Part(outer);
                Wing(c, s, p.WingSpan * 0.28f, p.WingChord * 0.8f, p.Accent, p.Base, false);
                c.Rig.WingTips.Add(outer);
            }
        }

        static void BuildSwimmer(Ctx c)
        {
            var p = c.P;
            float L = p.BodyLength, H = p.BodyHeight, W = p.BodyWidth;
            var body = c.Bone("Body", c.Root, Vector3.zero, Quaternion.identity);
            c.Rig.Body = body;
            c.Part(body);
            c.Kit.Ellipsoid(Vector3.zero, new Vector3(W * 0.5f, H * 0.5f, L * 0.5f), p.Base, 12, 8);
            if (p.DorsalFin) c.Kit.DoubleQuad(new Vector3(0, H * 0.4f, -L * 0.15f), new Vector3(0, H * 0.4f, L * 0.1f), new Vector3(0, H * 0.95f, -L * 0.12f), new Vector3(0, H * 0.9f, -L * 0.2f), p.Base, p.Accent);
            // flippers
            for (int s = -1; s <= 1; s += 2)
            {
                var f = c.Bone("Flipper", body, body.TransformPoint(new Vector3(s * W * 0.4f, -H * 0.2f, L * 0.22f)), Quaternion.Euler(0, s * 35, s * -25));
                c.Part(f);
                c.Kit.Ellipsoid(new Vector3(s * L * 0.08f, 0, 0), new Vector3(L * 0.09f, H * 0.05f, L * 0.04f), p.Base, 8, 4);
                c.Rig.Wings.Add(f);
            }
            BuildNeckAndHead(c, body, body.TransformPoint(new Vector3(0, 0, L * 0.45f)), Vector3.forward, 0);
            BuildTail(c, body, body.TransformPoint(new Vector3(0, 0, -L * 0.45f)), Vector3.back, false, false);
            // tail fin on the last tail bone
            if (c.Rig.Tail.Count > 0)
            {
                var last = c.Rig.Tail[c.Rig.Tail.Count - 1];
                c.Part(last);
                float seg = p.TailLength / Mathf.Max(1, p.TailSegments);
                float fin = H * 0.9f;
                if (p.Flukes)
                {
                    c.Kit.DoubleQuad(new Vector3(0, 0, 0), new Vector3(fin, 0, seg * 0.9f), new Vector3(fin * 1.2f, 0, seg * 0.2f), new Vector3(0, 0, seg * 0.1f), p.Base, p.Accent);
                    c.Kit.DoubleQuad(new Vector3(0, 0, 0), new Vector3(0, 0, seg * 0.1f), new Vector3(-fin * 1.2f, 0, seg * 0.2f), new Vector3(-fin, 0, seg * 0.9f), p.Base, p.Accent);
                }
                else
                {
                    c.Kit.DoubleQuad(new Vector3(0, 0, 0), new Vector3(0, fin, seg * 0.9f), new Vector3(0, fin * 0.4f, seg * 0.3f), new Vector3(0, 0, seg * 0.2f), p.Base, p.Accent);
                    c.Kit.DoubleQuad(new Vector3(0, 0, 0), new Vector3(0, 0, seg * 0.2f), new Vector3(0, -fin * 0.4f, seg * 0.3f), new Vector3(0, -fin, seg * 0.9f), p.Base, p.Accent);
                }
            }
        }

        static void BuildAmmonite(Ctx c)
        {
            var p = c.P;
            float R = p.BodyLength * 0.5f;
            var body = c.Bone("Shell", c.Root, Vector3.zero, Quaternion.identity);
            c.Rig.Body = body;
            c.Part(body);
            // logarithmic spiral coiled in the y-z plane
            var pts = new List<Vector3>(); var rr = new List<float>();
            int n = 40;
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n;
                float ang = t * Mathf.PI * 5f;
                float rad = R * Mathf.Exp((t - 1f) * 1.8f);
                pts.Add(new Vector3(0, Mathf.Sin(ang) * rad, -Mathf.Cos(ang) * rad));
                rr.Add(rad * 0.42f + 0.003f);
            }
            var ribs = p.Accent;
            c.Kit.Paint = (wp, col) => Mathf.Sin(wp.y * 90f + wp.z * 70f) > 0.6f ? ribs : col;
            c.Kit.Tube(pts, rr, p.Base, p.Belly, 9, true, Vector3.right);
            c.Kit.Paint = null;
            // tentacles from the aperture
            var ap = pts[n];
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2;
                var off = new Vector3(Mathf.Cos(a) * rr[n] * 0.4f, Mathf.Sin(a) * rr[n] * 0.4f, 0);
                c.Kit.Tube(new[] { ap + off, ap + off + new Vector3(off.x * 0.5f, -R * 0.3f, -R * 0.5f) }, new[] { R * 0.05f, R * 0.02f }, p.Accent, p.Accent, 4, false);
            }
        }

        // ------------------------------------------------------------------ skinning

        static void Finish(Ctx c, Material mat, bool shadows)
        {
            var kit = c.Kit;
            var mesh = kit.Build(c.Root.name);
            var weights = new BoneWeight[kit.V.Count];
            for (int i = 0; i < weights.Length; i++) weights[i] = new BoneWeight { boneIndex0 = Mathf.Max(0, kit.Bone[i]), weight0 = 1f };
            mesh.boneWeights = weights;
            var binds = new Matrix4x4[c.Bones.Count];
            for (int i = 0; i < binds.Length; i++) binds[i] = c.Bones[i].worldToLocalMatrix * c.Root.localToWorldMatrix;
            mesh.bindposes = binds;

            var skinGo = new GameObject("Skin");
            skinGo.transform.SetParent(c.Root, false);
            var smr = skinGo.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = mesh;
            smr.bones = c.Bones.ToArray();
            smr.rootBone = c.Rig.Body != null ? c.Rig.Body : c.Root;
            smr.sharedMaterial = mat;
            smr.quality = SkinQuality.Bone1;
            smr.updateWhenOffscreen = false;
            smr.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            smr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            smr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            var b = mesh.bounds;
            smr.localBounds = new Bounds(smr.rootBone.InverseTransformPoint(c.Root.TransformPoint(b.center)), b.size * 1.6f + Vector3.one * 0.5f);
            c.Rig.Skin = smr;
            c.Rig.MeshBounds = b;
            c.Rig.CaptureBind();
        }
    }
}
