using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using Warper.Interaction;
using Warper.Rendering;
using TrackedPoseDriver = UnityEngine.InputSystem.XR.TrackedPoseDriver;

namespace Warper.VR
{
    /// <summary>
    /// Builds the player rig at runtime (floor-tracked camera, two controllers) and handles comfort-first
    /// locomotion: smooth move (left stick), 30° snap turn (right stick), teleport (push right stick forward).
    /// With no headset it falls back to a desktop rig with the same interactions.
    /// </summary>
    public class Rig : MonoBehaviour
    {
        public static Rig Instance { get; private set; }

        public Transform Root => transform;
        public Transform Offset { get; private set; }
        public Camera Cam { get; private set; }
        public Transform Head => Cam.transform;
        public Hand Left { get; private set; }
        public Hand Right { get; private set; }
        public IGround Ground;
        public bool IsXR { get; private set; }
        public bool LocomotionEnabled = true;
        public float MoveSpeed = 2.2f;

        Material fadeMat;
        float fadeAlpha;
        bool snapLatched, teleporting;
        Vector3 teleportTarget; bool teleportValid;
        LineRenderer arc; Transform arcMarker;
        float desktopYaw, desktopPitch;
        const float DesktopEyeHeight = 1.65f;

        public static Rig Create()
        {
            var go = new GameObject("Player Rig");
            Instance = go.AddComponent<Rig>();
            Instance.Build();
            return Instance;
        }

        void Build()
        {
            VRInput.Init();
            Offset = new GameObject("Camera Offset").transform;
            Offset.SetParent(transform, false);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.SetActive(false);
            camGo.transform.SetParent(Offset, false);
            Cam = camGo.AddComponent<Camera>();
            Cam.nearClipPlane = 0.05f;
            Cam.farClipPlane = 1500f;
            camGo.AddComponent<AudioListener>();
            var tpd = camGo.AddComponent<TrackedPoseDriver>();
            tpd.positionInput = new InputActionProperty(Pose("<XRHMD>/centerEyePosition", "Vector3"));
            tpd.rotationInput = new InputActionProperty(Pose("<XRHMD>/centerEyeRotation", "Quaternion"));
            camGo.SetActive(true);

            Left = MakeHand(true);
            Right = MakeHand(false);

            // fade sphere
            var fk = new MeshKit();
            fk.Ellipsoid(Vector3.zero, Vector3.one * 0.3f, Color.white, 12, 8);
            fadeMat = new Material(Shader.Find("Warper/Fade"));
            fadeMat.SetColor("_Color", new Color(0, 0, 0, 0));
            var fs = MeshKit.Spawn("Fader", fk.Build(), fadeMat, Cam.transform, false);
            fs.GetComponent<MeshRenderer>().enabled = false;
            fadeRenderer = fs.GetComponent<MeshRenderer>();

            arc = new GameObject("Teleport Arc").AddComponent<LineRenderer>();
            arc.transform.SetParent(transform, false);
            arc.sharedMaterial = Materials.Get(MatKind.Holo);
            arc.widthMultiplier = 0.02f;
            arc.useWorldSpace = true;
            arc.enabled = false;
            var mk = new MeshKit();
            for (int i = 0; i < 24; i++)
            {
                float a0 = i / 24f * Mathf.PI * 2, a1 = (i + 1) / 24f * Mathf.PI * 2;
                mk.Cylinder(new Vector3(Mathf.Cos(a0) * 0.35f, 0.02f, Mathf.Sin(a0) * 0.35f), new Vector3(Mathf.Cos(a1) * 0.35f, 0.02f, Mathf.Sin(a1) * 0.35f), 0.015f, 0.015f, new Color(0.3f, 0.9f, 1f), 4, false);
            }
            arcMarker = MeshKit.Spawn("Teleport Marker", mk.Build(), Materials.Get(MatKind.Holo), transform, false).transform;
            arcMarker.gameObject.SetActive(false);

            StartCoroutine(DetectXR());
        }
        MeshRenderer fadeRenderer;

        static InputAction Pose(string path, string type)
        {
            var a = new InputAction(type: InputActionType.Value, expectedControlType: type);
            a.AddBinding(path);
            return a;
        }

