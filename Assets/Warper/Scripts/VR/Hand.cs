using UnityEngine;
using Warper.Interaction;
using Warper.Rendering;

namespace Warper.VR
{
    /// <summary>A controller: stylised model, laser pointer, trigger/grip interaction and haptics.</summary>
    public class Hand : MonoBehaviour
    {
        public bool IsLeft;
        public HandInput Input => VRInput.For(IsLeft);
        public Transform Aim;               // pointer pose (forward = ray)
        public Transform Grip => transform;  // grip pose
        public Transform Wrist;             // where the Temporal Anchor is mounted
        public bool PointerEnabled = true;
        public bool Scanning;               // set by Scannable while a scan is running

        public IPointerTarget Hovered { get; private set; }
        public RaycastHit LastHit { get; private set; }
        public bool HasHit { get; private set; }
        public IGrabTarget Held { get; private set; }
        public Ray AimRay => new Ray(Aim.position, Aim.forward);

        IPointerTarget pressed;
        LineRenderer line;
        Transform reticle;
        const float MaxDistance = 60f;
        static readonly Color Idle = new Color(0.3f, 0.8f, 1f, 0.35f), Hot = new Color(0.4f, 1f, 0.8f, 0.9f), ScanCol = new Color(1f, 0.8f, 0.3f, 1f);

        public void Build()
        {
            var body = new MeshKit();
            var shell = IsLeft ? new Color(0.2f, 0.22f, 0.26f) : new Color(0.22f, 0.24f, 0.28f);
            body.Ellipsoid(new Vector3(0, -0.01f, -0.02f), new Vector3(0.022f, 0.03f, 0.05f), shell, 10, 7);
            body.Ellipsoid(new Vector3(0, 0.012f, 0.03f), new Vector3(0.026f, 0.014f, 0.03f), shell * 1.2f, 8, 5);
            // tracking ring
            for (int i = 0; i < 16; i++)
            {
                float a0 = i / 16f * Mathf.PI * 2f, a1 = (i + 1) / 16f * Mathf.PI * 2f;
                float side = IsLeft ? -1 : 1;
                var c = new Vector3(side * 0.015f, 0.03f, 0.035f);
                body.Cylinder(c + new Vector3(Mathf.Cos(a0) * 0.04f, Mathf.Sin(a0) * 0.04f, 0), c + new Vector3(Mathf.Cos(a1) * 0.04f, Mathf.Sin(a1) * 0.04f, 0), 0.005f, 0.005f, shell, 4, false);
            }
            var model = MeshKit.Spawn("Controller", body.Build("Controller"), Materials.Get(MatKind.Prop), transform, false);
            model.transform.localRotation = Quaternion.Euler(20, 0, 0);

            var glow = new MeshKit();
            glow.Ellipsoid(new Vector3(0, 0.03f, 0.045f), Vector3.one * 0.006f, new Color(0.3f, 0.9f, 1f), 6, 4);
            MeshKit.Spawn("Glow", glow.Build(), Materials.Get(MatKind.Holo), model.transform, false);

            var wrist = new GameObject("Wrist").transform;
            wrist.SetParent(transform, false);
            wrist.localPosition = new Vector3(IsLeft ? 0.02f : -0.02f, 0.02f, -0.12f);
            wrist.localRotation = Quaternion.Euler(0, 0, 0);
            Wrist = wrist;

            line = new GameObject("Laser").AddComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            line.sharedMaterial = Materials.Get(MatKind.Holo);
            line.positionCount = 2;
            line.widthMultiplier = 0.004f;
            line.numCapVertices = 2;
            line.useWorldSpace = true;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var rk = new MeshKit();
            rk.Ellipsoid(Vector3.zero, Vector3.one * 0.5f, Color.white, 8, 6);
            reticle = MeshKit.Spawn("Reticle", rk.Build(), Materials.Get(MatKind.Holo), null, false).transform;
            reticle.localScale = Vector3.one * 0.012f;
        }

        public void Haptic(float amp, float dur) => Input?.Haptic(amp, dur);

        void OnDestroy() { if (reticle) Destroy(reticle.gameObject); }

        public void Tick()
        {
            if (Aim == null || Input == null) return;
            bool show = PointerEnabled && gameObject.activeInHierarchy && Held == null;
            IPointerTarget target = null;
            HasHit = false;
            if (show && Physics.Raycast(AimRay, out var hit, MaxDistance, ~0, QueryTriggerInteraction.Collide))
            {
                target = hit.collider.GetComponentInParent<IPointerTarget>();
                LastHit = hit; HasHit = true;
            }

            if (pressed == null && target != Hovered)
            {
                Hovered?.OnHoverExit(this);
                Hovered = target;
                if (Hovered != null) { Hovered.OnHoverEnter(this); Haptic(0.08f, 0.02f); }
            }

            if (Input.TriggerDown && Hovered != null && Held == null) { pressed = Hovered; pressed.OnPointerDown(this, LastHit); }
            if (pressed != null)
            {
                if (Input.TriggerHeld) pressed.OnPointerHeld(this, LastHit);
                if (Input.TriggerUp || !Input.TriggerHeld) { var p = pressed; pressed = null; p.OnPointerUp(this); }
            }

            // grabbing: near first, then distance-grab whatever the pointer is on
            if (Input.GripDown && Held == null)
            {
                IGrabTarget grab = null;
                foreach (var col in Physics.OverlapSphere(Grip.position, 0.09f, ~0, QueryTriggerInteraction.Collide))
                {
                    var g = col.GetComponentInParent<IGrabTarget>();
                    if (g != null && g.CanGrab(this, false)) { grab = g; break; }
                }
                if (grab == null && HasHit)
                {
                    var g = LastHit.collider.GetComponentInParent<IGrabTarget>();
                    if (g != null && g.CanGrab(this, true)) grab = g;
                }
                if (grab != null) { Held = grab; grab.OnGrab(this); Haptic(0.4f, 0.05f); }
            }
            if (Held != null && (Input.GripUp || !Input.GripHeld)) Release();

            // visuals
            bool drawLine = show && (!VRInput.Desktop || Scanning);
            line.enabled = drawLine;
            if (drawLine)
            {
                var end = HasHit ? LastHit.point : Aim.position + Aim.forward * (Hovered != null ? 3f : 1.2f);
                line.SetPosition(0, Aim.position);
                line.SetPosition(1, end);
                var c = Scanning ? ScanCol : Hovered != null ? Hot : Idle;
                var fade = c; fade.a = 0;
                line.startColor = c; line.endColor = Hovered != null || Scanning ? c : fade;
                line.widthMultiplier = Scanning ? 0.008f : 0.004f;
            }
            reticle.gameObject.SetActive(show && HasHit);
            if (HasHit)
            {
                reticle.position = LastHit.point;
                float d = Vector3.Distance(Camera.main ? Camera.main.transform.position : Aim.position, LastHit.point);
                reticle.localScale = Vector3.one * Mathf.Clamp(d * 0.008f, 0.006f, 0.08f) * (Hovered != null ? 1.4f : 1f);
            }
        }

        public void Release()
        {
            if (Held == null) return;
            var h = Held; Held = null;
            h.OnRelease(this);
        }

        public void ForceRelease(IGrabTarget t) { if (Held == t) Held = null; }
    }
}
