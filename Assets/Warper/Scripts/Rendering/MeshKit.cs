using System;
using System.Collections.Generic;
using UnityEngine;

namespace Warper.Rendering
{
    /// <summary>
    /// Small procedural mesh builder. Everything in the experience (plants, creatures, props, the
    /// station) is generated from these primitives, so the project needs no imported art.
    /// Vertex colour alpha doubles as a wind-sway weight for plants.
    /// </summary>
    public class MeshKit
    {
        public readonly List<Vector3> V = new List<Vector3>();
        public readonly List<Vector3> N = new List<Vector3>();
        public readonly List<Color> C = new List<Color>();
        public readonly List<Vector2> UV = new List<Vector2>();
        public readonly List<int> T = new List<int>();
        public readonly List<int> Bone = new List<int>();

        public Matrix4x4 M = Matrix4x4.identity;
        public int CurrentBone;
        /// <summary>Optional painter: gets the vertex in world-of-mesh space and the base colour.</summary>
        public Func<Vector3, Color, Color> Paint;

        readonly Stack<Matrix4x4> stack = new Stack<Matrix4x4>();
        public void Push(Matrix4x4 m) { stack.Push(M); M = M * m; }
        public void Push(Vector3 pos, Quaternion rot, Vector3 scale) => Push(Matrix4x4.TRS(pos, rot, scale));
        public void Push(Vector3 pos, Quaternion rot) => Push(Matrix4x4.TRS(pos, rot, Vector3.one));
        public void Pop() { M = stack.Pop(); }

        public int VertexCount => V.Count;

        public int Add(Vector3 p, Vector3 n, Color c, Vector2 uv = default)
        {
            var wp = M.MultiplyPoint3x4(p);
            V.Add(wp);
            N.Add(M.MultiplyVector(n).normalized);
            C.Add(Paint != null ? Paint(wp, c) : c);
            UV.Add(uv);
            Bone.Add(CurrentBone);
            return V.Count - 1;
        }

        public void Tri(int a, int b, int c) { T.Add(a); T.Add(b); T.Add(c); }
        public void Quad(int a, int b, int c, int d) { Tri(a, b, c); Tri(a, c, d); }

        /// <summary>Flat-shaded triangle (own vertices).</summary>
        public void FlatTri(Vector3 a, Vector3 b, Vector3 c, Color col)
        {
            var n = Vector3.Cross(b - a, c - a).normalized;
            int i = Add(a, n, col); Add(b, n, col); Add(c, n, col);
            Tri(i, i + 1, i + 2);
        }

        public void DoubleQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color ca, Color cb)
        {
            var n = Vector3.Cross(b - a, d - a).normalized;
            int i = Add(a, n, ca, new Vector2(0, 0)); Add(b, n, ca, new Vector2(1, 0)); Add(c, n, cb, new Vector2(1, 1)); Add(d, n, cb, new Vector2(0, 1));
            Quad(i, i + 1, i + 2, i + 3);
            int j = Add(a, -n, ca); Add(b, -n, ca); Add(c, -n, cb); Add(d, -n, cb);
            Tri(j, j + 2, j + 1); Tri(j, j + 3, j + 2);
        }

        // ------------------------------------------------------------------ primitives

        public void Ellipsoid(Vector3 center, Vector3 radii, Color col, int seg = 10, int rings = 7, Quaternion? rot = null)
        {
            var r = rot ?? Quaternion.identity;
            int start = V.Count;
            for (int y = 0; y <= rings; y++)
            {
                float v = y / (float)rings;
                float phi = v * Mathf.PI;
                for (int x = 0; x <= seg; x++)
                {
                    float u = x / (float)seg;
                    float th = u * Mathf.PI * 2;
                    var unit = new Vector3(Mathf.Sin(phi) * Mathf.Cos(th), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(th));
                    var p = Vector3.Scale(unit, radii);
                    var n = new Vector3(unit.x / Mathf.Max(radii.x, 1e-4f), unit.y / Mathf.Max(radii.y, 1e-4f), unit.z / Mathf.Max(radii.z, 1e-4f)).normalized;
                    Add(center + r * p, r * n, col, new Vector2(u, v));
                }
            }
            for (int y = 0; y < rings; y++)
                for (int x = 0; x < seg; x++)
                {
                    int a = start + y * (seg + 1) + x, b = a + 1, c = a + seg + 1, d = c + 1;
                    Tri(a, b, d); Tri(a, d, c);
                }
        }

