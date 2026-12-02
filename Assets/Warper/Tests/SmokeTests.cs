using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Warper.Core;
using Warper.Data;
using Warper.Geo;
using Warper.VR;

namespace Warper.Tests
{
    /// <summary>
    /// End-to-end smoke test: boots the experience in desktop mode, travels to every era layer of every
    /// site, performs an in-place Temporal Anchor warp, returns to the station, and saves a screenshot of
    /// each place to Screenshots/. Any error or exception logged fails the test.
    /// </summary>
    public class SmokeTests
    {
        [Test]
        public void PlateModelRoundTrip()
        {
            var model = PlateModel.Instance;
            Assert.Greater(model.Plates.Count, 5);
            Assert.AreEqual(3, model.Scenarios.Count);
            // today, Mazon Creek is on the North American plate at its modern position
            var plate = model.PlateAtModern(41.25, -88.2, out _);
            Assert.AreEqual("namerica", plate.Id);
            model.PaleoPosition(41.25, -88.2, 0, out double lat0, out double lon0);
            Assert.AreEqual(41.25, lat0, 0.01);
            // 300 Ma it sat near the equator (Pangaea's heart)
            model.PaleoPosition(41.25, -88.2, 300, out double lat, out _);
            Assert.Less(System.Math.Abs(lat), 25);
            // Unity quaternion conversion agrees with the double-precision rotation
            var q = plate.Absolute(150);
            var v = Vec3d.FromLatLon(41.25, -88.2);
            var a = q.Rotate(v).ToUnity();
            var b = q.ToUnity() * v.ToUnity();
            Assert.Less((a - b).magnitude, 1e-4f);
        }

        [Test]
        public void CatalogIsConsistent()
        {
            foreach (var site in Catalog.Sites)
                foreach (var layer in site.Layers)
                {
                    foreach (var c in layer.Creatures) Assert.IsNotNull(Catalog.GetSpecies(c.Species), c.Species);
                    foreach (var i in layer.Items) Assert.IsTrue(Catalog.Items.ContainsKey(i.Item), i.Item);
                    foreach (var s in layer.ScanPoints) Assert.IsTrue(Catalog.ScanInfos.ContainsKey(s.Id), s.Id);
                    foreach (var s in layer.Sims) Assert.IsTrue(Catalog.Sims.ContainsKey(s), s);
                }
            foreach (var m in Catalog.Mysteries)
            {
                Assert.IsTrue(m.Hypotheses.Exists(h => h.Correct), m.Id + " needs a correct hypothesis");
                Assert.GreaterOrEqual(m.Clues.Count, m.CluesNeeded, m.Id);
                foreach (var c in m.Clues)
                {
                    foreach (var l in c.Leads) Assert.IsTrue(Catalog.Leads.ContainsKey(l), l);
                    foreach (var h in c.Supports) Assert.IsTrue(m.Hypotheses.Exists(x => x.Id == h), $"{c.Id} supports unknown {h}");
                    foreach (var h in c.Refutes) Assert.IsTrue(m.Hypotheses.Exists(x => x.Id == h), $"{c.Id} refutes unknown {h}");
                }
                foreach (var l in m.StartLeads) Assert.IsTrue(Catalog.Leads.ContainsKey(l), l);
            }
        }

        [UnityTest]
        [Timeout(900000)]
        public IEnumerator VisitEveryEra()
        {
            PlayerPrefs.DeleteAll();
#if UNITY_EDITOR
            // render real shaders (not async-compile placeholders) in the screenshots
            UnityEditor.EditorSettings.asyncShaderCompilation = false;
#endif
            Time.timeScale = 3f;
            float t0 = Time.realtimeSinceStartup;
            while ((Director.Instance == null || Director.Instance.Station == null || Rig.Instance == null) && Time.realtimeSinceStartup - t0 < 20) yield return null;
            Assert.IsNotNull(Director.Instance, "Director did not start");
            yield return new WaitForSecondsRealtime(3f);
            Directory.CreateDirectory("Screenshots");
            Capture("00_station");

            // station interactions: move time, pick scenario, select a site
            var station = Director.Instance.Station;
            station.Globe.SetTime(300);
            yield return null;
            Capture("01_station_300Ma");
            station.Globe.SetTime(-250);
            yield return null;
            Capture("02_station_future");
            station.Expeditions.SelectSite("hadar");
            yield return new WaitForSecondsRealtime(1f);

            int n = 3;
            foreach (var site in Catalog.Sites)
            {
                bool first = true;
                foreach (var layer in site.Layers)
                {
                    if (first)
                    {
                        Director.Instance.TravelTo(site, layer.Era);
                        first = false;
                    }
                    else Director.Instance.WarpTo(layer.Era);
                    yield return null;
                    float start = Time.realtimeSinceStartup;
                    while ((Director.Instance.Busy || WorldState.Layer != layer) && Time.realtimeSinceStartup - start < 90) yield return null;
                    Assert.AreEqual(layer, WorldState.Layer, $"Failed to reach {site.Id} {layer.Era}");
                    yield return new WaitForSecondsRealtime(1.5f);
                    Capture($"{n++:00}_{site.Id}_{layer.Era}");
                    // look around: face the busiest direction for a second shot
                    Rig.Instance.Turn(150);
                    yield return null;
                    Capture($"{n++:00}_{site.Id}_{layer.Era}_b");
                    Rig.Instance.Turn(-150);
                }
            }
            Director.Instance.ReturnToStation();
            yield return null;
            float s2 = Time.realtimeSinceStartup;
            while (Director.Instance.Busy && Time.realtimeSinceStartup - s2 < 60) yield return null;
            Assert.IsTrue(WorldState.InStation);
            Time.timeScale = 1f;
        }

        static void Capture(string name)
        {
            var cam = Rig.Instance.Cam;
            var rt = new RenderTexture(1280, 720, 24);
            var prev = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine("Screenshots", name + ".png"), tex.EncodeToPNG());
            cam.targetTexture = prev;
            RenderTexture.active = null;
            Object.Destroy(rt); Object.Destroy(tex);
        }
    }
}
