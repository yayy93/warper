using UnityEngine;
using Warper.Data;
using Warper.Rendering;

namespace Warper.World
{
    /// <summary>Procedural props: the present-day research camp, fossil slabs, rock outcrops and collectible items.</summary>
    public static class Props
    {
        static readonly Color Canvas = new Color(0.85f, 0.55f, 0.2f), Metal = new Color(0.55f, 0.58f, 0.6f), Dark = new Color(0.15f, 0.16f, 0.18f),
            Wood = new Color(0.45f, 0.33f, 0.22f), Panel = new Color(0.12f, 0.2f, 0.35f), White = new Color(0.9f, 0.9f, 0.88f);

        public static GameObject ResearchCamp(Transform parent, WarpSlot slot, Vector3 at, float yaw, System.Func<float, float, float> height)
        {
            var root = new GameObject("Research Camp").transform;
            root.SetParent(parent, false);
            root.position = at;
            root.rotation = Quaternion.Euler(0, yaw, 0);
            var kit = new MeshKit();
            float H(float x, float z) { var w = root.TransformPoint(new Vector3(x, 0, z)); return height(w.x, w.z) - at.y; }

            // field hut ("buildings disappear" when you warp)
            kit.Push(new Vector3(-7f, H(-7, 3), 3f), Quaternion.Euler(0, 15, 0));
            kit.Box(new Vector3(0, 1.3f, 0), new Vector3(4f, 2.6f, 3f), new Color(0.75f, 0.74f, 0.7f));
            kit.Box(new Vector3(0, 2.75f, 0), new Vector3(4.4f, 0.25f, 3.4f), new Color(0.35f, 0.38f, 0.42f));
            kit.Box(new Vector3(0, 1f, 1.51f), new Vector3(0.9f, 2f, 0.05f), Wood);
            kit.Box(new Vector3(1.2f, 1.6f, 1.51f), new Vector3(0.9f, 0.6f, 0.05f), new Color(0.3f, 0.5f, 0.6f));
            kit.Pop();
            // tent
            kit.Push(new Vector3(6f, H(6, 2), 2f), Quaternion.Euler(0, -20, 0));
            kit.DoubleQuad(new Vector3(-1.2f, 0, -1.6f), new Vector3(-1.2f, 0, 1.6f), new Vector3(0, 1.6f, 1.6f), new Vector3(0, 1.6f, -1.6f), Canvas, Canvas * 1.1f);
            kit.DoubleQuad(new Vector3(1.2f, 0, 1.6f), new Vector3(1.2f, 0, -1.6f), new Vector3(0, 1.6f, -1.6f), new Vector3(0, 1.6f, 1.6f), Canvas, Canvas * 1.1f);
            kit.Pop();
            // table with instruments
            kit.Push(new Vector3(3.2f, H(3.2f, -2.5f), -2.5f), Quaternion.Euler(0, 30, 0));
            kit.Box(new Vector3(0, 0.75f, 0), new Vector3(1.6f, 0.05f, 0.8f), Wood);
            for (int i = 0; i < 4; i++) kit.Box(new Vector3((i % 2 == 0 ? -0.7f : 0.7f), 0.37f, (i < 2 ? -0.32f : 0.32f)), new Vector3(0.05f, 0.75f, 0.05f), Metal);
            kit.Box(new Vector3(-0.35f, 0.9f, 0), new Vector3(0.45f, 0.25f, 0.3f), Dark);
            kit.Box(new Vector3(0.35f, 0.8f, -0.1f), new Vector3(0.35f, 0.02f, 0.25f), White);
            kit.Pop();
            // total station on a tripod
            kit.Push(new Vector3(-2.5f, H(-2.5f, -4f), -4f), Quaternion.identity);
            for (int i = 0; i < 3; i++) { float a = i / 3f * Mathf.PI * 2f; kit.Cylinder(new Vector3(Mathf.Cos(a) * 0.45f, 0, Mathf.Sin(a) * 0.45f), new Vector3(0, 1.35f, 0), 0.02f, 0.02f, new Color(0.8f, 0.6f, 0.2f), 4, false); }
            kit.Box(new Vector3(0, 1.5f, 0), new Vector3(0.2f, 0.28f, 0.18f), new Color(0.9f, 0.75f, 0.2f));
            kit.Pop();
            // crates & core-sample rack
            for (int i = 0; i < 4; i++) kit.Box(new Vector3(4.5f + (i % 2) * 0.7f, H(4.5f, -5) + 0.3f + (i / 2) * 0.6f, -5f), new Vector3(0.65f, 0.6f, 0.5f), new Color(0.3f, 0.4f, 0.25f));
            // solar panel & antenna mast
            kit.Push(new Vector3(-4.5f, H(-4.5f, 6f), 6f), Quaternion.identity);
            kit.Cylinder(Vector3.zero, new Vector3(0, 1f, 0), 0.04f, 0.04f, Metal, 4, false);
            kit.Box(new Vector3(0, 1.1f, 0), new Vector3(1.6f, 0.04f, 1f), Panel, Quaternion.Euler(30, 0, 0));
            kit.Cylinder(new Vector3(1.8f, 0, 0), new Vector3(1.8f, 6f, 0), 0.05f, 0.03f, Metal, 4, false);
            kit.Pop();
            // survey flags
            for (int i = 0; i < 6; i++)
            {
                float x = -1.5f + i * 1.8f, z = 7.5f + (i % 2) * 0.8f;
                kit.Cylinder(new Vector3(x, H(x, z), z), new Vector3(x, H(x, z) + 0.7f, z), 0.01f, 0.01f, Metal, 3, false);
                kit.DoubleQuad(new Vector3(x, H(x, z) + 0.7f, z), new Vector3(x + 0.18f, H(x, z) + 0.66f, z), new Vector3(x + 0.18f, H(x, z) + 0.56f, z), new Vector3(x, H(x, z) + 0.58f, z), new Color(1f, 0.35f, 0.1f), new Color(1f, 0.35f, 0.1f));
            }
            MeshKit.Spawn("Camp Mesh", kit.Build("Camp"), Materials.Get(MatKind.Prop, slot), root, true);
            return root.gameObject;
        }