        /// <summary>Tapered tube through points, oriented using a stable frame. Caps both ends.</summary>
        public void Tube(IList<Vector3> pts, IList<float> radii, Color colA, Color colB, int sides = 8, bool caps = true, Vector3? upHint = null)
        {
            int n = pts.Count;
            if (n < 2) return;
            int start = V.Count;
            Vector3 up = upHint ?? Vector3.up;
            for (int i = 0; i < n; i++)
            {
                Vector3 dir = i == 0 ? pts[1] - pts[0] : i == n - 1 ? pts[n - 1] - pts[n - 2] : pts[i + 1] - pts[i - 1];
                dir.Normalize();
                Vector3 side = Vector3.Cross(dir, up);
                if (side.sqrMagnitude < 1e-4f) side = Vector3.Cross(dir, Vector3.right);
                side.Normalize();
                Vector3 up2 = Vector3.Cross(side, dir);
                float t = i / (float)(n - 1);
                var col = Color.Lerp(colA, colB, t);
                for (int s = 0; s <= sides; s++)
                {
                    float a = s / (float)sides * Mathf.PI * 2;
                    var off = side * Mathf.Cos(a) + up2 * Mathf.Sin(a);
                    Add(pts[i] + off * radii[i], off, col, new Vector2(s / (float)sides, t));
                }
            }
            for (int i = 0; i < n - 1; i++)
                for (int s = 0; s < sides; s++)
                {
                    int a = start + i * (sides + 1) + s, b = a + 1, c = a + sides + 1, d = c + 1;
                    Tri(a, c, d); Tri(a, d, b);
                }
            if (caps)
            {
                Cap(pts[0], (pts[0] - pts[1]).normalized, start, sides, colA, false);
                Cap(pts[n - 1], (pts[n - 1] - pts[n - 2]).normalized, start + (n - 1) * (sides + 1), sides, colB, true);
            }
        }

        void Cap(Vector3 center, Vector3 normal, int ringStart, int sides, Color col, bool flip)
        {
            int c = Add(center, normal, col);
            int first = V.Count;
            for (int s = 0; s <= sides; s++)
            {
                // duplicate ring vertices with the cap normal (in local mesh space the ring is already transformed,
                // so read back and inverse-transform)
                var wp = V[ringStart + s];
                V.Add(wp); N.Add(M.MultiplyVector(normal).normalized); C.Add(C[ringStart + s]); UV.Add(Vector2.zero); Bone.Add(CurrentBone);
            }
            for (int s = 0; s < sides; s++)
            {
                if (flip) Tri(c, first + s, first + s + 1);
                else Tri(c, first + s + 1, first + s);
            }
        }

        public void Cylinder(Vector3 a, Vector3 b, float ra, float rb, Color col, int sides = 8, bool caps = true)
            => Tube(new[] { a, b }, new[] { ra, rb }, col, col, sides, caps);

        public void Cone(Vector3 baseCenter, Vector3 tip, float radius, Color colBase, Color colTip, int sides = 8)
        {
            var dir = (tip - baseCenter).normalized;
            var side = Vector3.Cross(dir, Mathf.Abs(dir.y) > 0.95f ? Vector3.right : Vector3.up).normalized;
            var up2 = Vector3.Cross(side, dir);
            int t = Add(tip, dir, colTip);
            int start = V.Count;
            for (int s = 0; s <= sides; s++)
            {
                float a = s / (float)sides * Mathf.PI * 2;
                var off = side * Mathf.Cos(a) + up2 * Mathf.Sin(a);
                Add(baseCenter + off * radius, (off + dir * 0.4f).normalized, colBase);
            }
            for (int s = 0; s < sides; s++) Tri(t, start + s + 1, start + s);
            int bc = Add(baseCenter, -dir, colBase);
            int bs = V.Count;
            for (int s = 0; s <= sides; s++)
            {
                float a = s / (float)sides * Mathf.PI * 2;
                Add(baseCenter + (side * Mathf.Cos(a) + up2 * Mathf.Sin(a)) * radius, -dir, colBase);
            }
            for (int s = 0; s < sides; s++) Tri(bc, bs + s, bs + s + 1);
        }

