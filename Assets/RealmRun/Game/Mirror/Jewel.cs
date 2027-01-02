using UnityEngine;
using UnityEngine.UI;

namespace RealmRun
{
    /// <summary>A colour to pick, as a cut stone in a steel setting. It has the same two corners off as every plate.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    sealed class Jewel : MaskableGraphic
    {
        static readonly Vector2 lamp = new Vector2(-0.45f, 0.89f);
        bool picked;

        /// <summary>The setting of the one you have is lit.</summary>
        public bool Picked
        {
            set
            {
                if (picked == value)
                    return;
                picked = value;
                SetVerticesDirty();
            }
        }

        static Vector2[] Cut(Vector2 middle, Vector2 half, float off) =>
            new[]
            {
                middle + new Vector2(-half.x + off, half.y),
                middle + new Vector2(half.x, half.y),
                middle + new Vector2(half.x, -half.y + off),
                middle + new Vector2(half.x - off, -half.y),
                middle + new Vector2(-half.x, -half.y),
                middle + new Vector2(-half.x, half.y - off),
            };

        static Color Lit(Color c, float by) =>
            by > 0 ? Color.Lerp(c, Color.white, by) : Color.Lerp(c, new Color(c.r * 0.12f, c.g * 0.12f, c.b * 0.2f, 1), -by);

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var box = rectTransform.rect;
            Vector2 middle = box.center,
                half = box.size / 2;
            float u = Mathf.Min(half.x, half.y) / 19; // all of it was made for a stone of 38 points
            var brush = new Brush(mesh, this);
            float off = 10 * u;
            if (picked)
                brush.Fill(Ui.Blade, Cut(middle, half + Vector2.one * 3.2f * u, off + 1.5f * u));
            brush.Fill(Ui.Hex(0x05070f), Cut(middle, half + Vector2.one * (picked ? 1 : 0) * u, off));
            if (!picked)
            {
                brush.Fill(
                    p => Color.Lerp(Ui.Hex(0x2a3256), Ui.Hex(0x8d9ac6), Mathf.InverseLerp(-half.y, half.y, p.y - middle.y)),
                    Cut(middle, half - Vector2.one * 0.8f * u, off)
                );
                brush.Fill(Ui.Hex(0x05070f), Cut(middle, half - Vector2.one * 2 * u, off - 0.5f * u));
            }
            Vector2[] edge = Cut(middle, half - Vector2.one * (picked ? 1 : 3) * u, off - u),
                table = Cut(middle, (half - Vector2.one * 3 * u) * 0.56f, off * 0.56f);
            for (int i = 0; i < edge.Length; i++)
            {
                int next = (i + 1) % edge.Length;
                Vector2 along = (edge[next] - edge[i]).normalized,
                    faces = new Vector2(-along.y, along.x);
                var c = Lit(color, Vector2.Dot(faces, lamp) * 0.42f);
                brush.Fill(c, edge[i], edge[next], table[next], table[i]);
            }
            float top = half.y * 0.56f;
            brush.Fill(p => Lit(color, Mathf.Lerp(-0.1f, 0.26f, Mathf.InverseLerp(-top, top, p.y - middle.y))), table);
        }
    }
}
