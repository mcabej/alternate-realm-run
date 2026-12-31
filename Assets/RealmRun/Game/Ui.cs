using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace RealmRun
{
    /// <summary>Short ways to make plain screens in code. Sizes are in points on a play area 390 points wide.</summary>
    static class Ui
    {
        public static readonly Color Ink = Hex(0xeef2ff), Soft = Hex(0xaab4d0), Paper = Hex(0x141829), Glass = Hex(0x141829, 0.9f), Line = Hex(0x46527a), Deep = Hex(0x2f5fe0), Red = Hex(0xe8392c), Gold = Hex(0xf2b705), White = Color.white, Clear = new Color(0, 0, 0, 0);
        static Font font; static Font Font => font != null ? font : font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        public static Color Hex(int hex, float alpha = 1) { var c = ShapeDrawer.ToColor(hex); c.a = alpha; return c; }

        public static RectTransform Group(string name, Transform parent)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(parent, false); r.gameObject.layer = parent.gameObject.layer; return r;
        }

        public static Image Block(string name, Transform parent, Color color) { var i = Group(name, parent).gameObject.AddComponent<Image>(); i.color = color; i.raycastTarget = false; return i; }

        public static Text Words(string name, Transform parent, int size, Color color, bool bold = false, TextAnchor align = TextAnchor.UpperLeft, string text = "")
        {
            var t = Group(name, parent).gameObject.AddComponent<Text>(); t.font = Font; t.fontSize = size; t.color = color; t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal; t.alignment = align; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.text = text; return t;
        }

        public static Heart Heart(string name, Transform parent, Color color) { var h = Group(name, parent).gameObject.AddComponent<Heart>(); h.color = color; h.raycastTarget = false; return h; }

        public static Arrow Arrow(string name, Transform parent, Color color) { var a = Group(name, parent).gameObject.AddComponent<Arrow>(); a.color = color; a.raycastTarget = false; return a; }

        /// <summary>Fills its parent, except for these margins.</summary>
        public static T Fill<T>(this T c, float left = 0, float top = 0, float right = 0, float bottom = 0) where T : Component
        {
            var r = (RectTransform)c.transform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(left, bottom); r.offsetMax = new Vector2(-right, -top); return c;
        }

        /// <summary>A fixed size, this far from the top left.</summary>
        public static T Put<T>(this T c, float x, float y, float w, float h) where T : Component
        {
            var r = (RectTransform)c.transform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1); r.anchoredPosition = new Vector2(x, -y); r.sizeDelta = new Vector2(w, h); return c;
        }

        /// <summary>As wide as its parent, this far from the top.</summary>
        public static T Row<T>(this T c, float y, float h, float left = 0, float right = 0) where T : Component
        {
            var r = (RectTransform)c.transform; r.anchorMin = new Vector2(0, 1); r.anchorMax = Vector2.one; r.pivot = new Vector2(0.5f, 1); r.offsetMin = new Vector2(left, -y - h); r.offsetMax = new Vector2(-right, -y); return c;
        }

        /// <summary>A bar that fills from the left. Set its part from 0 to 1.</summary>
        public static Image Track(string name, Transform parent, Color color, float y, float h)
        {
            var back = Block(name, parent, Hex(0x0a0c16, 0.6f)).Row(y, h); return Block("Fill", back.transform, color).Fill();
        }
        public static void SetPart(Image fill, double part) => fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01((float)part), 1);

        /// <summary>A border drawn inside its parent.</summary>
        public static Image[] Border(Transform parent, Color color, float w)
        {
            var sides = new Image[4]; for (int i = 0; i < 4; i++) sides[i] = Block("Edge", parent, color);
            Edge(sides[0], new Vector2(0, 1), Vector2.one, new Vector2(0, -w), Vector2.zero); Edge(sides[1], Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, w));
            Edge(sides[2], Vector2.zero, new Vector2(0, 1), Vector2.zero, new Vector2(w, 0)); Edge(sides[3], new Vector2(1, 0), Vector2.one, new Vector2(-w, 0), Vector2.zero);
            foreach (var s in sides) s.gameObject.AddComponent<LayoutElement>().ignoreLayout = true; return sides;
        }
        static void Edge(Image i, Vector2 min, Vector2 max, Vector2 low, Vector2 high) { var r = i.rectTransform; r.anchorMin = min; r.anchorMax = max; r.offsetMin = low; r.offsetMax = high; }

        public static VerticalLayoutGroup Stack(Component c, int padX, int top, int bottom, float gap)
        {
            var v = c.gameObject.AddComponent<VerticalLayoutGroup>(); v.padding = new RectOffset(padX, padX, top, bottom); v.spacing = gap; v.childControlWidth = v.childControlHeight = v.childForceExpandWidth = true; v.childForceExpandHeight = false; return v;
        }
        public static HorizontalLayoutGroup Columns(Component c, float gap)
        {
            var h = c.gameObject.AddComponent<HorizontalLayoutGroup>(); h.spacing = gap; h.childControlWidth = h.childControlHeight = h.childForceExpandWidth = h.childForceExpandHeight = true; return h;
        }
        public static void Tall(Component c, float height) { var e = c.gameObject.AddComponent<LayoutElement>(); e.minHeight = e.preferredHeight = height; e.flexibleWidth = 1; e.preferredWidth = 0; }

        public static Button Press(string name, Transform parent, string text, bool dark, int size, float height, UnityAction click)
        {
            var face = Block(name, parent, dark ? Deep : Paper); face.raycastTarget = true; Tall(face, height); if (!dark) Border(face.transform, Line, 2);
            Words("Text", face.transform, size, dark ? White : Ink, true, TextAnchor.MiddleCenter, text).Fill(6, 4, 6, 4);
            var b = face.gameObject.AddComponent<Button>(); b.targetGraphic = face; b.navigation = new Navigation { mode = Navigation.Mode.None }; b.onClick.AddListener(click); return b;
        }
    }

    /// <summary>A line of words with a plain background that hugs it, placed part of the way down the screen.</summary>
    sealed class Bubble
    {
        readonly Image back; readonly Text words; readonly float down, padX, padY; string shown; int shownSize;
        public Bubble(string name, Transform parent, float down, float padX, float padY, Color paper, Color ink)
        {
            this.down = down; this.padX = padX; this.padY = padY; back = Ui.Block(name, parent, paper); words = Ui.Words("Text", back.transform, 22, ink, true, TextAnchor.MiddleCenter).Fill(padX, padY, padX, padY); back.gameObject.SetActive(false);
        }

        public void Show(string text, int size, float room)
        {
            bool on = !string.IsNullOrEmpty(text); if (back.gameObject.activeSelf != on) back.gameObject.SetActive(on); if (!on || text == shown && size == shownSize) return;
            shown = text; shownSize = size; words.fontSize = size; words.text = text; var r = back.rectTransform; r.anchorMin = r.anchorMax = new Vector2(0.5f, 1 - down); r.pivot = new Vector2(0.5f, 1);
            float w = Mathf.Min(room, Mathf.Ceil(words.preferredWidth) + 1 + padX * 2); r.sizeDelta = new Vector2(w, 10); r.sizeDelta = new Vector2(w, Mathf.Ceil(words.preferredHeight) + padY * 2);
        }
        public void Reset() => shown = null;
    }
}
