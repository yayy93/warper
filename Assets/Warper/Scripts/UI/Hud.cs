using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Warper.VR;

namespace Warper.UI
{
    /// <summary>Head-following (lazy) notifications: new clues, discoveries, leads, progress bars.</summary>
    public class Hud : MonoBehaviour
    {
        public static Hud Instance { get; private set; }
        RectTransform panel;
        Text toastText, progressText;
        Image progressFill, toastBg;
        readonly Queue<(string, Color)> queue = new Queue<(string, Color)>();
        float toastUntil, progressUntil;

        public static void Create()
        {
            var go = new GameObject("HUD");
            Instance = go.AddComponent<Hud>();
            Instance.Build();
        }

        void Build()
        {
            panel = UIKit.Panel(transform, "HUD", new Vector2(640, 200), null);
            toastBg = UIKit.Box(panel, new Color(0.02f, 0.08f, 0.1f, 0.85f), new Rect(40, 0, 560, 92));
            toastText = UIKit.Label(panel, "", 24, new Rect(56, 8, 528, 80), UIKit.Text, TextAnchor.MiddleCenter);
            var pbg = UIKit.Box(panel, new Color(0, 0, 0, 0.6f), new Rect(170, 120, 300, 16));
            progressFill = UIKit.Box(panel, UIKit.Warn, new Rect(170, 120, 0, 16));
            progressText = UIKit.Label(panel, "", 20, new Rect(90, 140, 460, 40), UIKit.Warn, TextAnchor.UpperCenter);
            pbg.gameObject.SetActive(false);
            progressBg = pbg;
            SetToastVisible(false);
            SetProgressVisible(false);
        }
        Image progressBg;

        public static void Toast(string text, Color? color = null, bool urgent = false)
        {
            if (Instance == null) return;
            if (urgent) { Instance.queue.Clear(); Instance.toastUntil = 0; }
            Instance.queue.Enqueue((text, color ?? UIKit.Accent));
        }

        /// <summary>Show a progress bar (0..1) with a label for this frame and a moment after.</summary>
        public static void Progress(string label, float value)
        {
            if (Instance == null) return;
            Instance.progressText.text = label;
            Instance.progressFill.rectTransform.sizeDelta = new Vector2(300 * Mathf.Clamp01(value), 16);
            Instance.progressUntil = Time.time + 0.25f;
        }

        void SetToastVisible(bool v) { toastBg.enabled = v; toastText.enabled = v; }
        void SetProgressVisible(bool v) { progressBg.gameObject.SetActive(v); progressFill.enabled = v; progressText.enabled = v; }

        void LateUpdate()
        {
            if (Rig.Instance == null) return;
            var head = Rig.Instance.Head;
            // lazy follow: stays put until the view drifts, then glides back (comfortable in VR)
            var want = head.position + head.forward * 1.4f + head.up * -0.28f;
            if (Vector3.Distance(transform.position, want) > 0.35f || Vector3.Angle(head.forward, transform.position - head.position) > 25f)
                transform.position = Vector3.Lerp(transform.position, want, Time.deltaTime * 3f);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(transform.position - head.position), Time.deltaTime * 6f);

            if (Time.time > toastUntil)
            {
                if (queue.Count > 0)
                {
                    var (t, c) = queue.Dequeue();
                    toastText.text = t; toastText.color = c;
                    toastUntil = Time.time + Mathf.Clamp(2.2f + t.Length * 0.03f, 2.5f, 6f);
                    SetToastVisible(true);
                }
                else SetToastVisible(false);
            }
            SetProgressVisible(Time.time < progressUntil);
        }
    }
}
