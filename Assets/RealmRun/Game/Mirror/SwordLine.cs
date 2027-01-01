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
            brush.Fill(dark, At(l, -1.6f), At(l + 2, -2.6f), At(l + 2, 2.6f), At(l, 1.6f)); // the end of the grip
            brush.Fill(Ui.Hex(0x39456f), At(l + 2, -1.5f), At(l + 24, -1.5f), At(l + 24, 1.5f), At(l + 2, 1.5f));
            brush.Fill(
                p => Color.Lerp(dark, steel, Mathf.InverseLerp(y - 7, y + 7, p.y)),
                At(l + 24, -7),
                At(l + 27, -5),
                At(l + 27, 5),
                At(l + 24, 7)
            ); // the guard
            // two sides, one in the light
            brush.Fill(
                p => Color.Lerp(steel, pale, Mathf.InverseLerp(l + 27, r, p.x)),
                At(l + 27, 0),
                At(l + 27, 2),
                At(r - 34, 1.6f),
                At(r, 0)
            );
            brush.Fill(
                p => Color.Lerp(dark, Ui.Hex(0x4d5c94), Mathf.InverseLerp(l + 27, r, p.x)),
                At(l + 27, 0),
                At(l + 27, -2),
                At(r - 34, -1.6f),
                At(r, 0)
            );
        }
    }
}
