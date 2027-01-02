using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RealmRun
{
    /// <summary>A row that goes on past the sides of the screen and is drawn along by a finger. What fits stands in the middle.</summary>
    sealed class SideRow : MonoBehaviour, IBeginDragHandler, IScrollHandler
    {
        const float Aside = 18, // points free at either end
            Glow = 16; // that what is in it may stick out above and below
        RectTransform content;
        ScrollRect scroll;
        float wide;
        bool going;
        float to;

        public static SideRow Make(string name, Transform parent)
        {
            var window = Ui.Block(name, parent, Ui.Clear);
            window.raycastTarget = true;
            var mask = window.gameObject.AddComponent<RectMask2D>();
            mask.padding = new Vector4(0, -Glow, 0, -Glow);
            mask.softness = new Vector2Int(14, 0);
            var row = window.gameObject.AddComponent<SideRow>();
            row.content = Ui.Group("Row", window.transform);
            row.content.anchorMin = Vector2.zero;
            row.content.anchorMax = row.content.pivot = new Vector2(0, 1);
            var s = row.scroll = window.gameObject.AddComponent<ScrollRect>();
            s.content = row.content;
            s.viewport = window.rectTransform;
            s.vertical = false;
            s.scrollSensitivity = 40;
            return row;
        }

        public RectTransform Box => (RectTransform)transform;

        /// <summary>What goes in it. It starts at the left end.</summary>
        public Transform Content => content;

        /// <summary>The size nearest to this one, and no larger, at which the last thing in sight is cut off by the side of the screen. Then you see that there is more.</summary>
        public static float Peeking(float size, float gap, float least, int many)
        {
            if (Aside * 2 + many * (size + gap) - gap <= Stage.Width)
                return size;
            for (float s = size; s >= least; s--)
            {
                float fit = (Stage.Width - Aside) / (s + gap) % 1;
                if (fit > 0.3f && fit < 0.8f)
                    return s;
            }
            return size;
        }

        /// <summary>Says how wide everything in it is together, and gives back where the first thing starts.</summary>
        public float Fit(float all)
        {
            wide = Mathf.Max(Stage.Width, all + Aside * 2);
            content.sizeDelta = new Vector2(wide, 0);
            content.anchoredPosition = new Vector2(Mathf.Clamp(content.anchoredPosition.x, Stage.Width - wide, 0), 0);
            return Mathf.Max(Aside, (wide - all) / 2);
        }

        /// <summary>Brings this stretch of it into sight, with a bit of what is next to it.</summary>
        public void Reach(float from, float until, bool glide)
        {
            const float More = 46;
            float now = going ? to : content.anchoredPosition.x;
            to = Mathf.Clamp(now, -from + More, Stage.Width - until - More);
            if (until - from + More * 2 > Stage.Width)
                to = Stage.Width / 2 - (from + until) / 2;
            to = Mathf.Clamp(to, Stage.Width - wide, 0);
            going = glide;
            if (glide)
                scroll.StopMovement();
            else
                content.anchoredPosition = new Vector2(to, 0);
        }

        public void OnBeginDrag(PointerEventData e) => going = false;

        public void OnScroll(PointerEventData e) => going = false;

        void OnDisable() => going = false;

        void Update()
        {
            if (!going)
                return;
            float x = Mathf.Lerp(content.anchoredPosition.x, to, 1 - Mathf.Exp(-Time.unscaledDeltaTime * 14));
            going = Mathf.Abs(x - to) > 0.3f;
            content.anchoredPosition = new Vector2(going ? x : to, 0);
        }
    }
}
