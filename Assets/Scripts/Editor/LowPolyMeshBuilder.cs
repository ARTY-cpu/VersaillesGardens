using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Versailles.EditorTools
{
    /// <summary>
    /// Procedural low poly modelling helper used to author every mesh of the project.
    /// Every triangle gets its own vertices (flat shading = the low poly look) with:
    ///   - Vertex colour RGB = jittered albedo
    ///   - Vertex colour A   = per-face smoothness (see LowPoly/Flat)
    ///   - UV0.x             = per-face metallic (inferred automatically from palette or overridden via `metallic`)
    ///   - UV0.y             = baked vertex AO (ground contact / underside shading, controlled via `aoBias` and `groundAO`)
    /// </summary>
    public class LowPolyMeshBuilder
    {
        readonly List<Vector3> verts = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<Color> colors = new List<Color>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<int> tris = new List<int>();
        readonly System.Random rng;

        public float jitter = 0.035f;
        public Matrix4x4 M = Matrix4x4.identity;

        /// <summary>Optional metallic override (-1 = infer automatically from colour alpha & hue).</summary>
        public float metallicOverride = -1f;

        /// <summary>Multiplier for ambient occlusion on subsequently emitted faces (e.g. 0.72 inside recessed alcoves).</summary>
        public float aoBias = 1.0f;

        /// <summary>Apply gentle vertical ground-contact AO near y = 0 in mesh local space.</summary>
        public bool groundAO = true;

        /// <summary>Height in metres over which ground-contact AO fades back to 1.0.</summary>
        public float groundAOHeight = 0.85f;

        readonly float seedPhase;

        public LowPolyMeshBuilder(int seed = 1) { rng = new System.Random(seed); seedPhase = (seed % 97) * 0.37f; }

        public float Rand(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        public Color Jit(Color c)
        {
            float j = 1f + Rand(-jitter, jitter);
            return new Color(Mathf.Clamp01(c.r * j), Mathf.Clamp01(c.g * j), Mathf.Clamp01(c.b * j), c.a);
        }

        // Infer metallic reflectance cleanly from the existing Versailles palette when not explicitly set:
        // Tuned so gilded gold gleams warmly both outdoors and inside the Galerie des Glaces.
        float InferMetallic(Color c)
        {
            if (metallicOverride >= 0f) return Mathf.Clamp01(metallicOverride);
            // Gold / gilded bronze
            if (c.a >= 0.70f && c.a <= 0.82f && c.r > 0.7f && c.g > 0.5f && c.b < 0.45f) return 0.58f;
            // Patinated bronze
            if (c.a >= 0.50f && c.a <= 0.62f && c.r < 0.5f && c.g < 0.45f) return 0.52f;
            // Wrought iron
            if (c.a >= 0.40f && c.a <= 0.50f && c.r < 0.25f && c.g < 0.25f && c.b < 0.28f) return 0.68f;
            // Lead / dark slate metal
            if (c.a >= 0.28f && c.a <= 0.34f && c.b > c.r && c.r < 0.48f) return 0.24f;
            return 0f;
        }

        float ComputeVertexAO(Vector3 p, Vector3 n)
        {
            float ao = aoBias;
            // Subtle underside darkening gives eaves, cornices, arches and foliage instant sculptural volume
            if (n.y < -0.15f) ao *= Mathf.Lerp(1f, 0.78f, Mathf.Clamp01(-n.y));
            // Subtle ground contact darkening near y = 0 for vertical/standing structures (skip flat floor tiles at y=0 facing up)
            if (groundAO && n.y < 0.85f && p.y >= -0.05f && p.y < groundAOHeight)
            {
                float t = Mathf.Clamp01(p.y / Mathf.Max(groundAOHeight, 0.05f));
                ao *= Mathf.Lerp(0.76f, 1.0f, t * t);
            }
            return Mathf.Clamp(ao, 0.38f, 1.0f);
        }

        // ---------------------------------------------------------------- transform helpers

        public void SetTRS(Vector3 pos, Quaternion rot, Vector3 scale) => M = Matrix4x4.TRS(pos, rot, scale);
        public void SetTRS(Vector3 pos, Vector3 euler) => M = Matrix4x4.TRS(pos, Quaternion.Euler(euler), Vector3.one);
        public void ResetTRS() => M = Matrix4x4.identity;

        // ---------------------------------------------------------------- primitives

        void Raw(Vector3 a, Vector3 b, Vector3 c, Color col)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-14f) return;
            n.Normalize();
            float met = InferMetallic(col);
            int i = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c);
            normals.Add(n); normals.Add(n); normals.Add(n);
            colors.Add(col); colors.Add(col); colors.Add(col);
            uvs.Add(new Vector2(met, ComputeVertexAO(a, n)));
            uvs.Add(new Vector2(met, ComputeVertexAO(b, n)));
            uvs.Add(new Vector2(met, ComputeVertexAO(c, n)));
            tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
        }

        /// <summary>Triangle facing roughly along `outward` (local space). Winding is fixed automatically.</summary>
        public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 outward, Color col, bool jitterColor = true)
        {
            a = M.MultiplyPoint3x4(a); b = M.MultiplyPoint3x4(b); c = M.MultiplyPoint3x4(c);
            outward = M.MultiplyVector(outward);
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0) { var t = b; b = c; c = t; }
            Raw(a, b, c, jitterColor ? Jit(col) : col);
        }

        /// <summary>Quad (a,b,c,d in order around the edge) facing along `outward`. Same colour on both triangles.</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward, Color col)
        {
            var cc = Jit(col);
            Tri(a, b, c, outward, cc, false);
            Tri(a, c, d, outward, cc, false);
        }

        public void Box(Vector3 center, Vector3 size, Color col, bool bottom = false)
        {
            Vector3 h = size * 0.5f;
            Vector3 P(float x, float y, float z) => center + new Vector3(x * h.x, y * h.y, z * h.z);
            Quad(P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), Vector3.up, col);
            if (bottom) Quad(P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), P(-1, -1, 1), Vector3.down, col);
            Quad(P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), Vector3.forward, col);
            Quad(P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1), Vector3.back, col);
            Quad(P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1), Vector3.right, col);
            Quad(P(-1, -1, -1), P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), Vector3.left, col);
        }

        /// <summary>Box given by min/max corners.</summary>
        public void BoxMinMax(Vector3 min, Vector3 max, Color col, bool bottom = false) => Box((min + max) * 0.5f, max - min, col, bottom);

        /// <summary>Elliptic prism / frustum / cone standing on `baseCenter`. rTop = 0 gives a cone.</summary>
        public void Prism(Vector3 baseCenter, float rxBottom, float rzBottom, float rxTop, float rzTop, float height, int sides, Color col,
                          float angleOffsetDeg = 0f, bool capTop = true, bool capBottom = false, Color? topColor = null)
        {
            var bot = new Vector3[sides];
            var top = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = (angleOffsetDeg + 360f * i / sides) * Mathf.Deg2Rad;
                bot[i] = baseCenter + new Vector3(Mathf.Cos(a) * rxBottom, 0, Mathf.Sin(a) * rzBottom);
                top[i] = baseCenter + new Vector3(Mathf.Cos(a) * rxTop, height, Mathf.Sin(a) * rzTop);
            }
            Vector3 axisTop = baseCenter + Vector3.up * height;
            bool cone = rxTop < 1e-5f && rzTop < 1e-5f;
            for (int i = 0; i < sides; i++)
            {
                int j = (i + 1) % sides;
                Vector3 mid = (bot[i] + bot[j] + top[i] + top[j]) * 0.25f;
                Vector3 outward = mid - (baseCenter + Vector3.up * (mid.y - baseCenter.y));
                if (cone) Tri(bot[i], bot[j], axisTop, outward, col);
                else Quad(bot[i], bot[j], top[j], top[i], outward, col);
            }
            if (capTop && !cone)
            {
                var tc = Jit(topColor ?? col);
                for (int i = 0; i < sides; i++) Tri(axisTop, top[i], top[(i + 1) % sides], Vector3.up, tc, false);
            }
            if (capBottom)
            {
                var bc = Jit(col);
                for (int i = 0; i < sides; i++) Tri(baseCenter, bot[(i + 1) % sides], bot[i], Vector3.down, bc, false);
            }
        }

        public void Cylinder(Vector3 baseCenter, float r, float h, int sides, Color col, bool capTop = true) =>
            Prism(baseCenter, r, r, r, r, h, sides, col, 0, capTop);

        public void Cone(Vector3 baseCenter, float r, float h, int sides, Color col, float angle = 0) =>
            Prism(baseCenter, r, r, 0, 0, h, sides, col, angle, false);

        /// <summary>Extruded elliptic ring (basin rim): outer wall, inner wall and top.</summary>
        public void Ring(Vector3 baseCenter, float rxOut, float rzOut, float rxIn, float rzIn, float height, int sides, Color col,
                         bool innerWall = true, float bottomY = 0f, Color? topColor = null)
        {
            for (int i = 0; i < sides; i++)
            {
                float a0 = 2 * Mathf.PI * i / sides, a1 = 2 * Mathf.PI * (i + 1) / sides;
                Vector3 o0 = new Vector3(Mathf.Cos(a0) * rxOut, 0, Mathf.Sin(a0) * rzOut);
                Vector3 o1 = new Vector3(Mathf.Cos(a1) * rxOut, 0, Mathf.Sin(a1) * rzOut);
                Vector3 i0 = new Vector3(Mathf.Cos(a0) * rxIn, 0, Mathf.Sin(a0) * rzIn);
                Vector3 i1 = new Vector3(Mathf.Cos(a1) * rxIn, 0, Mathf.Sin(a1) * rzIn);
                Vector3 up = Vector3.up * height, low = Vector3.up * bottomY;
                Vector3 outDir = (o0 + o1) * 0.5f;
                Quad(baseCenter + o0 + low, baseCenter + o1 + low, baseCenter + o1 + up, baseCenter + o0 + up, outDir, col);
                if (innerWall) Quad(baseCenter + i0 + low, baseCenter + i1 + low, baseCenter + i1 + up, baseCenter + i0 + up, -outDir, col);
                Quad(baseCenter + o0 + up, baseCenter + o1 + up, baseCenter + i1 + up, baseCenter + i0 + up, Vector3.up, topColor ?? col);
            }
        }

        /// <summary>Flat elliptic disc (water surfaces, basin beds).</summary>
        public void Disc(Vector3 center, float rx, float rz, int sides, Color col, int rings = 2)
        {
            for (int r = 0; r < rings; r++)
            {
                float f0 = r / (float)rings, f1 = (r + 1) / (float)rings;
                for (int i = 0; i < sides; i++)
                {
                    float a0 = 2 * Mathf.PI * i / sides, a1 = 2 * Mathf.PI * (i + 1) / sides;
                    Vector3 p00 = center + new Vector3(Mathf.Cos(a0) * rx * f0, 0, Mathf.Sin(a0) * rz * f0);
                    Vector3 p01 = center + new Vector3(Mathf.Cos(a1) * rx * f0, 0, Mathf.Sin(a1) * rz * f0);
                    Vector3 p10 = center + new Vector3(Mathf.Cos(a0) * rx * f1, 0, Mathf.Sin(a0) * rz * f1);
                    Vector3 p11 = center + new Vector3(Mathf.Cos(a1) * rx * f1, 0, Mathf.Sin(a1) * rz * f1);
                    if (r == 0) Tri(center, p10, p11, Vector3.up, col);
                    else Quad(p00, p10, p11, p01, Vector3.up, col);
                }
            }
        }

        /// <summary>Flat grid of quads (each cell gets its own jittered colour), size x/z, top at y.</summary>
        public void Grid(Vector3 center, float sizeX, float sizeZ, int cellsX, int cellsZ, System.Func<int, int, Color> colorAt)
        {
            float cx = sizeX / cellsX, cz = sizeZ / cellsZ;
            Vector3 o = center - new Vector3(sizeX, 0, sizeZ) * 0.5f;
            for (int x = 0; x < cellsX; x++)
                for (int z = 0; z < cellsZ; z++)
                {
                    Vector3 a = o + new Vector3(x * cx, 0, z * cz);
                    Quad(a, a + new Vector3(0, 0, cz), a + new Vector3(cx, 0, cz), a + new Vector3(cx, 0, 0), Vector3.up, colorAt(x, z));
                }
        }

        /// <summary>Interior barrel vault along X (centerX, springY, centerZ, lengthX, halfSpanZ, riseY).</summary>
        public void BarrelVaultX(float x0, float x1, float springY, float centerZ, float halfSpanZ, float riseY, int segs, System.Func<int, Color> colorAt)
        {
            for (int i = 0; i < segs; i++)
            {
                float a0 = Mathf.PI * i / segs;
                float a1 = Mathf.PI * (i + 1) / segs;
                float z0 = centerZ - Mathf.Cos(a0) * halfSpanZ;
                float y0 = springY + Mathf.Sin(a0) * riseY;
                float z1 = centerZ - Mathf.Cos(a1) * halfSpanZ;
                float y1 = springY + Mathf.Sin(a1) * riseY;
                float midA = (a0 + a1) * 0.5f;
                Vector3 inward = new Vector3(0, -Mathf.Sin(midA), Mathf.Cos(midA));
                Quad(new Vector3(x0, y0, z0), new Vector3(x1, y0, z0), new Vector3(x1, y1, z1), new Vector3(x0, y1, z1), inward, colorAt(i));
            }
        }

        static readonly Vector3[] IcoV;
        static readonly int[] IcoF =
        {
            0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
            3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1
        };

        static LowPolyMeshBuilder()
        {
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            IcoV = new[]
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1)
            };
            for (int i = 0; i < IcoV.Length; i++) IcoV[i] = IcoV[i].normalized;
        }

        /// <summary>Low poly blob (icosahedron, optionally subdivided once) with per-vertex noise.</summary>
        public void Ico(Vector3 center, Vector3 radii, Color col, int subdivisions = 0, float noise = 0f)
        {
            var faces = new List<Vector3[]>();
            for (int f = 0; f < IcoF.Length; f += 3) faces.Add(new[] { IcoV[IcoF[f]], IcoV[IcoF[f + 1]], IcoV[IcoF[f + 2]] });
            for (int s = 0; s < subdivisions; s++)
            {
                var next = new List<Vector3[]>();
                foreach (var f in faces)
                {
                    Vector3 ab = ((f[0] + f[1]) * 0.5f).normalized, bc = ((f[1] + f[2]) * 0.5f).normalized, ca = ((f[2] + f[0]) * 0.5f).normalized;
                    next.Add(new[] { f[0], ab, ca }); next.Add(new[] { f[1], bc, ab }); next.Add(new[] { f[2], ca, bc }); next.Add(new[] { ab, bc, ca });
                }
                faces = next;
            }
            Vector3 Displace(Vector3 d)
            {
                float n = noise > 0 ? 1f + noise * Mathf.Sin(d.x * 12.9898f + d.y * 78.233f + d.z * 37.719f + seedPhase) : 1f;
                return center + Vector3.Scale(d, radii) * n;
            }
            foreach (var f in faces)
            {
                Vector3 a = Displace(f[0]), b = Displace(f[1]), c = Displace(f[2]);
                Tri(a, b, c, (a + b + c) / 3f - center, col);
            }
        }

        /// <summary>Thin limb/segment between two points (n-sided tapered prism).</summary>
        public void Limb(Vector3 from, Vector3 to, float r0, float r1, Color col, int sides = 5)
        {
            Vector3 dir = to - from;
            float len = dir.magnitude;
            if (len < 1e-4f) return;
            var saved = M;
            M = saved * Matrix4x4.TRS(from, Quaternion.FromToRotation(Vector3.up, dir / len), Vector3.one);
            Prism(Vector3.zero, r0, r0, r1, r1, len, sides, col, 0, true, true);
            M = saved;
        }

        // ---------------------------------------------------------------- output

        public int VertexCount => verts.Count;

        public Mesh ToMesh(string name)
        {
            var m = new Mesh { name = name };
            if (verts.Count > 65000) m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(verts);
            m.SetNormals(normals);
            m.SetColors(colors);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            return m;
        }
    }
}
