using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace RealmRun
{
    /// <summary>Short ways to make plain screens in code. Sizes are in points on a play area 390 points wide.</summary>
    static class Ui
    {
        // The hall at dusk, lit by his blade. Blade is for what you do next and what you picked, gold for pay and guards, red for what hurts
        public static readonly Color Ink = Hex(0xeef2ff),
            Soft = Hex(0xb4bfdc),
            Paper = Hex(0x0d1122),
            Line = Hex(0x47537f),
            Stone = Hex(0x1e2542, 0.95f),
            Lit = Hex(0x2c3866, 0.97f),
            Blade = Hex(0x74e0ff),
            Red = Hex(0xf0463a),
            Gold = Hex(0xffc93c),
            White = Color.white,
            Clear = new Color(0, 0, 0, 0);
        static Font plain,
            strong,
            old;
        static Font Old => old != null ? old : old = Resources.Load<Font>("Fonts/NewRocker");
        static Font Plain => plain != null ? plain : plain = Resources.Load<Font>("Fonts/ChakraPetch-Medium");
        static Font Strong => strong != null ? strong : strong = Resources.Load<Font>("Fonts/ChakraPetch-Bold");

        public static Color Hex(int hex, float alpha = 1)
        {
            var c = ToUnity.Color(hex);
            c.a = alpha;
            return c;
        }

        public static void On(Component c, bool on)
        {
            if (c.gameObject.activeSelf != on)
                c.gameObject.SetActive(on);
        }

        public static RectTransform Group(string name, Transform parent)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.gameObject.layer = parent.gameObject.layer;
            return r;
        }

        public static Image Block(string name, Transform parent, Color color)
        {
            var i = Group(name, parent).gameObject.AddComponent<Image>();
            i.color = color;
            i.raycastTarget = false;
            return i;
        }

        static Forged Forge(string name, Transform parent, Forged.Shape shape, Color light)
        {
            var f = Group(name, parent).gameObject.AddComponent<Forged>();
            f.raycastTarget = false;
            f.Kind = shape;
            f.Light = light;
            return f;
        }

        /// <summary>A slab of the hall's stone in a steel frame, with a lit seam. It must be at least 24 points each way.</summary>
        public static Forged Plate(string name, Transform parent, Color stone)
        {
            var f = Forge(name, parent, Forged.Shape.Plate, Blade);
            f.color = stone;
            return f;
        }

        public static Forged Life(string name, Transform parent) => Forge(name, parent, Forged.Shape.Life, Red);

        /// <summary>A bar that leans like the ones over their heads. Set its Part.</summary>
        public static Forged Track(string name, Transform parent, Color light, int marks = 0)
        {
            var f = Forge(name, parent, Forged.Shape.Bar, light);
            f.Marks = marks;
            return f;
        }

        public static Image Picture(string name, Transform parent, Color color, Sprite sprite)
        {
            var i = Block(name, parent, color);
            i.sprite = sprite;
            return i;
        }

        public static Text Words(
            string name,
            Transform parent,
            int size,
            Color color,
            bool bold = false,
            TextAnchor align = TextAnchor.UpperLeft,
            string text = ""
        )
        {
            var t = Group(name, parent).gameObject.AddComponent<Text>();
            t.font = bold ? Strong : Plain;
            t.fontSize = size;
            t.color = color;
            t.supportRichText = false;
            t.alignment = align;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.text = text;
            return t;
        }

        /// <summary>For words that lie straight on the hall, whatever is behind them.</summary>
        public static Text Lift(this Text t)
        {
            var s = t.gameObject.AddComponent<Shadow>();
            s.effectColor = Hex(0x0d1122, 0.85f);
            s.effectDistance = new Vector2(1, -1.5f);
            return t;
        }

        /// <summary>The old letters, for names and numbers that should ring.</summary>
        public static Text Title(
            string name,
            Transform parent,
            int size,
            Color color,
            TextAnchor align = TextAnchor.UpperLeft,
            string text = ""
        )
        {
            var t = Words(name, parent, size, color, false, align, text);
            t.font = Old;
            t.gameObject.AddComponent<Etch>().Low = Hex(0x8fa3da);
            var edge = t.gameObject.AddComponent<Outline>();
            edge.effectColor = Hex(0x080a16, 0.85f);
            edge.effectDistance = Vector2.one * Mathf.Max(1, size * 0.028f);
            var s = t.gameObject.AddComponent<Shadow>();
            s.effectColor = Hex(0x080a16, 0.8f);
            s.effectDistance = new Vector2(0, -Mathf.Max(1.5f, size * 0.05f));
            return t;
        }

        /// <summary>Somebody's face in a frame, a little larger than the frame.</summary>
        public static Forged Portrait(string name, Transform parent, out Image face)
        {
            var frame = Plate(name, parent, Hex(0x39456f));
            var hole = Group("Hole", frame.transform).Fill(4, 4, 4, 4);
            hole.gameObject.AddComponent<RectMask2D>();
            (face = Picture("Face", hole, White, null)).Fill(-1, 0, -1, -2);
            return frame;
        }

        public static Sprite FaceOf(string whose) => Resources.Load<Sprite>($"Icons/{whose} face");

        public static Arrow Arrow(string name, Transform parent, Color color)
        {
            var a = Group(name, parent).gameObject.AddComponent<Arrow>();
            a.color = color;
            a.raycastTarget = false;
            return a;
        }

        /// <summary>Fills its parent, except for these margins.</summary>
        public static T Fill<T>(this T c, float left = 0, float top = 0, float right = 0, float bottom = 0)
            where T : Component
        {
            var r = (RectTransform)c.transform;
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(left, bottom);
            r.offsetMax = new Vector2(-right, -top);
            return c;
        }

        /// <summary>A fixed size, this far from the top left.</summary>
        public static T Put<T>(this T c, float x, float y, float w, float h)
            where T : Component
        {
            var r = (RectTransform)c.transform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
            r.anchoredPosition = new Vector2(x, -y);
            r.sizeDelta = new Vector2(w, h);
            return c;
        }

        /// <summary>As wide as its parent, this far from the top.</summary>
        public static T Row<T>(this T c, float y, float h, float left = 0, float right = 0)
            where T : Component
        {
            var r = (RectTransform)c.transform;
            r.anchorMin = new Vector2(0, 1);
            r.anchorMax = Vector2.one;
            r.pivot = new Vector2(0.5f, 1);
            r.offsetMin = new Vector2(left, -y - h);
            r.offsetMax = new Vector2(-right, -y);
            return c;
        }

        public static VerticalLayoutGroup Stack(Component c, int padX, int top, int bottom, float gap)
        {
            var v = c.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(padX, padX, top, bottom);
            v.spacing = gap;
            v.childControlWidth = v.childControlHeight = v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            return v;
        }

        public static HorizontalLayoutGroup Columns(Component c, float gap)
        {
            var h = c.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = gap;
            h.childControlWidth = h.childControlHeight = h.childForceExpandWidth = h.childForceExpandHeight = true;
            return h;
        }

        public static void Tall(Component c, float height)
        {
            var e = c.gameObject.AddComponent<LayoutElement>();
            e.minHeight = e.preferredHeight = height;
            e.flexibleWidth = 1;
            e.preferredWidth = 0;
        }

        /// <summary>A button. The main one on a page is cut from the gate itself, and there is only one.</summary>
        public static Button Press(string name, Transform parent, string text, bool main, int size, float height, UnityAction click)
        {
            var face = Plate(name, parent, main ? White : Stone);
            Tall(face, height);
            if (main)
            {
                face.Kind = Forged.Shape.Gate;
                face.Bright = 0.9f;
            }
            (
                main
                    ? Title("Text", face.transform, size, White, TextAnchor.MiddleCenter, text)
                    : Words("Text", face.transform, size, Ink, true, TextAnchor.MiddleCenter, text)
            ).Fill(8, 4, 8, 4);
            return Pressable(face, click);
        }

        /// <summary>Called for every button, before it does its work.</summary>
        public static Action Tapped;

        /// <summary>A button with nothing of its own to see: put what it shows in it.</summary>
        public static Button Bare(string name, Transform parent, UnityAction click) => Pressable(Block(name, parent, Clear), click);

        /// <summary>Makes a plate or a picture do something when it is tapped.</summary>
        public static Button Pressable(Graphic face, UnityAction click)
        {
            face.raycastTarget = true;
            face.gameObject.AddComponent<Squeeze>();
            var b = face.gameObject.AddComponent<Button>();
            b.targetGraphic = face;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            b.onClick.AddListener(() => Tapped?.Invoke());
            b.onClick.AddListener(click);
            return b;
        }

        /// <summary>One of a row to choose from. With a picture, the name goes under it.</summary>
        public static Pick Choice(string name, Transform parent, string text, int size, Color light, Sprite picture, UnityAction click)
        {
            var p = new Pick { Face = Plate(name, parent, Stone) };
            p.Face.Light = light;
            if (picture != null)
            {
                p.Picture = Picture("Picture", p.Face.transform, White, picture).Fill(7, 7, 7, 25);
                p.Picture.preserveAspect = true;
            }
            p.Name =
                picture != null
                    ? Words("Text", p.Face.transform, size, Ink, true, TextAnchor.LowerCenter, text).Fill(4, 4, 4, 9)
                    : Title("Text", p.Face.transform, size, White, TextAnchor.MiddleCenter, text).Fill(4, 4, 4, 4);
            Pressable(p.Face, click);
            return p;
        }
    }
}
