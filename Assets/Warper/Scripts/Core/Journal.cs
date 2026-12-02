using System;
using System.Collections.Generic;
using UnityEngine;
using Warper.Data;

namespace Warper.Core
{
    /// <summary>
    /// The field journal: everything the player has discovered, the evidence gathered for each
    /// mystery, open leads and conclusions. Every action in the world reports here; clues match
    /// regardless of the order or route the player takes. Persisted locally (and optionally synced).
    /// </summary>
    public class Journal
    {
        [Serializable]
        public class Save
        {
            public string playerId = Guid.NewGuid().ToString("N").Substring(0, 12);
            public List<string> discoveries = new List<string>();   // "species:x", "item:x", "scan:x"
            public List<string> clues = new List<string>();
            public List<string> openLeads = new List<string>();
            public List<string> followedLeads = new List<string>();
            public List<string> knownMysteries = new List<string>();
            public List<string> conclusions = new List<string>();   // "mystery=hypothesis"
            public List<string> solved = new List<string>();
            public List<string> visited = new List<string>();       // "site:era"
            public List<string> completedExpeditions = new List<string>();
            public List<string> quizDone = new List<string>();
            public string trackedLead = "";
            public string scenario = "proxima";
        }

        public static Journal Instance { get; private set; } = new Journal();
        public Save Data { get; private set; } = new Save();
        const string Key = "warper.journal.v1";

        public event Action<Clue, Mystery> ClueFound;
        public event Action<string, string> Discovered;   // (title, detail)
        public event Action<Lead> LeadAdded;
        public event Action<Mystery, Hypothesis> Concluded;
        public event Action Changed;

        public static void Load()
        {
            Instance = new Journal();
            try
            {
                var json = PlayerPrefs.GetString(Key, "");
                if (!string.IsNullOrEmpty(json)) Instance.Data = JsonUtility.FromJson<Save>(json) ?? new Save();
            }
            catch (Exception e) { Debug.LogWarning("Warper: journal load failed, starting fresh. " + e.Message); }
        }

        public void Persist()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(Data));
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        public void Reset()
        {
            var id = Data.playerId;
            Data = new Save { playerId = id };
            Persist();
        }

        // ------------------------------------------------------------------ reporting

        public bool Has(string discovery) => Data.discoveries.Contains(discovery);

        public void ReportScan(string id, EraId era, string site, string title)
        {
            AddDiscovery("scan:" + id, title, "Scanned");
            Report(ClueSource.Scan, id, era, site);
        }

        public void ReportSpecies(SpeciesDef s, EraId era, string site)
        {
            AddDiscovery("species:" + s.Id, s.Name, s.Group);
            Report(ClueSource.Scan, s.Id, era, site);
        }

        public void ReportCollect(ItemDef item, EraId era, string site)
        {
            AddDiscovery("item:" + item.Id, item.Name, item.Kind.ToString());
            Report(ClueSource.Collect, item.Id, era, site);
        }

        public void ReportObserve(string species, Behavior b, EraId era, string site)
        {
            AddDiscovery($"behavior:{species}:{b}", $"{Catalog.GetSpecies(species)?.Name} - {Pretty(b)}", "Behaviour observed");
            Report(ClueSource.Observe, $"{species}:{b}", era, site);
        }

        public void ReportSim(string sim, EraId era, string site) => Report(ClueSource.Simulation, sim, era, site);
        public void ReportReach(string id, EraId era, string site) => Report(ClueSource.Reach, id, era, site);
        public void ReportAtmosphere(EraId era, string site) => Report(ClueSource.Atmosphere, Catalog.Era(era).Key, era, site);

        public void ReportVisit(string site, EraId era)
        {
            string key = $"{site}:{era}";
            if (!Data.visited.Contains(key)) Data.visited.Add(key);
            foreach (var m in Catalog.Mysteries)
                if (m.SiteId == site) Know(m);
            // following a lead = arriving where it points
            foreach (var id in Data.openLeads.ToArray())
            {
                var l = Catalog.Leads[id];
                if (l.SiteId == site && (!l.Era.HasValue || l.Era.Value == era) && !Data.followedLeads.Contains(id)) Data.followedLeads.Add(id);
            }
            Report(ClueSource.Visit, site, era, site);
            Persist();
        }