        Hand MakeHand(bool left)
        {
            string h = left ? "{LeftHand}" : "{RightHand}";
            var go = new GameObject(left ? "Left Hand" : "Right Hand");
            go.SetActive(false);
            go.transform.SetParent(Offset, false);
            var tpd = go.AddComponent<TrackedPoseDriver>();
            tpd.positionInput = new InputActionProperty(Pose($"<XRController>{h}/devicePosition", "Vector3"));
            tpd.rotationInput = new InputActionProperty(Pose($"<XRController>{h}/deviceRotation", "Quaternion"));
            var aimGo = new GameObject(left ? "Left Aim" : "Right Aim");
            aimGo.SetActive(false);
            aimGo.transform.SetParent(Offset, false);
            var atpd = aimGo.AddComponent<TrackedPoseDriver>();
            var ap = Pose($"<XRController>{h}/pointerPosition", "Vector3");
            ap.AddBinding($"<XRController>{h}/devicePosition");
            var ar = Pose($"<XRController>{h}/pointerRotation", "Quaternion");
            ar.AddBinding($"<XRController>{h}/deviceRotation");
            atpd.positionInput = new InputActionProperty(ap);
            atpd.rotationInput = new InputActionProperty(ar);
            aimGo.SetActive(true);
            var hand = go.AddComponent<Hand>();
            hand.IsLeft = left;
            hand.Aim = aimGo.transform;
            go.SetActive(true);
            hand.Build();
            return hand;
        }

        IEnumerator DetectXR()
        {
            var args = System.Environment.GetCommandLineArgs();
            bool forceDesktop = System.Array.IndexOf(args, "-desktop") >= 0;
            float t = 0;
            while (!forceDesktop && t < 2f && !XRSettings.isDeviceActive) { t += Time.unscaledDeltaTime; yield return null; }
            IsXR = !forceDesktop && XRSettings.isDeviceActive;
            VRInput.Desktop = !IsXR;
            if (IsXR)
            {
                var subs = new List<XRInputSubsystem>();
                SubsystemManager.GetSubsystems(subs);
                bool floor = false;
                foreach (var s in subs) floor |= s.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor);
                if (!floor) Offset.localPosition = new Vector3(0, 1.6f, 0);
            }
            else EnterDesktopMode();
        }

        void EnterDesktopMode()
        {
            foreach (var tpd in GetComponentsInChildren<TrackedPoseDriver>()) tpd.enabled = false;
            Cam.transform.localPosition = new Vector3(0, DesktopEyeHeight, 0);
            Cam.transform.localRotation = Quaternion.identity;
            Cam.fieldOfView = 70f;
            // hands ride along with the camera
            Left.transform.SetParent(Cam.transform, false);
            Left.transform.localPosition = new Vector3(-0.22f, -0.28f, 0.45f);
            Left.transform.localRotation = Quaternion.Euler(-30, 20, 0);
            Right.transform.SetParent(Cam.transform, false);
            Right.transform.localPosition = new Vector3(0.22f, -0.28f, 0.45f);
            Right.transform.localRotation = Quaternion.Euler(-10, -8, 0);
            Right.Aim.SetParent(Cam.transform, false);
            Left.Aim.SetParent(Left.transform, false);
            Left.PointerEnabled = false;
        }

        void Update()
        {
            VRInput.Update();
            float dt = Time.deltaTime;
            if (VRInput.Desktop) DesktopLook();
            if (LocomotionEnabled && Ground != null) Locomotion(dt);
            else { arc.enabled = false; arcMarker.gameObject.SetActive(false); }
            Right.Tick();
            Left.Tick();
            UpdateFade();
        }

