using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace magus.editor
{
    /// <summary>
    /// Builds low-poly meshes in code for the arena: flat-shaded faces (each triangle its own
    /// vertices) with a color per face, which the toon shader reads as vertex color.
    /// </summary>
    public sealed class MeshKit
    {
        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<Vector3> _normals = new List<Vector3>();
        private readonly List<Color> _colors = new List<Color>();
        private readonly List<Vector2> _uvs = new List<Vector2>();
        private readonly List<int> _triangles = new List<int>();

        /// <summary>A flat triangle, turned so its front faces away from <paramref name="inside"/>.</summary>
        public void Tri(Vector3 a, Vector3 b, Vector3 c, Color color, Vector3 inside)
        {
            var normal = Vector3.Cross(b - a, c - a);
            if (Vector3.Dot(normal, (a + b + c) / 3f - inside) < 0f)
            {
                (b, c) = (c, b);
                normal = -normal;
            }
            normal.Normalize();
            int i = _vertices.Count;
            _vertices.Add(a); _vertices.Add(b); _vertices.Add(c);
            for (int k = 0; k < 3; k++)
            {
                _normals.Add(normal);
                _colors.Add(color);
            }
            _uvs.Add(new Vector2(a.x, a.z)); _uvs.Add(new Vector2(b.x, b.z)); _uvs.Add(new Vector2(c.x, c.z));
            _triangles.Add(i); _triangles.Add(i + 1); _triangles.Add(i + 2);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color, Vector3 inside)
        {
            Tri(a, b, c, color, inside);
            Tri(a, c, d, color, inside);
        }

        /// <summary>Light faces that look up, darker ones that look down: a painted feel under cel light.</summary>
        public static Color Shade(Color baseColor, Vector3 normal, System.Random rng, float jitter = 0.06f)
        {
            float up = Mathf.Clamp01(normal.y);
            float k = 0.92f + 0.16f * up + (float)(rng.NextDouble() * 2 - 1) * jitter;
            return new Color(baseColor.r * k, baseColor.g * k, baseColor.b * k, 1f);
        }

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name };
            if (_vertices.Count > 65000)
            {
                mesh.indexFormat = IndexFormat.UInt32;
            }
            mesh.SetVertices(_vertices);
            mesh.SetNormals(_normals);
            mesh.SetColors(_colors);
            mesh.SetUVs(0, _uvs);
            mesh.SetTriangles(_triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        // ---- Shapes ----

        /// <summary>An icosphere (one subdivision), each vertex pushed in or out by up to <paramref name="lumpiness"/>.</summary>
        public void Lump(Vector3 center, Vector3 scale, float lumpiness, Color color, System.Random rng, float flattenBottom = 0f)
        {
            var (verts, tris) = Icosphere(1);
            var moved = new Vector3[verts.Count];
            for (int i = 0; i < verts.Count; i++)
            {
                var v = verts[i] * (1f + (float)(rng.NextDouble() * 2 - 1) * lumpiness);
                if (v.y < -flattenBottom)
                {
                    v.y = -flattenBottom;
                }
                moved[i] = center + Vector3.Scale(v, scale);
            }
            for (int t = 0; t < tris.Count; t += 3)
            {
                var a = moved[tris[t]]; var b = moved[tris[t + 1]]; var c = moved[tris[t + 2]];
                var n = Vector3.Cross(b - a, c - a).normalized;
                if (Vector3.Dot(n, (a + b + c) / 3f - center) < 0f) n = -n;
                Tri(a, b, c, Shade(color, n, rng), center);
            }
        }

        /// <summary>A cone (or a cylinder when the top radius isn't zero), closed at both ends.</summary>
        public void Frustum(Vector3 bottom, float bottomRadius, float topRadius, float height, int sides, Color color, System.Random rng, float twist = 0f, float wobble = 0f)
        {
            var inside = bottom + Vector3.up * height * 0.4f;
            var lower = new Vector3[sides];
            var upper = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = (i + twist) / sides * Mathf.PI * 2f;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                float w = 1f + (float)(rng.NextDouble() * 2 - 1) * wobble;
                lower[i] = bottom + dir * bottomRadius * w;
                upper[i] = bottom + Vector3.up * height + dir * topRadius * w;
            }
            var top = bottom + Vector3.up * height;
            for (int i = 0; i < sides; i++)
            {
                int j = (i + 1) % sides;
                var side = Shade(color, Vector3.Cross(upper[i] - lower[i], lower[j] - lower[i]).normalized * -1f, rng);
                if (topRadius > 0.001f)
                {
                    Quad(lower[i], lower[j], upper[j], upper[i], side, inside);
                    Tri(upper[i], upper[j], top, Shade(color, Vector3.up, rng), top - Vector3.up);
                }
                else
                {
                    Tri(lower[i], lower[j], top, side, inside);
                }
                Tri(lower[i], lower[j], bottom, color * 0.8f, bottom + Vector3.up);
            }
        }

        /// <summary>A box with its bottom center at <paramref name="bottom"/>, turned by <paramref name="yaw"/> degrees.</summary>
        public void Box(Vector3 bottom, Vector3 size, float yaw, Color color, System.Random rng, float tilt = 0f)
        {
            var rot = Quaternion.Euler(tilt, yaw, 0f);
            var h = size * 0.5f;
            var center = bottom + rot * new Vector3(0f, h.y, 0f);
            Vector3 P(float x, float y, float z) => center + rot * Vector3.Scale(new Vector3(x, y, z), h);
            var c = new[]
            {
                P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), P(-1, -1, 1),
                P(-1, 1, -1), P(1, 1, -1), P(1, 1, 1), P(-1, 1, 1),
            };
            // Shaded by which way the face looks (from the box's center to the face's center).
            void Face(int a, int b, int d, int e) =>
                Quad(c[a], c[b], c[d], c[e], Shade(color, ((c[a] + c[d]) * 0.5f - center).normalized, rng), center);
            Face(4, 5, 6, 7); // top
            Face(0, 1, 2, 3); // bottom
            Face(0, 1, 5, 4);
            Face(1, 2, 6, 5);
            Face(2, 3, 7, 6);
            Face(3, 0, 4, 7);
        }

        public static (List<Vector3>, List<int>) Icosphere(int subdivisions)
        {
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var v = new List<Vector3>
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
            };
            for (int i = 0; i < v.Count; i++) v[i] = v[i].normalized;
            var f = new List<int>
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1,
            };
            for (int s = 0; s < subdivisions; s++)
            {
                var cache = new Dictionary<long, int>();
                int Mid(int a, int b)
                {
                    long key = a < b ? ((long)a << 32) + b : ((long)b << 32) + a;
                    if (cache.TryGetValue(key, out int m)) return m;
                    v.Add(((v[a] + v[b]) * 0.5f).normalized);
                    cache[key] = v.Count - 1;
                    return v.Count - 1;
                }
                var next = new List<int>();
                for (int i = 0; i < f.Count; i += 3)
                {
                    int a = f[i], b = f[i + 1], c = f[i + 2];
                    int ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                    next.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                f = next;
            }
            return (v, f);
        }
    }
}
