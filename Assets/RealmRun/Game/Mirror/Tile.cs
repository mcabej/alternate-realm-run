using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace RealmRun
{
    /// <summary>One thing to pick, as a picture on a plate. Until there is a picture of it, its name stands there.</summary>
    sealed class Tile
    {
        readonly Forged face;
        readonly Text name;
        readonly Graphic sign;

        /// <param name="picture">What to load, below Icons/Wardrobe.</param>
        /// <param name="named">The name stays under the picture as well.</param>
        /// <param name="sign">Stands for it instead of a picture.</param>
        public Tile(string name, Transform parent, string picture, bool named, Glyph sign, Color light, UnityAction click)
        {
            face = Ui.Plate(name, parent, Ui.Stone);
            face.Light = light;
            Ui.Pressable(face, click);
            var sprite = sign == null ? Resources.Load<Sprite>("Icons/Wardrobe/" + picture) : null;
            if (sprite != null)
            {
                var hole = Ui.Group("Hole", face.transform).Fill(4, 4, 4, 4);
                hole.gameObject.AddComponent<RectMask2D>();
                var shown = Ui.Picture("Picture", hole, Ui.White, sprite).Fill();
                var fit = shown.gameObject.AddComponent<AspectRatioFitter>(); // it fills the plate, whatever shape it has
                fit.aspectRatio = sprite.rect.width / sprite.rect.height;
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                if (!named)
                    return;
                var dusk = Ui.Picture("Dusk", hole, Ui.Hex(0x0b0f20, 0.95f), Skin.Fade).rectTransform;
                dusk.anchorMin = Vector2.zero;
                dusk.anchorMax = new Vector2(1, 0);
                dusk.pivot = new Vector2(0.5f, 0);
                dusk.sizeDelta = new Vector2(0, 52);
                this.name = Ui.Title("Name", face.transform, 19, Ui.White, TextAnchor.LowerCenter, name).Fill(3, 3, 3, 7);
            }
            else if (sign != null)
            {
                var r = (this.sign = Ui.Picture("Sign", face.transform, light, sign.Sprite)).rectTransform;
                r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.6f);
                r.sizeDelta = new Vector2(44, 44);
                this.name = Ui.Title("Name", face.transform, 18, Ui.White, TextAnchor.LowerCenter, name).Fill(3, 3, 3, 9);
            }
            else
                this.name = Ui.Title("Name", face.transform, 21, Ui.White, TextAnchor.MiddleCenter, name).Fill(5, 4, 5, 4);
        }

        public void Put(float x, float y, float w, float h) => face.Put(x, y, w, h);

        public void Mark(bool picked)
        {
            face.Bright = picked ? 1 : 0;
            face.color = picked ? Ui.Lit : Ui.Stone;
            if (name != null)
                name.color = picked ? Ui.White : Ui.Hex(0xc3cdec);
            if (sign != null)
                sign.canvasRenderer.SetAlpha(picked ? 1 : 0.8f);
        }
    }
}
