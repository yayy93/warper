using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Warper.Audio;
using Warper.Core;
using Warper.Data;
using Warper.Guide;

namespace Warper.UI
{
    /// <summary>
    /// Field journal: mysteries, the evidence found so far (supporting or refuting each hypothesis),
    /// conclusions, and suggested leads. Players decide when they have enough evidence.
    /// Built into any 640x520 area; rebuilds itself whenever the journal changes.
    /// </summary>
    public class JournalView : MonoBehaviour
    {
        RectTransform area;
        readonly List<GameObject> dynamic = new List<GameObject>();
        string selected;
        string verdict = "";
        bool leadsPage;

        public static JournalView Build(RectTransform parent, Rect r)
        {
            var area = UIKit.Rect(parent, "Journal", r);
            var v = area.gameObject.AddComponent<JournalView>();
            v.area = area;
            Journal.Instance.Changed += v.Refresh;
            v.Refresh();
            return v;
        }

        void OnDestroy() { if (Journal.Instance != null) Journal.Instance.Changed -= Refresh; }
        void OnEnable() { if (area) Refresh(); }

        T Add<T>(T c) where T : Component { dynamic.Add(c.gameObject); return c; }

        public void Refresh()
        {
            if (area == null) return;
            foreach (var g in dynamic) if (g) Destroy(g);
            dynamic.Clear();
            var j = Journal.Instance;
            var known = Catalog.Mysteries.FindAll(m => j.Knows(m));

            Add(UIKit.Button(area, "MYSTERIES", new Rect(0, 0, 150, 34), () => { leadsPage = false; Refresh(); }, 16)).Selected = !leadsPage;
            Add(UIKit.Button(area, $"LEADS ({CountLeads()})", new Rect(156, 0, 150, 34), () => { leadsPage = true; Refresh(); }, 16)).Selected = leadsPage;
            Add(UIKit.Label(area, $"{j.Data.discoveries.Count} discoveries · {j.Data.solved.Count} solved", 15, new Rect(318, 8, 320, 24), UIKit.TextDim, TextAnchor.UpperRight));

            if (leadsPage) { BuildLeads(); return; }
            if (known.Count == 0)
            {
                Add(UIKit.Label(area, "No mysteries yet. Travel somewhere and look around - questions will find you.", 20, new Rect(0, 60, 620, 120), UIKit.TextDim));
                return;
            }
            if (selected == null || known.Find(m => m.Id == selected) == null) selected = known[0].Id;

            float y = 44;
            foreach (var m in known)
            {
                var mm = m;
                string mark = j.IsSolved(m) ? "<color=#72ff9a>SOLVED</color> " : j.CanConclude(m) ? "<color=#ffd166>!</color> " : "";
                var b = Add(UIKit.Button(area, mark + m.Title, new Rect(0, y, 190, 40), () => { selected = mm.Id; verdict = ""; Refresh(); }, 15));
                b.Selected = m.Id == selected;
                b.Label.alignment = TextAnchor.MiddleLeft;
                y += 44;
                if (y > 470) break;
            }
            Detail(Catalog.GetMystery(selected));
        }

        int CountLeads() { int n = 0; foreach (var _ in Journal.Instance.SuggestedLeads()) n++; return n; }

