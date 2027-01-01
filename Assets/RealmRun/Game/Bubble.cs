using UnityEngine;
using UnityEngine.UI;

namespace RealmRun
{
    /// <summary>A line of words part of the way down the screen, on a plate that hugs it or straight on the hall. It lands with a small bump.</summary>
    sealed class Bubble
    {
        const float Bump = 0.14f; // seconds
        readonly RectTransform box;
        readonly Text words;
        readonly float down,
            padX,
            padY;
        string shown;
        int shownSize;
        float t;

        public Bubble(string name, Transform parent, float down, float padX, float padY, bool plate)
        {
            this.down = down;
            this.padX = padX;
            this.padY = padY;
            box = plate ? Ui.Plate(name, parent, Ui.Stone).rectTransform : Ui.Group(name, parent);
            words = (
                plate
                    ? Ui.Words("Text", box, 20, Ui.White, true, TextAnchor.MiddleCenter)
                    : Ui.Title("Text", box, 24, Ui.White, TextAnchor.MiddleCenter)
            ).Fill(padX, padY, padX, padY);
            box.gameObject.SetActive(false);
        }

        public void Show(string text, int size, float room, float dt)
        {
            bool on = !string.IsNullOrEmpty(text);
            if (box.gameObject.activeSelf != on)
                box.gameObject.SetActive(on);
            if (!on)
            {
                shown = null;
                return;
            }
            if (t < 1)
            {
                t = Mathf.Min(1, t + dt / Bump);
                box.localScale = Vector3.one * (1 + 0.18f * (1 - t) * (1 - t));
            }
            if (text == shown && size == shownSize)
                return;
            shown = text;
            shownSize = size;
            t = 0;
            words.fontSize = size;
            words.text = text;
            box.anchorMin = box.anchorMax = new Vector2(0.5f, 1 - down);
            box.pivot = new Vector2(0.5f, 0.5f);
            float w = Mathf.Min(room, Mathf.Ceil(words.preferredWidth) + 1 + padX * 2);
            box.sizeDelta = new Vector2(w, 10);
            box.sizeDelta = new Vector2(w, Mathf.Ceil(words.preferredHeight) + padY * 2);
        }

        public void Reset() => shown = null;
    }
}
