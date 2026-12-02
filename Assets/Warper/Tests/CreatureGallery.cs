using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Warper.Data;
using Warper.Life;
using Warper.Rendering;

namespace Warper.Tests
{
    /// <summary>Renders every species to Screenshots/Creatures/ for visual review. Run explicitly.</summary>
    public class CreatureGallery
    {
        [UnityTest, Explicit]
        public IEnumerator RenderAllSpecies()
        {
#if UNITY_EDITOR
            UnityEditor.EditorSettings.asyncShaderCompilation = false;
#endif
            yield return new WaitForSeconds(2f);
            Directory.CreateDirectory("Screenshots/Creatures");
            var root = new GameObject("Gallery").transform;
            root.position = new Vector3(0, 5000, 0);
            var camGo = new GameObject("GalleryCam");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.55f, 0.65f, 0.75f);
            cam.fieldOfView = 35;
            var floor = new MeshKit();
            floor.Box(Vector3.zero, new Vector3(60, 0.1f, 60), new Color(0.45f, 0.42f, 0.35f));
            MeshKit.Spawn("Floor", floor.Build(), Materials.Get(MatKind.Terrain), root, true).transform.localPosition = new Vector3(0, -0.05f, 0);
            Materials.SetAmbient(new Color(0.5f, 0.55f, 0.65f), new Color(0.3f, 0.27f, 0.22f));
            var rt = new RenderTexture(640, 400, 24);
            cam.targetTexture = rt;
            foreach (var sp in Catalog.Species.Values)
            {
                var rig = CreatureBuilder.Build(sp.Body, Materials.Get(MatKind.Creature), sp.Name, 1, true);
                rig.transform.SetParent(root, false);
                bool air = sp.Body.Kind == BodyKind.Insect || sp.Body.Kind == BodyKind.Flyer || sp.Body.Kind == BodyKind.Swimmer || sp.Body.Kind == BodyKind.Ammonite;
                rig.transform.localPosition = air ? Vector3.up * sp.Body.BodyLength : Vector3.zero;
                for (int i = 0; i < 20; i++) rig.Animate(0.05f, new CreatureRig.Pose { Speed = rig.StrideLength * 0.6f, MaxSpeed = sp.RunSpeed, Behavior = Behavior.Wandering });
                var b = rig.MeshBounds;
                float size = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                var center = rig.transform.TransformPoint(b.center);
                cam.transform.position = center + new Vector3(-0.9f, 0.35f, 0.55f).normalized * size * 1.9f;
                cam.transform.LookAt(center);
                yield return null;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(640, 400, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 640, 400), 0, 0);
                tex.Apply();
                File.WriteAllBytes($"Screenshots/Creatures/{sp.Id}.png", tex.EncodeToPNG());
                Object.Destroy(tex);
                Object.Destroy(rig.gameObject);
            }
            RenderTexture.active = null;
        }
    }
}