        public void Box(Vector3 center, Vector3 size, Color col, Quaternion? rot = null)
        {
            var r = rot ?? Quaternion.identity;
            var h = size * 0.5f;
            Vector3[] dirs = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            foreach (var d in dirs)
            {
                var u = Mathf.Abs(d.y) > 0.5f ? Vector3.right : Vector3.up;
                var w = Vector3.Cross(d, u);
                var c0 = Vector3.Scale(d, h);
                var uu = Vector3.Scale(u, h); var ww = Vector3.Scale(w, h);
                int i = Add(center + r * (c0 - uu - ww), r * d, col);
                Add(center + r * (c0 + uu - ww), r * d, col);
                Add(center + r * (c0 + uu + ww), r * d, col);
                Add(center + r * (c0 - uu + ww), r * d, col);
                Tri(i, i + 1, i + 2); Tri(i, i + 2, i + 3);
            }
        }

        /// <summary>Low-poly noisy rock (flat shaded icosphere).</summary>
        public void Rock(Vector3 center, Vector3 size, Color col, int seed, float roughness = 0.25f)
        {
            var ico = Icosphere(1);
            var rnd = new System.Random(seed);
            var offsets = new float[ico.verts.Count];
            for (int i = 0; i < offsets.Length; i++) offsets[i] = 1f + ((float)rnd.NextDouble() - 0.5f) * 2f * roughness;
            for (int i = 0; i < ico.tris.Count; i += 3)
            {
                Vector3 P(int k) { int idx = ico.tris[i + k]; return center + Vector3.Scale(ico.verts[idx] * offsets[idx], size * 0.5f); }
                var shade = 0.85f + 0.15f * (float)rnd.NextDouble();
                FlatTri(P(0), P(1), P(2), col * shade);
            }
        }

