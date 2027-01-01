using System.Collections.Generic;
using UnityEngine;

namespace RealmRun
{
    /// <summary>The streak a blade leaves in the air. It is kept from the body it belongs to, so it moves along with him.</summary>
    sealed class Trail
    {
        struct Mark
        {
            public Vector3 In,
                Out;
            public float Age;
        }

        // steps between two marks, so the curve is round
        const float Lasts = 0.13f;
        const int Fine = 4;
        readonly List<Mark> marks = new List<Mark>();
        readonly List<Vector3> points = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<int> triangles = new List<int>();
        Mesh mesh;

        public void Clear() => marks.Clear();

        // 1 while it cuts, and then it dies down
        public float Fresh => marks.Count == 0 ? 0 : 1 - marks[marks.Count - 1].Age / Lasts;

        public void Add(Vector3 grip, Vector3 tip) => marks.Add(new Mark { In = grip, Out = tip });

        public void Draw(Vector3 home, Color color, float dt, ModelDrawer models)
        {
            if (marks.Count == 0)
                return;
            for (int i = 0; i < marks.Count; i++)
            {
                var m = marks[i];
                m.Age += dt;
                marks[i] = m;
            }
            marks.RemoveAll(m => m.Age > Lasts);
            if (marks.Count < 2 || models == null)
                return;
            points.Clear();
            uvs.Clear();
            triangles.Clear();
            Mark At(int i) => marks[Mathf.Clamp(i, 0, marks.Count - 1)];
            for (int i = 0; i < marks.Count - 1; i++)
            for (int n = 0; n < (i == marks.Count - 2 ? Fine + 1 : Fine); n++)
            {
                float t = n / (float)Fine,
                    old = Mathf.Clamp01(1 - Mathf.Lerp(At(i).Age, At(i + 1).Age, t) / Lasts);
                Vector3 grip = Curve(At(i - 1).In, At(i).In, At(i + 1).In, At(i + 2).In, t),
                    tip = Curve(At(i - 1).Out, At(i).Out, At(i + 1).Out, At(i + 2).Out, t);
                int k = points.Count;
                points.Add(home + Vector3.Lerp(grip, tip, 0.3f));
                points.Add(home + tip);
                uvs.Add(new Vector2(0, old));
                uvs.Add(new Vector2(1, old));
                if (k > 0)
                {
                    triangles.Add(k - 2);
                    triangles.Add(k - 1);
                    triangles.Add(k);
                    triangles.Add(k);
                    triangles.Add(k - 1);
                    triangles.Add(k + 1);
                }
            }
            if (mesh == null)
            {
                mesh = new Mesh { name = "Trail" };
                mesh.MarkDynamic();
                models.Keep(mesh);
            }
            mesh.Clear();
            mesh.SetVertices(points);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            models.Streak(mesh, color);
        }

        static Vector3 Curve(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) =>
            (b * 2 + (c - a) * t + (a * 2 - b * 5 + c * 4 - d) * (t * t) + (b * 3 - a - c * 3 + d) * (t * t * t)) * 0.5f;
    }
}
