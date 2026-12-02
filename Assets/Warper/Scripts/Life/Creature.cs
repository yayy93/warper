using System.Collections.Generic;
using UnityEngine;
using Warper.Data;

namespace Warper.Life
{
    public interface IWorldQuery
    {
        float Height(float x, float z);
        bool IsWater(float x, float z);
        float WaterLevel { get; }
        float Radius { get; }
        Vector3 PlayerPosition { get; }
        List<Creature> Creatures { get; }
    }

    /// <summary>Lightweight creature AI: wander, graze, herd, stalk, flee, defend, fly, swim.</summary>
    public class Creature : MonoBehaviour
    {
        public SpeciesDef Species;
        public CreatureRig Rig;
        public IWorldQuery World;
        public Creature Leader;
        public Vector3 Home;
        public float Scale = 1f;

        public Behavior Current { get; private set; } = Behavior.Resting;
        public bool Threatened => fleeTimer > 0 || Current == Behavior.Defensive;

        enum State { Idle, Wander, Graze, Follow, Stalk, Charge, Flee, Defend, Drink, Fly, Swim }
        State state = State.Idle;
        float timer, speed, fleeTimer, callTimer, altitude, turnRate;
        Vector3 target;
        Creature prey;
        Vector3 threat;
        float yaw;

        bool Flies => Species.Movement == Movement.Fly;
        bool Swims => Species.Movement == Movement.Swim;
        bool Amphibious => Species.Movement == Movement.Amphibious;

        public void Init(SpeciesDef s, CreatureRig rig, IWorldQuery world, Vector3 home, float scale)
        {
            Species = s; Rig = rig; World = world; Home = home; Scale = scale;
            yaw = Random.value * 360f;
            timer = Random.Range(0.5f, 4f);
            callTimer = Random.Range(8f, 30f);
            altitude = Random.Range(2f, 6f);
            state = Flies ? State.Fly : Swims ? State.Swim : State.Idle;
            PickTarget();
        }

