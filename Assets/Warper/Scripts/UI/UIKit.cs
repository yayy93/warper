using System;
using UnityEngine;
using UnityEngine.UI;
using Warper.Audio;
using Warper.Interaction;
using Warper.VR;

namespace Warper.UI
{
    /// <summary>
    /// World-space UI builder. Panels use 1 unit = 1 mm (canvas scale 0.001), text is rendered at a
    /// high dynamic pixel density so it stays crisp in the headset. Rects are given from the top-left.
    /// </summary>
    public static class UIKit
    {
        public static readonly Color PanelBg = new Color(0.02f, 0.07f, 0.1f, 0.86f);
        public static readonly Color Accent = new Color(0.3f, 0.85f, 1f);
        public static readonly Color AccentDim = new Color(0.12f, 0.35f, 0.45f, 0.9f);
        public static readonly Color Text = new Color(0.88f, 0.96f, 1f);
        public static readonly Color TextDim = new Color(0.6f, 0.75f, 0.8f);
        public static readonly Color Warn = new Color(1f, 0.7f, 0.25f);
        public static readonly Color Good = new Color(0.45f, 1f, 0.6f);
        public static readonly Color Bad = new Color(1f, 0.4f, 0.35f);

        static Font font;
        public static Font Font => font ??= Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        public static RectTransform Panel(Transform parent, string name, Vector2 sizeMm, Color? bg = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 4f;
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = sizeMm;
            rt.localScale = Vector3.one * 0.001f;
            if (bg.HasValue && bg.Value.a > 0)
            {
                var img = go.AddComponent<Image>();
                img.color = bg.Value;
                img.raycastTarget = false;
                // thin accent frame
                Box(rt, new Color(Accent.r, Accent.g, Accent.b, 0.5f), new Rect(0, 0, sizeMm.x, 2));
                Box(rt, new Color(Accent.r, Accent.g, Accent.b, 0.25f), new Rect(0, sizeMm.y - 2, sizeMm.x, 2));
            }
            return rt;
        }

        public static RectTransform Rect(RectTransform parent, string name, Rect r)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            Place(rt, r);
            return rt;
        }