        static (List<Vector3> verts, List<int> tris) icoCache1;
        public static (List<Vector3> verts, List<int> tris) Icosphere(int subdiv)
        {
            if (subdiv == 1 && icoCache1.verts != null) return icoCache1;
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var v = new List<Vector3>
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1)
            };
            for (int i = 0; i < v.Count; i++) v[i] = v[i].normalized;
            var f = new List<int> { 0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                                    3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
            for (int s = 0; s < subdiv; s++)
            {
                var mid = new Dictionary<long, int>();
                int Mid(int a, int b)
                {
                    long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                    if (mid.TryGetValue(key, out int idx)) return idx;
                    v.Add(((v[a] + v[b]) * 0.5f).normalized);
                    return mid[key] = v.Count - 1;
                }
                var nf = new List<int>();
                for (int i = 0; i < f.Count; i += 3)
                {
                    int a = f[i], b = f[i + 1], c = f[i + 2];
                    int ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                    nf.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                f = nf;
            }
            var res = (v, f);
            if (subdiv == 1) icoCache1 = res;
            return res;
        }

        /// <summary>Fern-like frond: a curved spine with alternating leaflets. Double sided (use a Cull Off material).</summary>
        public void Frond(Vector3 origin, Vector3 dir, Vector3 up, float length, float width, int leaflets, Color stem, Color leaf, float droop = 0.4f, float sway = 1f)
        {
            dir.Normalize();
            var side = Vector3.Cross(up, dir).normalized;
            if (side.sqrMagnitude < 0.01f) side = Vector3.right;
            Vector3 Spine(float t)
            {
                var p = origin + dir * (length * t);
                p += Vector3.down * (droop * length * t * t);
                return p;
            }
            for (int i = 0; i < leaflets; i++)
            {
                float t0 = (i + 0.5f) / leaflets;
                var p = Spine(t0);
                var next = Spine(Mathf.Min(1, t0 + 0.05f));
                var fwd = (next - p).normalized;
                float w = width * Mathf.Sin(Mathf.PI * Mathf.Lerp(0.15f, 1f, 1 - t0) * 0.9f + 0.2f);
                float s = (i % 2 == 0) ? 1 : -1;
                var tip = p + side * s * w + fwd * w * 0.5f + Vector3.down * w * 0.15f;
                var baseA = p - fwd * (length / leaflets) * 0.45f;
                var baseB = p + fwd * (length / leaflets) * 0.45f;
                var c = Color.Lerp(leaf, leaf * 1.15f, t0);
                c.a = Mathf.Lerp(0.3f, 1f, t0) * sway;
                var n = Vector3.Cross(baseB - baseA, tip - baseA).normalized;
                int a = Add(baseA, n, c); int b = Add(baseB, n, c); int d = Add(tip, n, c);
                Tri(a, d, b);
                int a2 = Add(baseA, -n, c); int b2 = Add(baseB, -n, c); int d2 = Add(tip, -n, c);
                Tri(a2, b2, d2);
            }
            // spine
            var sp = new List<Vector3>(); var rr = new List<float>();
            for (int i = 0; i <= 4; i++) { sp.Add(Spine(i / 4f)); rr.Add(Mathf.Lerp(width * 0.06f, width * 0.015f, i / 4f)); }
            var sc = stem; sc.a = 0.5f * sway;
            Tube(sp, rr, sc, sc, 3, false);
        }

        /// <summary>A tuft of grass-like blades.</summary>
        public void Blades(Vector3 origin, int count, float height, float width, Color baseCol, Color tipCol, System.Random rnd, float spread = 0.5f)
        {
            for (int i = 0; i < count; i++)
            {
                float ang = (float)rnd.NextDouble() * Mathf.PI * 2;
                var lean = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * spread * (float)rnd.NextDouble();
                float h = height * (0.6f + 0.4f * (float)rnd.NextDouble());
                var side = new Vector3(-Mathf.Sin(ang), 0, Mathf.Cos(ang)) * width;
                var b0 = origin - side; var b1 = origin + side;
                var mid = origin + Vector3.up * h * 0.55f + lean * h * 0.3f;
                var tip = origin + Vector3.up * h + lean * h;
                var cb = baseCol; cb.a = 0;
                var cm = Color.Lerp(baseCol, tipCol, 0.5f); cm.a = 0.5f;
                var ct = tipCol; ct.a = 1;
                var n = Vector3.Cross(side, Vector3.up).normalized;
                int a = Add(b0, n, cb), b = Add(b1, n, cb), m0 = Add(mid - side * 0.6f, n, cm), m1 = Add(mid + side * 0.6f, n, cm), t = Add(tip, n, ct);
                Tri(a, m0, m1); Tri(a, m1, b); Tri(m0, t, m1);
            }
        }

        // ------------------------------------------------------------------ combine / build

        public void Append(MeshKit other, Matrix4x4 m, Color? tint = null)
        {
            int offset = V.Count;
            var nm = m;
            for (int i = 0; i < other.V.Count; i++)
            {
                V.Add(m.MultiplyPoint3x4(other.V[i]));
                N.Add(nm.MultiplyVector(other.N[i]).normalized);
                var c = other.C[i];
                if (tint.HasValue) { var a = c.a; c *= tint.Value; c.a = a; }
                C.Add(c);
                UV.Add(other.UV[i]);
                Bone.Add(other.Bone[i]);
            }
            for (int i = 0; i < other.T.Count; i++) T.Add(other.T[i] + offset);
        }

        public Mesh Build(string name = "Warper Mesh", bool recalcBounds = true)
        {
            var mesh = new Mesh { name = name };
            if (V.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(V);
            mesh.SetNormals(N);
            mesh.SetColors(C);
            mesh.SetUVs(0, UV);
            mesh.SetTriangles(T, 0, recalcBounds);
            return mesh;
        }

        public void Clear()
        {
            V.Clear(); N.Clear(); C.Clear(); UV.Clear(); T.Clear(); Bone.Clear();
            M = Matrix4x4.identity; stack.Clear();
        }

        public static GameObject Spawn(string name, Mesh mesh, Material mat, Transform parent, bool shadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = shadows;
            mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            return go;
        }
    }
}