        void Update()
        {
            if (World == null || Species == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            timer -= dt;
            fleeTimer -= dt;
            Think(dt);
            Move(dt);
            AnimateRig(dt);
            callTimer -= dt;
            if (callTimer < 0)
            {
                callTimer = Random.Range(12f, 40f);
                float d = Vector3.Distance(transform.position, World.PlayerPosition);
                if (d < 60f) Audio.AudioHub.PlayCall(Species.Sound, transform.position, Scale);
            }
        }

        // ------------------------------------------------------------------ decisions

        void Think(float dt)
        {
            var pos = transform.position;
            var player = World.PlayerPosition;
            float playerDist = Vector3.Distance(new Vector3(pos.x, 0, pos.z), new Vector3(player.x, 0, player.z));

            // player too close for a skittish animal
            if (Species.FleeDistance > 0 && playerDist < Species.FleeDistance && state != State.Flee && !Flies)
            {
                threat = player; StartFlee(3f);
                return;
            }

            // predators nearby?
            if (!Species.Predator && !Flies && !Swims && state != State.Flee && state != State.Defend)
            {
                foreach (var c in World.Creatures)
                {
                    if (c == null || !c.Species.Predator || c == this) continue;
                    if (c.state != State.Stalk && c.state != State.Charge) continue;
                    if ((c.transform.position - pos).sqrMagnitude < 18f * 18f * Scale)
                    {
                        threat = c.transform.position;
                        if (Species.CanDefend) { state = State.Defend; timer = Random.Range(5f, 9f); Current = Behavior.Defensive; }
                        else StartFlee(5f);
                        return;
                    }
                }
            }

            if (timer > 0 && state != State.Follow) return;

            switch (state)
            {
                case State.Flee when fleeTimer > 0: return;
                case State.Charge:
                    state = State.Idle; timer = Random.Range(6f, 12f); prey = null; Current = Behavior.Resting; return;
                case State.Stalk:
                    if (prey != null && Vector3.Distance(prey.transform.position, pos) < 12f)
                    {
                        state = State.Charge; timer = 3f; return;
                    }
                    if (timer < -25f || prey == null) { state = State.Idle; timer = 5f; }
                    return;
                case State.Follow:
                    if (Leader == null || !Leader.isActiveAndEnabled) { Leader = null; state = State.Wander; }
                    else if (timer <= 0) { timer = Random.Range(4f, 9f); if (Random.value < 0.25f) { state = State.Graze; Current = Species.HighBrowser ? Behavior.HighBrowsing : Behavior.Grazing; } }
                    return;
            }

            if (Flies) { state = State.Fly; PickTarget(); timer = Random.Range(3f, 7f); Current = Behavior.Flying; return; }
            if (Swims) { state = State.Swim; PickTarget(); timer = Random.Range(4f, 9f); Current = Behavior.Swimming; return; }

            if (Leader != null) { state = State.Follow; timer = Random.Range(4f, 9f); return; }

            float r = Random.value;
            if (Species.Predator && r < 0.35f && FindPrey()) { state = State.Stalk; timer = 30f; Current = Behavior.Stalking; return; }
            if (r < 0.45f) { state = State.Wander; PickTarget(); timer = Random.Range(8f, 16f); }
            else if (r < 0.75f && !Species.Predator) { state = State.Graze; timer = Random.Range(5f, 12f); Current = Species.HighBrowser ? Behavior.HighBrowsing : Behavior.Grazing; }
            else if (r < 0.85f && FindWaterEdge()) { state = State.Drink; timer = Random.Range(15f, 25f); }
            else { state = State.Idle; timer = Random.Range(3f, 8f); Current = Behavior.Resting; }
        }

        void StartFlee(float seconds)
        {
            state = State.Flee; fleeTimer = seconds; timer = seconds;
            Current = Behavior.Fleeing;
            Audio.AudioHub.PlayCall(Species.Sound, transform.position, Scale * 1.1f);
        }

        bool FindPrey()
        {
            float best = 45f * 45f; prey = null;
            foreach (var c in World.Creatures)
            {
                if (c == null || c == this || c.Species.Predator || c.Species.Movement == Movement.Fly || c.Species.Movement == Movement.Swim) continue;
                float d = (c.transform.position - transform.position).sqrMagnitude;
                if (d < best) { best = d; prey = c; }
            }
            return prey != null;
        }

        bool FindWaterEdge()
        {
            for (int i = 0; i < 12; i++)
            {
                var p = transform.position + Quaternion.Euler(0, i * 30f, 0) * Vector3.forward * Random.Range(8f, 30f);
                if (World.IsWater(p.x, p.z))
                {
                    // step back onto the bank
                    var dir = (p - transform.position).normalized;
                    for (int k = 0; k < 20; k++)
                    {
                        p -= dir * 0.7f;
                        if (!World.IsWater(p.x, p.z)) { target = p; return true; }
                    }
                }
            }
            return false;
        }

        void PickTarget()
        {
            float range = Flies ? 35f : Swims ? 25f : 22f;
            for (int i = 0; i < 16; i++)
            {
                var p = Home + new Vector3(Random.Range(-range, range), 0, Random.Range(-range, range));
                if (new Vector2(p.x, p.z).magnitude > World.Radius - 5f) continue;
                bool water = World.IsWater(p.x, p.z);
                if (Swims && !water) continue;
                if (!Swims && !Flies && !Amphibious && water) continue;
                target = p;
                return;
            }
            target = Home;
        }

        // ------------------------------------------------------------------ locomotion

        void Move(float dt)
        {
            var pos = transform.position;
            Vector3 goal = target;
            float want = 0;
            switch (state)
            {
                case State.Wander: case State.Fly: case State.Swim:
                    want = Species.WalkSpeed; break;
                case State.Drink:
                    want = Species.WalkSpeed * 0.8f; break;
                case State.Follow:
                    if (Leader != null)
                    {
                        var off = Quaternion.Euler(0, (GetInstanceID() % 7) * 51f, 0) * Vector3.forward * (3f + Leader.Rig.Plan.BodyLength * 0.8f) * Scale;
                        goal = Leader.transform.position + off;
                        want = Mathf.Clamp(Vector3.Distance(goal, pos) * 0.4f, 0, Species.WalkSpeed * 1.3f);
                        if (want < 0.15f) want = 0;
                        Current = want > 0 ? (Species.Herd ? Behavior.Herding : Species.Id == "afarensis" ? Behavior.BipedalWalking : Behavior.Wandering) : (Species.HighBrowser ? Behavior.HighBrowsing : Behavior.Grazing);
                    }
                    break;
                case State.Stalk:
                    if (prey != null) { goal = prey.transform.position; want = Species.WalkSpeed * 0.75f; }
                    break;
                case State.Charge:
                    if (prey != null) { goal = prey.transform.position; want = Species.RunSpeed; }
                    break;
                case State.Flee:
                    goal = pos + (pos - threat).normalized * 20f;
                    want = Species.RunSpeed;
                    break;
                case State.Defend:
                    // turn the tail (and spikes) towards the threat
                    goal = pos + (pos - threat).normalized * 3f;
                    want = 0;
                    Current = Behavior.Defensive;
                    break;
            }

            if (state == State.Wander || state == State.Drink)
            {
                if (Vector3.Distance(new Vector3(pos.x, 0, pos.z), new Vector3(goal.x, 0, goal.z)) < 1.5f * Scale)
                {
                    want = 0;
                    if (state == State.Drink) Current = Behavior.Drinking;
                }
                else Current = Species.Id == "afarensis" ? Behavior.BipedalWalking : Amphibious && World.IsWater(pos.x, pos.z) ? Behavior.Wading : Species.Herd ? Behavior.Herding : Behavior.Wandering;
            }
            if (state == State.Swim) Current = Behavior.Swimming;

            // keep personal space around the player
            var toPlayer = World.PlayerPosition - pos; toPlayer.y = 0;
            float personal = 1.5f + Rig.Plan.BodyLength * 0.6f * Scale;
            if (toPlayer.magnitude < personal && !Flies)
            {
                goal = pos - toPlayer.normalized * 4f;
                want = Mathf.Max(want, Species.WalkSpeed);
            }

            speed = Mathf.MoveTowards(speed, want * Scale, dt * (Species.RunSpeed + 1f));
            var dir = goal - pos; dir.y = 0;
            if (dir.sqrMagnitude > 0.01f && (speed > 0.01f || state == State.Defend))
            {
                float desired = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                float turnSpeed = Flies ? 120f : Mathf.Lerp(140f, 40f, Mathf.Clamp01(Rig.Plan.BodyLength / 12f));
                float newYaw = Mathf.MoveTowardsAngle(yaw, desired, turnSpeed * dt);
                turnRate = Mathf.DeltaAngle(yaw, newYaw) / Mathf.Max(dt, 1e-4f);
                yaw = newYaw;
            }
            else turnRate = 0;

            var fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            var next = pos + fwd * speed * dt;

            // terrain / water constraints
            if (!Flies && !Swims && !Amphibious && World.IsWater(next.x, next.z)) { next = pos; if (state == State.Wander) PickTarget(); }
            if (Swims && !World.IsWater(next.x, next.z)) { next = pos; PickTarget(); yaw += 90; }
            if (new Vector2(next.x, next.z).magnitude > World.Radius) { next = pos; target = Home; }

            float ground = World.Height(next.x, next.z);
            if (Flies)
            {
                if (state == State.Fly && timer < 1f) altitude = Mathf.Lerp(altitude, Random.Range(1.2f, 8f), 0.3f);
                float alt = ground + altitude + Mathf.Sin(Time.time * 0.8f + GetInstanceID()) * 0.4f;
                next.y = Mathf.Lerp(pos.y, Mathf.Max(alt, World.WaterLevel + 1f), dt * 1.5f);
            }
            else if (Swims)
            {
                float depth = Mathf.Max(0.4f, Rig.Plan.BodyHeight * Scale);
                next.y = Mathf.Max(ground + depth * 0.6f, World.WaterLevel - depth);
            }
            else if (Amphibious && World.IsWater(next.x, next.z))
            {
                // wade or float with the back just awash
                next.y = Mathf.Max(ground, World.WaterLevel - Rig.Plan.HipHeight * Scale * 0.9f);
            }
            else next.y = ground;

            transform.position = next;
            // pitch the body to the slope for walkers
            float pitch = 0;
            if (!Flies && !Swims)
            {
                float half = Rig.Plan.BodyLength * 0.4f * Scale;
                float hf = World.Height(next.x + fwd.x * half, next.z + fwd.z * half);
                float hb = World.Height(next.x - fwd.x * half, next.z - fwd.z * half);
                pitch = -Mathf.Atan2(hf - hb, half * 2f) * Mathf.Rad2Deg * 0.7f;
            }
            transform.rotation = Quaternion.Euler(pitch, yaw, 0);
        }

        void AnimateRig(float dt)
        {
            if (Rig == null) return;
            var pose = new CreatureRig.Pose
            {
                Speed = speed / Mathf.Max(0.01f, Scale),
                MaxSpeed = Species.RunSpeed,
                Behavior = Current,
                HeadDown = (Current == Behavior.Grazing || Current == Behavior.Drinking) ? 1f : Current == Behavior.Foraging ? 0.6f : 0f,
                HeadUp = Current == Behavior.HighBrowsing ? 1f : 0f,
                Alarm = Current == Behavior.Defensive ? 1f : 0f,
                Turn = turnRate,
            };
            var player = World.PlayerPosition;
            if ((player - transform.position).sqrMagnitude < 15f * 15f && !Flies && Current != Behavior.Grazing) pose.LookAt = player;
            else if (state == State.Stalk && prey != null) pose.LookAt = prey.transform.position + Vector3.up;
            Rig.Animate(dt, pose);
        }
    }
}