        /// <summary>Checks every mystery for clues matching this observation.</summary>
        public void Report(ClueSource src, string target, EraId era, string site)
        {
            bool any = false;
            foreach (var m in Catalog.Mysteries)
                foreach (var c in m.Clues)
                {
                    if (c.Source != src || Data.clues.Contains(c.Id)) continue;
                    if (c.Era.HasValue && c.Era.Value != era) continue;
                    if (c.Site != null && c.Site != site) continue;
                    if (!Matches(c.Target, target)) continue;
                    Data.clues.Add(c.Id);
                    Know(m);
                    foreach (var l in c.Leads) AddLead(l);
                    ClueFound?.Invoke(c, m);
                    any = true;
                }
            if (any) Persist();
        }

        static bool Matches(string pattern, string value)
        {
            if (pattern == value) return true;
            if (pattern.EndsWith(":*")) return value.StartsWith(pattern.Substring(0, pattern.Length - 1));
            return false;
        }

        void AddDiscovery(string key, string title, string detail)
        {
            if (Data.discoveries.Contains(key)) return;
            Data.discoveries.Add(key);
            Discovered?.Invoke(title, detail);
            Persist();
        }

        void Know(Mystery m)
        {
            if (Data.knownMysteries.Contains(m.Id)) return;
            Data.knownMysteries.Add(m.Id);
            foreach (var l in m.StartLeads) AddLead(l);
        }

        public void AddLead(string id)
        {
            if (!Catalog.Leads.ContainsKey(id) || Data.openLeads.Contains(id)) return;
            Data.openLeads.Add(id);
            LeadAdded?.Invoke(Catalog.Leads[id]);
        }

        public void Track(string leadId) { Data.trackedLead = leadId ?? ""; Persist(); }
        public Lead Tracked => !string.IsNullOrEmpty(Data.trackedLead) && Catalog.Leads.TryGetValue(Data.trackedLead, out var l) ? l : null;

        // ------------------------------------------------------------------ mysteries

        public bool Knows(Mystery m) => Data.knownMysteries.Contains(m.Id);
        public bool IsSolved(Mystery m) => Data.solved.Contains(m.Id);
        public int CluesFound(Mystery m) { int n = 0; foreach (var c in m.Clues) if (Data.clues.Contains(c.Id)) n++; return n; }
        public bool CanConclude(Mystery m) => CluesFound(m) >= m.CluesNeeded;
        public bool HasClue(string clueId) => Data.clues.Contains(clueId);

        /// <summary>Evidence balance for a hypothesis: +1 per supporting clue found, -1 per refuting clue.</summary>
        public int Support(Mystery m, Hypothesis h)
        {
            int s = 0;
            foreach (var c in m.Clues)
            {
                if (!Data.clues.Contains(c.Id)) continue;
                if (Array.IndexOf(c.Supports, h.Id) >= 0) s++;
                if (Array.IndexOf(c.Refutes, h.Id) >= 0) s--;
            }
            return s;
        }

        public bool Conclude(Mystery m, Hypothesis h)
        {
            Data.conclusions.RemoveAll(x => x.StartsWith(m.Id + "="));
            Data.conclusions.Add($"{m.Id}={h.Id}");
            if (h.Correct && !Data.solved.Contains(m.Id))
            {
                Data.solved.Add(m.Id);
                foreach (var e in Catalog.Expeditions)
                    if (e.MysteryId == m.Id && !Data.completedExpeditions.Contains(Catalog.Era(e.Era).Key))
                        Data.completedExpeditions.Add(Catalog.Era(e.Era).Key);
            }
            Concluded?.Invoke(m, h);
            Persist();
            return h.Correct;
        }

        public IEnumerable<Lead> SuggestedLeads()
        {
            // unfollowed leads first, newest first
            for (int i = Data.openLeads.Count - 1; i >= 0; i--)
                if (!Data.followedLeads.Contains(Data.openLeads[i])) yield return Catalog.Leads[Data.openLeads[i]];
        }

        public static string Pretty(Behavior b) => b switch
        {
            Behavior.HighBrowsing => "high browsing", Behavior.BipedalWalking => "walking upright",
            Behavior.Defensive => "defensive display", _ => b.ToString().ToLowerInvariant()
        };
    }
}