        void Detail(Mystery m)
        {
            var j = Journal.Instance;
            float x = 204, w = 436;
            int found = j.CluesFound(m);
            Add(UIKit.Label(area, m.Question, 21, new Rect(x, 44, w, 56), UIKit.Accent, TextAnchor.UpperLeft, FontStyle.Bold));
            Add(UIKit.Label(area, $"Evidence: {found}/{m.Clues.Count} found · {m.CluesNeeded} needed to conclude", 14, new Rect(x, 100, w, 20), UIKit.TextDim));

            // evidence list (what you learned)
            float y = 122;
            int shown = 0;
            foreach (var c in m.Clues)
            {
                if (!j.HasClue(c.Id)) continue;
                if (shown++ >= 4) { Add(UIKit.Label(area, "...", 14, new Rect(x, y, w, 18), UIKit.TextDim)); y += 18; break; }
                Add(UIKit.Label(area, "• " + c.Learned, 14, new Rect(x, y, w, 38)));
                y += 38;
            }
            if (found == 0) { Add(UIKit.Label(area, "No evidence yet. " + m.Hook, 15, new Rect(x, y, w, 60), UIKit.TextDim)); y += 60; }

            // hypotheses with evidence balance
            y = Mathf.Max(y + 4, 290);
            foreach (var h in m.Hypotheses)
            {
                var hh = h;
                int s = j.Support(m, h);
                var bar = s > 0 ? UIKit.Good : s < 0 ? UIKit.Bad : UIKit.TextDim;
                Add(UIKit.Box(area, new Color(1, 1, 1, 0.05f), new Rect(x, y, w, 40)));
                Add(UIKit.Box(area, bar, new Rect(x, y, 6, 40)));
                Add(UIKit.Label(area, $"{h.Text}  <size=13><color=#{ColorUtility.ToHtmlStringRGB(bar)}>({(s > 0 ? "+" : "")}{s})</color></size>", 14, new Rect(x + 12, y + 2, w - 110, 38)));
                var btn = Add(UIKit.Button(area, "Conclude", new Rect(x + w - 94, y + 4, 90, 32), () => Conclude(m, hh), 14));
                btn.Interactable = j.CanConclude(m);
                btn.Refresh();
                y += 44;
            }
            if (!string.IsNullOrEmpty(verdict)) Add(UIKit.Label(area, verdict, 14, new Rect(x, y + 2, w, 76), UIKit.Warn));
            else if (j.IsSolved(m)) Add(UIKit.Label(area, "Solved: " + m.Conclusion, 14, new Rect(x, y + 2, w, 60), UIKit.Good));
        }

        void Conclude(Mystery m, Hypothesis h)
        {
            bool ok = Journal.Instance.Conclude(m, h);
            verdict = (ok ? "Supported by your evidence. " : "The evidence doesn't back this up. ") + h.Verdict;
            AudioHub.PlayUI(ok ? "success" : "error", 0.5f);
            AIGuide.Say(ok ? h.Verdict : "Let's look at the evidence again. " + h.Verdict, true);
            Refresh();
        }

        void BuildLeads()
        {
            var j = Journal.Instance;
            float y = 46;
            int n = 0;
            foreach (var l in j.SuggestedLeads())
            {
                var ll = l;
                bool tracked = j.Data.trackedLead == l.Id;
                string where = l.SiteId == null ? "Chronos Station" : $"{Catalog.Site(l.SiteId)?.Name}{(l.Era.HasValue ? " · " + Catalog.Era(l.Era.Value).Period : "")}";
                Add(UIKit.Box(area, new Color(1, 1, 1, tracked ? 0.12f : 0.05f), new Rect(0, y, 640, 72)));
                Add(UIKit.Label(area, l.Text, 16, new Rect(10, y + 4, 510, 44)));
                Add(UIKit.Label(area, where, 13, new Rect(10, y + 50, 510, 20), UIKit.TextDim));
                Add(UIKit.Button(area, tracked ? "Tracking" : "Track", new Rect(530, y + 18, 100, 36), () => { j.Track(tracked ? null : ll.Id); Refresh(); }, 15)).Selected = tracked;
                y += 78;
                if (++n >= 5) break;
            }
            if (n == 0) Add(UIKit.Label(area, "No open leads. Explore, scan and collect to uncover new ones.", 18, new Rect(0, 60, 620, 60), UIKit.TextDim));
        }
    }

    /// <summary>End-of-expedition quiz (local questions, or the backend's when connected).</summary>
    public class QuizView : MonoBehaviour
    {
        RectTransform area;
        readonly List<GameObject> dynamic = new List<GameObject>();
        List<QuizQuestion> questions;
        string eraKey;
        int index, score;
        readonly List<Net.BackendClient.AnswerDto> answers = new List<Net.BackendClient.AnswerDto>();
        string feedback;

        public static QuizView Build(RectTransform parent, Rect r)
        {
            var area = UIKit.Rect(parent, "Quiz", r);
            var v = area.gameObject.AddComponent<QuizView>();
            v.area = area;
            v.ShowMenu();
            return v;
        }

