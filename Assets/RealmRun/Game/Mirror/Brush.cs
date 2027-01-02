using System;
using UnityEngine;
using UnityEngine.UI;

namespace RealmRun
{
    /// <summary>Lays flat shapes in the mesh of a screen, with an edge that is one dot soft. A bare mesh has steps along it.</summary>
    readonly struct Brush
    {
        readonly VertexHelper mesh;
        readonly float soft;

        public Brush(VertexHelper mesh, Graphic on)
        {
            this.mesh = mesh;
            soft = 1 / Mathf.Max(0.5f, on.canvas != null ? on.canvas.scaleFactor : 1);
        }

        /// <summary>The corners go round it either way, and it may not have a dent.</summary>
        public void Fill(Color color, params Vector2[] corners) => Fill(_ => color, corners);

        /// <summary>A colour for every corner, by how high and how far along it is.</summary>
        public void Fill(Func<Vector2, Color> color, params Vector2[] corners)
        {
            int n = corners.Length,
                first = mesh.currentVertCount;
            float area = 0;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = corners[i],
                    b = corners[(i + 1) % n];
                area += a.x * b.y - b.x * a.y;
            }
            float side = Mathf.Sign(area);
            for (int i = 0; i < n; i++)
            {
                Vector2 at = corners[i],
                    one = Out(corners[(i + n - 1) % n], at, side),
                    two = Out(at, corners[(i + 1) % n], side),
                    off = (one + two) / Mathf.Max(0.4f, 1 + Vector2.Dot(one, two)) * (soft / 2);
                var c = color(at);
                mesh.AddVert(at - off, c, Vector4.zero);
                c.a = 0;
                mesh.AddVert(at + off, c, Vector4.zero);
            }
            for (int i = 0; i < n; i++)
            {
                int a = first + i * 2,
                    b = first + (i + 1) % n * 2;
                if (i > 1)
                    mesh.AddTriangle(first, a - 2, a);
                mesh.AddTriangle(a, a + 1, b + 1);
                mesh.AddTriangle(a, b + 1, b);
            }
        }

        static Vector2 Out(Vector2 a, Vector2 b, float side)
        {
            var d = (b - a).normalized;
            return new Vector2(d.y, -d.x) * side;
        }
    }
}
