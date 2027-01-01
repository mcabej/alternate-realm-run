using UnityEngine;
using UnityEngine.UI;

namespace RealmRun
{
    /// <summary>An arrow drawn as a shape, because the font a browser gets has none. Way is l, r, u or d.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    sealed class Arrow : MaskableGraphic
    {
        const float Half = 9,
            Head = 6.5f,
            HeadHalf = 4.5f,
            ShaftHalf = 1.1f; // in points
        char way = 'r';
        public char Way
        {
            set
            {
                if (way == value)
                    return;
                way = value;
                SetVerticesDirty();
            }
        }

        /// <summary>Only the tip, larger, for turning to the next one.</summary>
        public bool Bare
        {
            set
            {
                bare = value;
                SetVerticesDirty();
            }
        }
        bool bare;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Vector2 middle = rectTransform.rect.center,
                along = way == 'l' ? Vector2.left
                : way == 'u' ? Vector2.up
                : way == 'd' ? Vector2.down
                : Vector2.right,
                across = new Vector2(-along.y, along.x);
            void Point(float a, float b) => mesh.AddVert(middle + along * a + across * b, color, Vector4.zero);
            if (bare)
            {
                const float Deep = 6,
                    High = 13,
                    Thick = 5;
                for (int s = -1; s < 2; s += 2)
                {
                    int n = mesh.currentVertCount;
                    Point(Deep, 0);
                    Point(Deep - Thick, 0);
                    Point(-Deep - Thick, s * High);
                    Point(-Deep, s * High);
                    mesh.AddTriangle(n, n + 1, n + 2);
                    mesh.AddTriangle(n, n + 2, n + 3);
                }
                return;
            }
            Point(-Half, -ShaftHalf);
            Point(-Half, ShaftHalf);
            Point(Half - Head, ShaftHalf);
            Point(Half - Head, -ShaftHalf);
            mesh.AddTriangle(0, 1, 2);
            mesh.AddTriangle(0, 2, 3);
            Point(Half - Head, HeadHalf);
            Point(Half, 0);
            Point(Half - Head, -HeadHalf);
            mesh.AddTriangle(4, 5, 6);
        }
    }
}
