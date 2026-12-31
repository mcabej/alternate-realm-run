using UnityEngine;
using UnityEngine.UI;

namespace RealmRun
{
    /// <summary>One life, drawn as a shape.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    sealed class Heart : MaskableGraphic
    {
        const int Steps = 28;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear(); var box = rectTransform.rect; float size = Mathf.Min(box.width, box.height) / 33; Vector2 middle = box.center; mesh.AddVert(middle, color, Vector4.zero);
            for (int i = 0; i <= Steps; i++)
            {
                float t = i * Mathf.PI * 2 / Steps, s = Mathf.Sin(t); var p = new Vector2(16 * s * s * s, 13 * Mathf.Cos(t) - 5 * Mathf.Cos(2 * t) - 2 * Mathf.Cos(3 * t) - Mathf.Cos(4 * t) + 2.5f);
                mesh.AddVert(middle + p * size, color, Vector4.zero); if (i > 0) mesh.AddTriangle(0, i, i + 1);
            }
        }
    }
}