        void DesktopLook()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;
            if (mouse.rightButton.isPressed)
            {
                var d = mouse.delta.ReadValue() * 0.12f;
                desktopYaw += d.x; desktopPitch = Mathf.Clamp(desktopPitch - d.y, -80, 80);
                Cam.transform.localRotation = Quaternion.Euler(desktopPitch, desktopYaw, 0);
            }
            // right-hand ray follows the mouse cursor
            var ray = Cam.ScreenPointToRay(mouse.position.ReadValue());
            Right.Aim.position = ray.origin;
            Right.Aim.rotation = Quaternion.LookRotation(ray.direction, Cam.transform.up);
        }

        // ------------------------------------------------------------------ locomotion

        Vector3 FeetXZ => new Vector3(Head.position.x, 0, Head.position.z);

        void Locomotion(float dt)
        {
            var l = VRInput.Left; var r = VRInput.Right;
            var s = l.Stick;
            if (s.magnitude > 0.15f)
            {
                var fwd = Head.forward; fwd.y = 0; fwd.Normalize();
                var right = Head.right; right.y = 0; right.Normalize();
                float speed = MoveSpeed * (l.StickClickHeld ? 2f : 1f);
                var move = (fwd * s.y + right * s.x) * speed * dt;
                var next = FeetXZ + move;
                if (Ground.CanStand(next.x, next.z)) transform.position += move;
            }
            // keep feet on the ground and inside the area
            var feet = FeetXZ;
            var clamped = Ground.ClampToArea(feet);
            transform.position += new Vector3(clamped.x - feet.x, 0, clamped.z - feet.z);
            float gy = Ground.GroundHeight(Head.position.x, Head.position.z);
            var p = transform.position;
            p.y = Mathf.Lerp(p.y, gy, Mathf.Clamp01(dt * 12f));
            transform.position = p;

            // snap turn
            float rx = r.Stick.x;
            if (Mathf.Abs(rx) > 0.7f && !snapLatched) { snapLatched = true; Turn(Mathf.Sign(rx) * 30f); }
            else if (Mathf.Abs(rx) < 0.3f) snapLatched = false;

            // teleport arc
            if (r.Stick.y > 0.7f)
            {
                teleporting = true;
                UpdateArc();
            }
            else if (teleporting)
            {
                teleporting = false;
                arc.enabled = false; arcMarker.gameObject.SetActive(false);
                Right.PointerEnabled = true;
                if (teleportValid) StartCoroutine(BlinkTo(teleportTarget));
            }
        }

        void UpdateArc()
        {
            Right.PointerEnabled = false;
            var pts = new List<Vector3>();
            var pos = Right.Aim.position;
            var vel = Right.Aim.forward * 9f;
            teleportValid = false;
            for (int i = 0; i < 90; i++)
            {
                pts.Add(pos);
                var next = pos + vel * 0.03f;
                vel += Physics.gravity * 0.03f;
                float g = Ground.GroundHeight(next.x, next.z);
                if (next.y <= g)
                {
                    next.y = g;
                    pts.Add(next);
                    teleportTarget = next;
                    teleportValid = Ground.CanStand(next.x, next.z) && Vector3.Distance(Ground.ClampToArea(next), new Vector3(next.x, 0, next.z)) < 0.01f;
                    break;
                }
                pos = next;
            }
            arc.enabled = true;
            arc.positionCount = pts.Count;
            arc.SetPositions(pts.ToArray());
            var c = teleportValid ? new Color(0.3f, 0.9f, 1f, 0.9f) : new Color(1f, 0.3f, 0.3f, 0.6f);
            arc.startColor = c; arc.endColor = c;
            arcMarker.gameObject.SetActive(teleportValid);
            arcMarker.position = teleportTarget;
        }

        IEnumerator BlinkTo(Vector3 target)
        {
            yield return FadeTo(1, 0.1f);
            PlaceFeet(target);
            yield return FadeTo(0, 0.15f);
        }

        public void Turn(float degrees)
        {
            var pivot = Head.position;
            transform.RotateAround(pivot, Vector3.up, degrees);
            if (VRInput.Desktop) { desktopYaw += 0; }
        }

        /// <summary>Moves the rig so the player's feet (head projected to the floor) land on `feet`.</summary>
        public void PlaceFeet(Vector3 feet, float? yaw = null)
        {
            if (yaw.HasValue)
            {
                float headYaw = Head.eulerAngles.y;
                transform.RotateAround(new Vector3(Head.position.x, 0, Head.position.z), Vector3.up, yaw.Value - headYaw);
            }
            var offset = new Vector3(Head.position.x - transform.position.x, 0, Head.position.z - transform.position.z);
            transform.position = new Vector3(feet.x, feet.y, feet.z) - offset;
        }

        // ------------------------------------------------------------------ fading

        public IEnumerator FadeTo(float alpha, float duration, Color? color = null)
        {
            var c = color ?? Color.black;
            float start = fadeAlpha;
            for (float t = 0; t < duration; t += Time.unscaledDeltaTime)
            {
                fadeAlpha = Mathf.Lerp(start, alpha, t / duration);
                fadeMat.SetColor("_Color", new Color(c.r, c.g, c.b, fadeAlpha));
                yield return null;
            }
            fadeAlpha = alpha;
            fadeMat.SetColor("_Color", new Color(c.r, c.g, c.b, fadeAlpha));
        }

        void UpdateFade() => fadeRenderer.enabled = fadeAlpha > 0.001f;
    }
}