        T Add<T>(T c) where T : Component { dynamic.Add(c.gameObject); return c; }
        void Clear() { foreach (var g in dynamic) if (g) Destroy(g); dynamic.Clear(); }

        public void ShowMenu()
        {
            Clear();
            Add(UIKit.Label(area, "Test what you learned. Quizzes unlock when you solve an expedition's mystery.", 17, new Rect(0, 0, 640, 50), UIKit.TextDim));
            float y = 56;
            foreach (var e in Catalog.Expeditions)
            {
                var key = Catalog.Era(e.Era).Key;
                if (!Catalog.Quizzes.ContainsKey(key)) continue;
                bool unlocked = Journal.Instance.Data.completedExpeditions.Contains(key);
                bool done = Journal.Instance.Data.quizDone.Contains(key);
                var b = Add(UIKit.Button(area, $"{e.Number}. {e.Title}{(done ? "  (done)" : unlocked ? "" : "  (locked)")}", new Rect(0, y, 460, 44), () => Start(key), 17));
                b.Interactable = unlocked; b.Refresh();
                y += 50;
            }
        }

        void Start(string key)
        {
            eraKey = key; index = 0; score = 0; answers.Clear(); feedback = null;
            questions = Catalog.Quizzes[key];
            Net.BackendClient.FetchQuiz(key, remote => { if (remote != null && remote.Count > 0 && index == 0 && feedback == null) { questions = remote; ShowQuestion(); } });
            ShowQuestion();
        }

        void ShowQuestion()
        {
            Clear();
            if (index >= questions.Count) { Finish(); return; }
            var q = questions[index];
            Add(UIKit.Label(area, $"Question {index + 1} of {questions.Count}", 15, new Rect(0, 0, 400, 22), UIKit.TextDim));
            Add(UIKit.Label(area, q.Prompt, 22, new Rect(0, 26, 640, 80), UIKit.Text, TextAnchor.UpperLeft, FontStyle.Bold));
            for (int i = 0; i < q.Choices.Length; i++)
            {
                int choice = i;
                var b = Add(UIKit.Button(area, q.Choices[i], new Rect(0, 110 + i * 54, 640, 48), () => Answer(q, choice), 18));
                if (feedback != null)
                {
                    b.Interactable = false;
                    if (i == q.Correct) { b.Disabled = new Color(0.1f, 0.45f, 0.25f, 0.9f); }
                    b.Refresh();
                }
            }
            if (feedback != null)
            {
                Add(UIKit.Label(area, feedback, 16, new Rect(0, 330, 520, 90), UIKit.Warn));
                Add(UIKit.Button(area, "Next", new Rect(530, 340, 110, 44), () => { index++; feedback = null; ShowQuestion(); }, 18));
            }
        }

        void Answer(QuizQuestion q, int choice)
        {
            bool ok = choice == q.Correct;
            if (ok) score++;
            answers.Add(new Net.BackendClient.AnswerDto { questionId = q.Id, choiceIndex = choice, correct = ok });
            AudioHub.PlayUI(ok ? "success" : "error", 0.4f);
            feedback = (ok ? "Correct! " : "Not quite. ") + q.Explanation;
            ShowQuestion();
        }

        void Finish()
        {
            Clear();
            if (!Journal.Instance.Data.quizDone.Contains(eraKey)) Journal.Instance.Data.quizDone.Add(eraKey);
            Journal.Instance.Persist();
            Net.BackendClient.SubmitQuiz(eraKey, score, questions.Count, answers);
            Add(UIKit.Label(area, $"Score: {score} / {questions.Count}", 34, new Rect(0, 40, 640, 60), UIKit.Accent, TextAnchor.UpperCenter, FontStyle.Bold));
            Add(UIKit.Label(area, score == questions.Count ? "Perfect - a true deep-time explorer." : "Revisit the eras to gather more evidence and try again.", 18, new Rect(0, 110, 640, 60), UIKit.Text, TextAnchor.UpperCenter));
            Add(UIKit.Button(area, "Back", new Rect(260, 190, 120, 44), ShowMenu, 18));
        }
    }
}
