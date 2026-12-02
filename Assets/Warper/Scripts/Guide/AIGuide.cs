using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Warper.Audio;
using Warper.Rendering;
using Warper.UI;
using Warper.VR;

namespace Warper.Guide
{
    /// <summary>
    /// ARIA - the station's Archival Research &amp; Interpretation Assistant. A small holographic drone that
    /// floats beside the player and speaks through subtitles (with a synthesised chirp per line; recorded
    /// voice-over can replace it later). Lines queue; important ones can interrupt.
    /// </summary>
    public class AIGuide : MonoBehaviour
    {
        public static AIGuide Instance { get; private set; }
        public static bool Muted;

        Transform drone, ring, eye;
        RectTransform panel;
        Text nameText, lineText;
        readonly Queue<string> queue = new Queue<string>();
        string current = "";
        float shownChars, holdUntil;
        Vector3 vel;
        public Transform Anchor;   // optional fixed spot (e.g. beside the globe)

        public static void Create()
        {
            var go = new GameObject("ARIA Guide");
            Instance = go.AddComponent<AIGuide>();
            Instance.Build();
        }

        void Build()
        {
            drone = new GameObject("Drone").transform;
            drone.SetParent(transform, false);
            var k = new MeshKit();
            k.Ellipsoid(Vector3.zero, Vector3.one * 0.07f, new Color(0.75f, 0.8f, 0.85f), 12, 8);
            k.Ellipsoid(new Vector3(0, -0.05f, 0), new Vector3(0.05f, 0.02f, 0.05f), new Color(0.3f, 0.32f, 0.36f), 10, 4);
            MeshKit.Spawn("Body", k.Build(), Materials.Get(MatKind.Glow), drone, false);
            var ek = new MeshKit();
            ek.Ellipsoid(new Vector3(0, 0.005f, 0.062f), new Vector3(0.028f, 0.018f, 0.012f), new Color(0.3f, 0.9f, 1f), 10, 5);
            eye = MeshKit.Spawn("Eye", ek.Build(), Materials.Get(MatKind.Holo), drone, false).transform;
            var rk = new MeshKit();
            for (int i = 0; i < 24; i++)
            {
                float a0 = i / 24f * Mathf.PI * 2, a1 = (i + 1) / 24f * Mathf.PI * 2;
                rk.Cylinder(new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * 0.11f, new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * 0.11f, 0.004f, 0.004f, new Color(0.3f, 0.85f, 1f), 3, false);
            }
            ring = MeshKit.Spawn("Ring", rk.Build(), Materials.Get(MatKind.Holo), drone, false).transform;

            panel = UIKit.Panel(transform, "Subtitles", new Vector2(560, 150), new Color(0.02f, 0.06f, 0.09f, 0.82f));
            panel.localPosition = new Vector3(0, -0.2f, 0);
            nameText = UIKit.Label(panel, "ARIA", 18, new Rect(18, 10, 200, 24), UIKit.Accent, TextAnchor.UpperLeft, FontStyle.Bold);
            lineText = UIKit.Label(panel, "", 22, new Rect(18, 36, 524, 108));
            panel.gameObject.SetActive(false);
        }

        public static void Say(string line, bool interrupt = false)
        {
            if (Instance == null || string.IsNullOrEmpty(line)) return;
            if (interrupt) { Instance.queue.Clear(); Instance.holdUntil = 0; Instance.current = ""; }
            if (Instance.queue.Count > 6) Instance.queue.Dequeue();
            Instance.queue.Enqueue(line);
        }

        public static void SayAll(IEnumerable<string> lines, bool interrupt = false)
        {
            bool first = true;
            foreach (var l in lines) { Say(l, interrupt && first); first = false; }
        }

        public static bool Busy => Instance != null && (Instance.queue.Count > 0 || Time.time < Instance.holdUntil);

        void Update()
        {
            if (Rig.Instance == null) return;
            var head = Rig.Instance.Head;
            float t = Time.time;

            // float beside the player (or at an anchor), bobbing gently
            Vector3 target;
            if (Anchor != null) target = Anchor.position;
            else
            {
                var fwd = head.forward; fwd.y = 0; fwd.Normalize();
                var right = Vector3.Cross(Vector3.up, fwd);
                target = head.position + fwd * 1.1f - right * 0.62f + Vector3.down * 0.08f;
            }
            target += Vector3.up * Mathf.Sin(t * 1.3f) * 0.03f;
            transform.position = Vector3.SmoothDamp(transform.position, target, ref vel, 0.6f);
            var look = head.position - transform.position; look.y *= 0.3f;
            if (look.sqrMagnitude > 0.001f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(-look), Time.deltaTime * 3f);
            drone.localRotation = Quaternion.Euler(0, 180, 0);
            ring.localRotation = Quaternion.Euler(Mathf.Sin(t * 0.7f) * 20f, t * 60f, 0);

            // speaking
            if (string.IsNullOrEmpty(current) || (shownChars >= current.Length && Time.time > holdUntil))
            {
                if (queue.Count > 0 && !Muted)
                {
                    current = queue.Dequeue();
                    shownChars = 0;
                    holdUntil = Time.time + 2.2f + current.Length * 0.045f;
                    panel.gameObject.SetActive(true);
                    AudioHub.PlayAt("voice", transform.position, 0.5f, Random.Range(0.95f, 1.1f), 10f);
                }
                else if (Time.time > holdUntil + 0.5f) { panel.gameObject.SetActive(false); current = ""; }
            }
            if (!string.IsNullOrEmpty(current) && shownChars < current.Length)
            {
                shownChars = Mathf.Min(current.Length, shownChars + Time.deltaTime * 55f);
                lineText.text = current.Substring(0, (int)shownChars);
            }
            float talk = panel.gameObject.activeSelf && shownChars < (current?.Length ?? 0) ? 1f : 0f;
            eye.localScale = Vector3.one * (1f + talk * 0.25f * Mathf.Abs(Mathf.Sin(t * 18f)));
        }
    }
}
