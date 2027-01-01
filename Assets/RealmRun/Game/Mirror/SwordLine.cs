using UnityEngine;
using UnityEngine.UI;

namespace RealmRun
{
    /// <summary>His sword, lying flat under the signs: a grip, a guard and a long thin blade.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    sealed class SwordLine : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var box = rectTransform.rect;
            var brush = new Brush(mesh, this);
            float l = box.xMin,
                r = box.xMax,
                y = box.center.y;
            Vector2 At(float x, float up) => new Vector2(x, y + up);
            Color dark = Ui.Hex(0x232b4c),
                steel = Ui.Hex(0xaab8e2),
                pale = Ui.Hex(0xe6eeff);
            brush.Fill(steel, At(l, 0), At(l + 3, -4), At(l + 6, 0), At(l + 3, 4)); // the end of the grip
            brush.Fill(
                p => Color.Lerp(dark, Ui.Hex(0x56669c), Mathf.InverseLerp(y - 2, y + 2, p.y)),
                At(l + 5, -2),
                At(l + 30, -2),
                At(l + 30, 2),
                At(l + 5, 2)
            );
            brush.Fill(
                p => Color.Lerp(dark, pale, Mathf.InverseLerp(y - 9, y + 9, p.y)),
                At(l + 30, -9),
                At(l + 34, -7),
                At(l + 34, 7),
                At(l + 30, 9)
            ); // the guard
            // two sides, one in the light
            brush.Fill(
                p => Color.Lerp(steel, pale, Mathf.InverseLerp(l + 34, r, p.x)),
                At(l + 34, 0),
                At(l + 34, 3),
                At(r - 30, 2.4f),
                At(r, 0)
            );
            brush.Fill(
                p => Color.Lerp(dark, Ui.Hex(0x4d5c94), Mathf.InverseLerp(l + 34, r, p.x)),
                At(l + 34, 0),
                At(l + 34, -3),
                At(r - 30, -2.4f),
                At(r, 0)
            );
        }
    }
}