        /// <summary>Visual for a scannable point of interest. Returns the root; caller adds Scannable.</summary>
        public static GameObject ScanVisual(ScanShape shape, Transform parent, WarpSlot slot, Vector3 at, float yaw, int seed)
        {
            var kit = new MeshKit();
            var r = new System.Random(seed);
            Vector3 size;
            switch (shape)
            {
                case ScanShape.TrackwaySlab:
                {
                    var stone = new Color(0.42f, 0.38f, 0.32f);
                    kit.Box(new Vector3(0, 0.08f, 0), new Vector3(1.6f, 0.16f, 2.4f), stone, Quaternion.Euler(4, 0, -3));
                    // Diplichnites-style trackway: two parallel rows of many small imprints
                    for (int i = 0; i < 14; i++)
                        for (int s = -1; s <= 1; s += 2)
                            kit.Ellipsoid(new Vector3(s * 0.38f + (i % 2) * 0.03f, 0.17f, -1.05f + i * 0.155f), new Vector3(0.035f, 0.012f, 0.05f), stone * 0.55f, 6, 3);
                    size = new Vector3(1.7f, 0.5f, 2.5f);
                    break;
                }
                case ScanShape.RockLayers:
                {
                    Color[] bands = { new Color(0.5f, 0.35f, 0.28f), new Color(0.6f, 0.55f, 0.45f), new Color(0.2f, 0.2f, 0.2f), new Color(0.55f, 0.5f, 0.4f), new Color(0.45f, 0.3f, 0.25f) };
                    for (int i = 0; i < 6; i++)
                        kit.Box(new Vector3(0, 0.25f + i * 0.42f, -i * 0.05f), new Vector3(3.2f - i * 0.2f, 0.42f, 1.2f), bands[i % bands.Length] * (0.9f + 0.2f * (float)r.NextDouble()));
                    size = new Vector3(3.3f, 2.8f, 1.4f);
                    break;
                }
                case ScanShape.QuarryWall:
                {
                    var rock = new Color(0.62f, 0.55f, 0.45f); var bone = new Color(0.4f, 0.3f, 0.22f);
                    kit.Box(new Vector3(0, 2f, 0), new Vector3(8f, 4f, 0.8f), rock, Quaternion.Euler(-20, 0, 0));
                    kit.Push(new Vector3(0, 2f, -0.45f), Quaternion.Euler(-20, 0, 0));
                    // articulated sauropod vertebrae, ribs and a femur in relief
                    for (int i = 0; i < 12; i++) kit.Ellipsoid(new Vector3(-3f + i * 0.45f, 0.4f + Mathf.Sin(i * 0.4f) * 0.3f, 0), new Vector3(0.18f, 0.2f, 0.1f), bone, 6, 4);
                    for (int i = 0; i < 6; i++) kit.Cylinder(new Vector3(-1.5f + i * 0.4f, 0.3f, 0), new Vector3(-1.3f + i * 0.4f, -0.9f, -0.05f), 0.04f, 0.03f, bone, 4, false);
                    kit.Cylinder(new Vector3(2f, -0.8f, 0), new Vector3(3.2f, 0.4f, 0), 0.12f, 0.1f, bone, 6, true);
                    kit.Pop();
                    size = new Vector3(8f, 4f, 1.6f);
                    break;
                }
                case ScanShape.Marker:
                {
                    kit.Cylinder(Vector3.zero, new Vector3(0, 1.1f, 0), 0.05f, 0.05f, Metal, 5, false);
                    kit.Box(new Vector3(0, 1.2f, 0), new Vector3(0.7f, 0.45f, 0.05f), new Color(0.3f, 0.25f, 0.15f), Quaternion.Euler(-15, 0, 0));
                    kit.Rock(new Vector3(0.6f, 0.15f, 0.3f), new Vector3(0.6f, 0.3f, 0.5f), new Color(0.5f, 0.45f, 0.4f), seed);
                    size = new Vector3(1.2f, 1.6f, 0.9f);
                    break;
                }
                case ScanShape.Concretion:
                {
                    var iron = new Color(0.55f, 0.35f, 0.2f);
                    kit.Rock(new Vector3(-0.2f, 0.1f, 0), new Vector3(0.35f, 0.18f, 0.25f), iron, seed, 0.15f);
                    kit.Box(new Vector3(0.25f, 0.06f, 0), new Vector3(0.36f, 0.08f, 0.26f), iron * 0.8f);
                    kit.Ellipsoid(new Vector3(0.25f, 0.105f, 0), new Vector3(0.12f, 0.01f, 0.07f), new Color(0.2f, 0.15f, 0.1f), 8, 3);
                    kit.Rock(new Vector3(0, 0.1f, 0.5f), new Vector3(1.3f, 0.3f, 0.8f), new Color(0.3f, 0.3f, 0.28f), seed + 1, 0.3f);
                    size = new Vector3(1.4f, 0.6f, 1.4f);
                    break;
                }
                case ScanShape.Limestone:
                {
                    var lime = new Color(0.78f, 0.74f, 0.62f);
                    kit.Rock(new Vector3(0, 0.6f, 0), new Vector3(2.4f, 1.2f, 1.6f), lime, seed, 0.2f);
                    for (int i = 0; i < 9; i++)
                    {
                        var p = new Vector3(((float)r.NextDouble() - 0.5f) * 1.8f, 0.5f + (float)r.NextDouble() * 0.6f, -0.72f);
                        kit.Ellipsoid(p, new Vector3(0.09f, 0.09f, 0.02f), lime * 0.7f, 8, 3);
                        kit.Ellipsoid(p + new Vector3(0, 0, -0.01f), new Vector3(0.05f, 0.05f, 0.015f), lime * 0.85f, 6, 3);
                    }
                    size = new Vector3(2.5f, 1.4f, 1.8f);
                    break;
                }
                case ScanShape.Striations:
                {
                    var rock = new Color(0.52f, 0.52f, 0.55f);
                    kit.Box(new Vector3(0, 0.1f, 0), new Vector3(3f, 0.2f, 2.2f), rock, Quaternion.Euler(0, 0, 2));
                    for (int i = 0; i < 10; i++) kit.Box(new Vector3(-1.2f + i * 0.26f, 0.205f, 0), new Vector3(0.03f, 0.02f, 2f), rock * 0.6f, Quaternion.Euler(0, 8, 0));
                    kit.Rock(new Vector3(1.9f, 0.4f, 0.4f), new Vector3(0.9f, 0.8f, 0.8f), new Color(0.6f, 0.4f, 0.35f), seed); // glacial erratic
                    size = new Vector3(3.2f, 1f, 2.4f);
                    break;
                }
                case ScanShape.Footprints:
                {
                    var ash = new Color(0.62f, 0.6f, 0.55f);
                    kit.Box(new Vector3(0, 0.03f, 0), new Vector3(1.2f, 0.06f, 3f), ash);
                    for (int i = 0; i < 6; i++) Footprint(kit, new Vector3((i % 2 == 0 ? -0.12f : 0.12f), 0.065f, -1.2f + i * 0.47f), ash * 0.6f);
                    size = new Vector3(1.3f, 0.4f, 3.1f);
                    break;
                }
                default:
                    kit.Rock(new Vector3(0, 0.3f, 0), new Vector3(1f, 0.6f, 1f), new Color(0.5f, 0.5f, 0.5f), seed);
                    size = new Vector3(1.1f, 0.8f, 1.1f);
                    break;
            }
            var go = MeshKit.Spawn("Scan " + shape, kit.Build(shape.ToString()), Materials.Get(MatKind.Prop, slot), parent, true);
            go.transform.position = at;
            go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = size;
            col.center = new Vector3(0, size.y * 0.5f, 0);
            return go;
        }