        public static void Place(RectTransform rt, Rect r)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(r.x, -r.y);
            rt.sizeDelta = new Vector2(r.width, r.height);
            rt.localRotation = Quaternion.identity;
            rt.localScale = Vector3.one;
        }

        public static Text Label(RectTransform parent, string text, int size, Rect r, Color? color = null, TextAnchor anchor = TextAnchor.UpperLeft, FontStyle style = FontStyle.Normal)
        {
            var rt = Rect(parent, "Text", r);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.fontSize = size;
            t.text = text;
            t.color = color ?? Text;
            t.alignment = anchor;
            t.fontStyle = style;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.supportRichText = true;
            t.raycastTarget = false;
            t.lineSpacing = 1.05f;
            return t;
        }

        public static Image Box(RectTransform parent, Color color, Rect r)
        {
            var rt = Rect(parent, "Box", r);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public static VRButton Button(RectTransform parent, string label, Rect r, Action onClick, int fontSize = 22)
        {
            var rt = Rect(parent, "Button " + label, r);
            var img = rt.gameObject.AddComponent<Image>();
            img.raycastTarget = false;
            var btn = rt.gameObject.AddComponent<VRButton>();
            btn.Background = img;
            btn.Label = Label(rt, label, fontSize, new Rect(6, 0, r.width - 12, r.height), Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            btn.OnClick = onClick;
            var col = rt.gameObject.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(r.width, r.height, 12f);
            col.center = new Vector3(r.width * 0.5f, -r.height * 0.5f, -4f);
            btn.Refresh();
            return btn;
        }

        public static VRSlider Slider(RectTransform parent, Rect r, Action<float> onChange)
        {
            var rt = Rect(parent, "Slider", r);
            var s = rt.gameObject.AddComponent<VRSlider>();
            s.Track = Box(rt, new Color(1, 1, 1, 0.08f), new Rect(0, r.height * 0.35f, r.width, r.height * 0.3f));
            s.Handle = Box(rt, Accent, new Rect(0, 0, 10, r.height));
            s.OnChange = onChange;
            s.Width = r.width;
            var col = rt.gameObject.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(r.width + 20, r.height + 20, 12f);
            col.center = new Vector3(r.width * 0.5f, -r.height * 0.5f, -4f);
            return s;
        }

        /// <summary>Turns a panel to face the given viewer (keeps it upright).</summary>
        public static void Face(Transform panel, Vector3 viewer)
        {
            var d = panel.position - viewer; d.y = 0;
            if (d.sqrMagnitude > 1e-4f) panel.rotation = Quaternion.LookRotation(d.normalized, Vector3.up);
        }

        public static string ConfidenceText(Data.Confidence c) => c switch
        {
            Data.Confidence.High => "<color=#72ff9a>●●● High confidence</color>",
            Data.Confidence.Medium => "<color=#ffd166>●●○ Medium confidence</color>",
            _ => "<color=#ff8a70>●○○ Low confidence / interpretation</color>",
        };
    }

    public class VRButton : PointerTarget
    {
        public Image Background;
        public Text Label;
        public Action OnClick;
        public bool Interactable = true;
        public bool Selected;
        public Color Normal = new Color(0.1f, 0.3f, 0.4f, 0.95f), HoverColor = new Color(0.2f, 0.55f, 0.7f, 1f), SelectedColor = new Color(0.15f, 0.6f, 0.55f, 1f), Disabled = new Color(0.1f, 0.12f, 0.14f, 0.8f);
        bool hover; float flash;

        public void SetText(string s) { if (Label) Label.text = s; }
        public void Refresh()
        {
            if (!Background) return;
            var c = !Interactable ? Disabled : hover ? HoverColor : Selected ? SelectedColor : Normal;
            if (flash > 0) c = Color.Lerp(c, Color.white, flash);
            Background.color = c;
            if (Label) Label.color = Interactable ? UIKit.Text : UIKit.TextDim;
        }

        void Update()
        {
            if (flash > 0) { flash -= Time.deltaTime * 4f; Refresh(); }
        }

        public override void OnHoverEnter(Hand hand) { hover = true; Refresh(); if (Interactable) AudioHub.PlayUI("hover", 0.2f); }
        public override void OnHoverExit(Hand hand) { hover = false; Refresh(); }
        public override void OnPointerDown(Hand hand, RaycastHit hit)
        {
            if (!Interactable) { AudioHub.PlayUI("error", 0.25f); return; }
            flash = 1f; Refresh();
            AudioHub.PlayUI("click", 0.5f);
            hand.Haptic(0.3f, 0.04f);
            OnClick?.Invoke();
        }
    }

    public class VRSlider : PointerTarget
    {
        public Image Track, Handle;
        public Action<float> OnChange;
        public float Width;
        public float Value { get; private set; }
        public bool Dragging { get; private set; }

        public void SetValue(float v, bool notify = false)
        {
            Value = Mathf.Clamp01(v);
            if (Handle) Handle.rectTransform.anchoredPosition = new Vector2(Value * Width - 5, Handle.rectTransform.anchoredPosition.y);
            if (notify) OnChange?.Invoke(Value);
        }

        public override void OnPointerDown(Hand hand, RaycastHit hit) { Dragging = true; Drag(hand); hand.Haptic(0.2f, 0.03f); }
        public override void OnPointerHeld(Hand hand, RaycastHit hit) => Drag(hand);
        public override void OnPointerUp(Hand hand) { Dragging = false; }

        void Drag(Hand hand)
        {
            // intersect the aim ray with the panel plane so dragging works even off the collider
            var rt = (RectTransform)transform;
            var plane = new Plane(rt.forward, rt.position);
            var ray = hand.AimRay;
            if (!plane.Raycast(ray, out float d)) return;
            var local = rt.InverseTransformPoint(ray.GetPoint(d));
            float v = Mathf.Clamp01(local.x / Width);
            if (Mathf.Abs(v - Value) > 0.001f)
            {
                if (Mathf.FloorToInt(v * 60) != Mathf.FloorToInt(Value * 60)) hand.Haptic(0.05f, 0.01f);
                SetValue(v, true);
            }
        }
    }
}
