using System.Collections.Generic;
using UnityEngine;

namespace RealmRun
{
    /// <summary>The plain meshes: a block, a flat square and a shard.</summary>
    public sealed partial class ModelDrawer
    {
        // ---------- The plain meshes: a block, a flat square and a shard ----------
        Mesh Done(string name, List<Vector3> points, List<Vector3> normals, List<Vector2> uvs, List<int> triangles)
        {
            var m = new Mesh { name = name };
            m.SetVertices(points);
            m.SetNormals(normals);
            m.SetUVs(0, uvs);
            var white = new Color32[points.Count];
            for (int i = 0; i < white.Length; i++)
                white[i] = new Color32(255, 255, 255, 255);
            m.colors32 = white;
            m.SetTriangles(triangles, 0);
            m.RecalculateBounds();
            made.Add(m);
            return m;
        }

        Mesh MakeCube()
        {
            var p = new List<Vector3>();
            var ns = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();
            foreach (var n in new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back })
            {
                var u = new Vector3(n.y, n.z, n.x);
                var v = Vector3.Cross(n, u);
                int b = p.Count;
                foreach (var q in new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(1, 1), new Vector2(-1, 1) })
                {
                    p.Add((n + u * q.x + v * q.y) / 2);
                    ns.Add(n);
                    uv.Add((q + Vector2.one) / 2);
                }
                t.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
            }
            return Done("Block", p, ns, uv, t);
        }

        Mesh MakeCard()
        {
            const float half = 0.5f;
            return Done(
                "Card",
                new List<Vector3>
                {
                    new Vector3(-half, -half),
                    new Vector3(half, -half),
                    new Vector3(half, half),
                    new Vector3(-half, half),
                },
                new List<Vector3> { Vector3.back, Vector3.back, Vector3.back, Vector3.back },
                new List<Vector2> { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) },
                new List<int> { 0, 2, 1, 0, 3, 2 }
            );
        }

        Mesh MakeGem()
        {
            var p = new List<Vector3>();
            var ns = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();
            Vector3 top = Vector3.up * .9f,
                low = Vector3.down * .7f;
            var ring = new[] { Vector3.right, Vector3.forward, Vector3.left, Vector3.back };
            for (int i = 0; i < 4; i++)
                foreach (var end in new[] { top, low })
                {
                    Vector3 a = ring[i] * .4f,
                        b = ring[(i + 1) % 4] * .4f,
                        n = Vector3.Cross(b - a, end - a).normalized;
                    if (Vector3.Dot(n, a + b) < 0)
                        n = -n;
                    int k = p.Count;
                    p.Add(a);
                    p.Add(b);
                    p.Add(end);
                    for (int j = 0; j < 3; j++)
                    {
                        ns.Add(n);
                        uv.Add(new Vector2(0.996f, 0.996f));
                    }
                    t.AddRange(new[] { k, k + 1, k + 2 });
                }
            return Done("Gem", p, ns, uv, t);
        }
    }
}
