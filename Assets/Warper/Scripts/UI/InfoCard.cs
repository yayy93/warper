using UnityEngine;
using UnityEngine.UI;
using Warper.Data;
using Warper.VR;

namespace Warper.UI
{
    /// <summary>A floating card with what the scanner knows - and how confident science is about it.</summary>
    public class InfoCard : MonoBehaviour
    {
        public static InfoCard Instance { get; private set; }
        RectTransform root;
        Text title, subtitle, body, confidence;
        float hideAt;
        Vector3 target;

        public static void Create()
        {
            var go = new GameObject("Info Card");
            Instance = go.AddComponent<InfoCard>();
            Instance.Build();
        }

        void Build()
        {
            root = UIKit.Panel(transform, "Card", new Vector2(520, 470), UIKit.PanelBg);
            title = UIKit.Label(root, "", 34, new Rect(22, 16, 480, 44), UIKit.Accent, TextAnchor.UpperLeft, FontStyle.Bold);
            subtitle = UIKit.Label(root, "", 19, new Rect(22, 60, 480, 52), UIKit.TextDim);
            body = UIKit.Label(root, "", 20, new Rect(22, 116, 480, 270));
            confidence = UIKit.Label(root, "", 17, new Rect(22, 390, 400, 70));
            UIKit.Button(root, "X", new Rect(462, 12, 44, 40), Hide, 24);
            gameObject.SetActive(false);
        }

        public static void ShowSpecies(SpeciesDef s, Vector3 at, bool firstTime)
        {
            string facts = string.Join("\n\n", s.Facts);
            Instance.Show(s.Name, $"<i>{s.Scientific}</i>  ·  {s.Pronunciation}\n{s.Group}  ·  {s.EraKey}",
                $"<b>Size:</b> {s.Size}   <b>Diet:</b> {s.Diet}\n\n{facts}", s.Confidence, s.ConfidenceNote, at, firstTime ? "NEW SPECIES LOGGED" : null);
        }

        public static void ShowItem(ItemDef item, Vector3 at)
            => Instance.Show(item.Name, $"{item.Kind} sample · added to your sample case", $"{item.Description}\n\n{item.Fact}", item.Confidence, "", at, "COLLECTED");

        public static void ShowScan(ScanInfo info, bool revealed, Vector3 at)
        {
            if (revealed) Instance.Show(info.RevealTitle, info.Subtitle, info.RevealBody, info.Confidence, info.ConfidenceNote, at, "IDENTIFIED");
            else Instance.Show(info.Title, info.Subtitle, info.Body, info.Confidence, info.ConfidenceNote, at, null);
        }

        public void Show(string t, string sub, string text, Confidence conf, string confNote, Vector3 at, string tag)
        {
            gameObject.SetActive(true);
            title.text = tag != null ? $"<size=16><color=#ffd166>{tag}</color></size>\n{t}" : t;
            title.rectTransform.sizeDelta = new Vector2(430, tag != null ? 60 : 44);
            subtitle.text = sub;
            body.text = text;
            confidence.text = UIKit.ConfidenceText(conf) + (string.IsNullOrEmpty(confNote) ? "" : "\n<size=15>" + confNote + "</size>");
            target = at;
            hideAt = Time.time + 35f;
            Place();
        }

        void Place()
        {
            var head = Rig.Instance.Head;
            var toTarget = target - head.position;
            var dir = toTarget; dir.y = 0;
            if (dir.sqrMagnitude < 0.01f) dir = head.forward;
            dir.Normalize();
            // halfway between gaze and target, ~1 m away, slightly to the right
            var fwd = head.forward; fwd.y = 0; fwd.Normalize();
            var d = (fwd + dir).normalized;
            transform.position = head.position + d * 1.05f + Vector3.Cross(Vector3.up, d) * 0.28f + Vector3.down * 0.05f;
            UIKit.Face(transform, head.position);
            if (VRInput.Desktop) { transform.position = head.position + head.forward * 0.9f + head.right * 0.25f; transform.rotation = head.rotation; }
        }

        public void Hide() => gameObject.SetActive(false);

        void Update()
        {
            if (Time.time > hideAt || VRInput.Right != null && VRInput.Right.SecondaryDown) Hide();
            var head = Rig.Instance.Head;
            if (Vector3.Distance(head.position, transform.position) > 3.5f) Place();
        }
    }
}