        /// <summary>A human-like footprint: heel, arch, ball, and big toe in line with the other toes.</summary>
        public static void Footprint(MeshKit kit, Vector3 at, Color col, float scale = 1f)
        {
            kit.Ellipsoid(at + new Vector3(0, 0, -0.07f) * scale, new Vector3(0.035f, 0.008f, 0.045f) * scale, col, 6, 3);
            kit.Ellipsoid(at + new Vector3(0.012f, 0, 0.02f) * scale, new Vector3(0.028f, 0.006f, 0.05f) * scale, col, 6, 3);
            kit.Ellipsoid(at + new Vector3(0, 0, 0.07f) * scale, new Vector3(0.042f, 0.008f, 0.03f) * scale, col, 6, 3);
            kit.Ellipsoid(at + new Vector3(-0.022f, 0, 0.11f) * scale, new Vector3(0.014f, 0.007f, 0.016f) * scale, col, 5, 3);
            for (int t = 0; t < 4; t++) kit.Ellipsoid(at + new Vector3(0.002f + t * 0.013f, 0, 0.105f - t * 0.007f) * scale, new Vector3(0.008f, 0.006f, 0.01f) * scale, col, 4, 2);
        }

        /// <summary>Collectible item mesh (~15-30 cm), origin at its centre.</summary>
        public static MeshKit ItemMesh(ItemDef def, int seed)
        {
            var kit = new MeshKit();
            var c = def.Color; var a = def.Accent;
            switch (def.Shape)
            {
                case ItemShape.LeafSlab:
                    kit.Box(Vector3.zero, new Vector3(0.24f, 0.04f, 0.18f), c);
                    for (int i = 0; i < 7; i++)
                    {
                        float z = -0.06f + i * 0.02f;
                        kit.Ellipsoid(new Vector3(-0.03f, 0.021f, z), new Vector3(0.028f, 0.003f, 0.009f), a, 5, 2);
                        kit.Ellipsoid(new Vector3(0.03f, 0.021f, z), new Vector3(0.028f, 0.003f, 0.009f), a, 5, 2);
                    }
                    kit.Box(new Vector3(0, 0.021f, 0), new Vector3(0.006f, 0.004f, 0.15f), a);
                    break;
                case ItemShape.WingSlab:
                    kit.Box(Vector3.zero, new Vector3(0.3f, 0.04f, 0.16f), c);
                    kit.Ellipsoid(new Vector3(0.02f, 0.021f, 0), new Vector3(0.12f, 0.003f, 0.035f), a, 10, 2);
                    for (int i = 0; i < 5; i++) kit.Box(new Vector3(0.02f, 0.024f, -0.025f + i * 0.0125f), new Vector3(0.22f, 0.002f, 0.002f), a * 0.6f);
                    break;
                case ItemShape.Bark:
                    kit.Paint = (p, col) => Mathf.Repeat(Mathf.Floor(p.x * 30f) + Mathf.Floor(p.z * 20f), 2f) < 1f ? col * 0.75f : col;
                    kit.Box(Vector3.zero, new Vector3(0.28f, 0.05f, 0.18f), c);
                    kit.Paint = null;
                    break;
                case ItemShape.Bone:
                    kit.Cylinder(new Vector3(-0.1f, 0, 0), new Vector3(0.1f, 0, 0), 0.025f, 0.025f, c, 6, false);
                    kit.Ellipsoid(new Vector3(-0.11f, 0, 0), new Vector3(0.04f, 0.035f, 0.045f), c, 6, 4);
                    kit.Ellipsoid(new Vector3(0.11f, 0, 0), new Vector3(0.04f, 0.035f, 0.045f), c, 6, 4);
                    break;
                case ItemShape.Tooth:
                    kit.Cone(new Vector3(0, -0.04f, 0), new Vector3(0.01f, 0.07f, 0), 0.025f, c, a, 7);
                    break;
                case ItemShape.EarBone:
                    kit.Ellipsoid(Vector3.zero, new Vector3(0.04f, 0.03f, 0.05f), c, 8, 6);
                    kit.Ellipsoid(new Vector3(0.015f, 0.01f, 0), new Vector3(0.025f, 0.02f, 0.035f), a, 6, 4);
                    break;
                case ItemShape.SedimentCore:
                {
                    Color[] bands = { c, a, c * 1.2f, a * 0.8f, new Color(0.85f, 0.85f, 0.8f), c * 0.9f };
                    for (int i = 0; i < 6; i++) kit.Cylinder(new Vector3(0, -0.15f + i * 0.05f, 0), new Vector3(0, -0.1f + i * 0.05f, 0), 0.035f, 0.035f, bands[i], 8, true);
                    break;
                }
                case ItemShape.Cone:
                    kit.Ellipsoid(Vector3.zero, new Vector3(0.07f, 0.08f, 0.07f), c, 8, 6);
                    for (int i = 0; i < 12; i++) { float an = i * 2.4f; kit.Ellipsoid(new Vector3(Mathf.Cos(an) * 0.06f, -0.06f + i * 0.011f, Mathf.Sin(an) * 0.06f), Vector3.one * 0.015f, a, 4, 3); }
                    break;
                case ItemShape.Shells:
                    for (int i = 0; i < 6; i++) kit.Ellipsoid(new Vector3((i % 3 - 1) * 0.05f, 0, (i / 3 - 0.5f) * 0.05f), new Vector3(0.022f, 0.008f, 0.022f), i % 2 == 0 ? c : a, 8, 3);
                    kit.Box(new Vector3(0, -0.012f, 0), new Vector3(0.2f, 0.015f, 0.14f), c * 0.9f);
                    break;
                case ItemShape.Ash:
                    kit.Rock(Vector3.zero, new Vector3(0.18f, 0.1f, 0.14f), c, seed, 0.2f);
                    break;
                case ItemShape.Concretion:
                    kit.Ellipsoid(Vector3.zero, new Vector3(0.1f, 0.04f, 0.07f), c, 10, 6);
                    kit.Ellipsoid(new Vector3(0, 0.035f, 0), new Vector3(0.06f, 0.008f, 0.04f), a, 8, 3);
                    break;
                case ItemShape.Pollen:
                    kit.Cylinder(new Vector3(0, -0.06f, 0), new Vector3(0, 0.06f, 0), 0.025f, 0.025f, new Color(0.75f, 0.85f, 0.9f), 8, true);
                    kit.Cylinder(new Vector3(0, 0.06f, 0), new Vector3(0, 0.08f, 0), 0.027f, 0.027f, a, 8, true);
                    kit.Cylinder(new Vector3(0, -0.055f, 0), new Vector3(0, 0.0f, 0), 0.02f, 0.02f, c, 8, true);
                    break;
                default:
                    kit.Rock(Vector3.zero, new Vector3(0.2f, 0.14f, 0.16f), c, seed, 0.25f);
                    break;
            }
            return kit;
        }
    }
}
