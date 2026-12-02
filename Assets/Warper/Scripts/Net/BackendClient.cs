using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using Warper.Core;
using Warper.Data;

namespace Warper.Net
{
    /// <summary>
    /// Optional sync with the Spring Boot backend (see /Backend). The game is fully playable offline;
    /// when enabled it uploads progress, fetches quizzes and submits quiz results.
    /// On a Quest headset, set the URL to your PC's LAN IP (not localhost).
    /// </summary>
    public class BackendClient : MonoBehaviour
    {
        static BackendClient instance;
        public static string BaseUrl { get => PlayerPrefs.GetString("warper.backend.url", "http://localhost:8080"); set => PlayerPrefs.SetString("warper.backend.url", value); }
        public static bool Enabled { get => PlayerPrefs.GetInt("warper.backend.enabled", 0) == 1; set { PlayerPrefs.SetInt("warper.backend.enabled", value ? 1 : 0); Status = value ? "enabled" : "offline (disabled)"; } }
        public static string Status { get; private set; } = "offline (disabled)";

        [Serializable] public class AnswerDto { public string questionId; public int choiceIndex; public bool correct; }
        [Serializable] class QuizResultDto { public string playerId, eraId; public int score, total; public AnswerDto[] answers; }
        [Serializable] class ObjectiveDto { public string eraId, objectiveId; public int progress, target; public bool completed; }
        [Serializable] class ProgressDto { public string playerId; public string[] completedEras; public ObjectiveDto[] objectives; public string[] discoveries; public string updatedAt; }
        [Serializable] class QuestionDto { public string id, prompt, explanation; public string[] choices; public int correctIndex; }
        [Serializable] class QuizDto { public string eraId; public QuestionDto[] questions; }

        public static void Init()
        {
            if (instance != null) return;
            var go = new GameObject("Backend Client");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<BackendClient>();
            foreach (var a in Environment.GetCommandLineArgs())
                if (a.StartsWith("-backend=")) { BaseUrl = a.Substring(9); Enabled = true; }
            Status = Enabled ? "enabled" : "offline (disabled)";
        }

        public static void SyncProgress()
        {
            if (!Enabled || instance == null) return;
            var j = Journal.Instance.Data;
            var objectives = new List<ObjectiveDto>();
            foreach (var m in Catalog.Mysteries)
            {
                if (!Journal.Instance.Knows(m)) continue;
                objectives.Add(new ObjectiveDto { eraId = EraKeyFor(m), objectiveId = "mystery:" + m.Id, progress = Journal.Instance.CluesFound(m), target = m.CluesNeeded, completed = Journal.Instance.IsSolved(m) });
            }
            var dto = new ProgressDto { playerId = j.playerId, completedEras = j.completedExpeditions.ToArray(), objectives = objectives.ToArray(), discoveries = j.discoveries.ToArray(), updatedAt = DateTime.UtcNow.ToString("o") };
            instance.StartCoroutine(Send("PUT", $"/api/players/{j.playerId}/progress", JsonUtility.ToJson(dto), null));
        }

        static string EraKeyFor(Mystery m)
        {
            var ex = Catalog.Expeditions.Find(e => e.MysteryId == m.Id);
            return ex != null ? Catalog.Era(ex.Era).Key : "present";
        }

        public static void SubmitQuiz(string eraKey, int score, int total, List<AnswerDto> answers)
        {
            if (!Enabled || instance == null) return;
            var dto = new QuizResultDto { playerId = Journal.Instance.Data.playerId, eraId = eraKey, score = score, total = total, answers = answers.ToArray() };
            instance.StartCoroutine(Send("POST", "/api/quiz-results", JsonUtility.ToJson(dto), null));
        }

        public static void FetchQuiz(string eraKey, Action<List<QuizQuestion>> done)
        {
            if (!Enabled || instance == null) { done?.Invoke(null); return; }
            instance.StartCoroutine(Send("GET", "/api/quizzes/" + eraKey, null, text =>
            {
                if (text == null) { done?.Invoke(null); return; }
                try
                {
                    var q = JsonUtility.FromJson<QuizDto>(text);
                    var list = new List<QuizQuestion>();
                    foreach (var x in q.questions) list.Add(new QuizQuestion { Id = x.id, Prompt = x.prompt, Choices = x.choices, Correct = x.correctIndex, Explanation = x.explanation });
                    done?.Invoke(list);
                }
                catch (Exception e) { Debug.LogWarning("Warper backend: bad quiz payload " + e.Message); done?.Invoke(null); }
            }));
        }

        static IEnumerator Send(string method, string path, string body, Action<string> done)
        {
            using var req = new UnityWebRequest(BaseUrl.TrimEnd('/') + path, method);
            if (body != null)
            {
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
                req.SetRequestHeader("Content-Type", "application/json");
            }
            req.downloadHandler = new DownloadHandlerBuffer();
            req.timeout = 5;
            yield return req.SendWebRequest();
            if (req.result == UnityWebRequest.Result.Success)
            {
                Status = $"connected ({DateTime.Now:HH:mm})";
                done?.Invoke(req.downloadHandler.text);
            }
            else
            {
                Status = "unreachable - playing offline";
                done?.Invoke(null);
            }
        }
    }
}
