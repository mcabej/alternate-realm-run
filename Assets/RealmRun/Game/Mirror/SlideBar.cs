using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RealmRun
{
    /// <summary>
    /// A groove with a stone in it, for something that goes from one end to the other. It lights up from the middle to the stone, and the middle
    /// holds the stone a little. Drawn up or down it moves the list it is in, and not the stone.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    sealed class SlideBar
        : MaskableGraphic,
            IInitializePotentialDragHandler,
            IPointerDownHandler,
            IPointerUpHandler,
            IBeginDragHandler,
            IDragHandler,
            IEndDragHandler,
            IPointerClickHandler
    {
        const int Hold = 7; // this close to the middle is the middle
        const float Side = 12, // points from the end of the groove to the end of the bar
            Near = 30; // a finger that comes down this close to the stone takes it along from there
        static SlideBar held; // one at a time, or taking a step back would mix them up
        public Action<int> Moved;
        public Action LetGo;
        ScrollRect list;
        int value;
        float shown,
            off,
            grown;
        bool pressed;

        /// <summary>From -100 to 100.</summary>
        public int Value
        {
            get => value;
            set => this.value = value;
        }

        /// <summary>Puts the stone there without a glide.</summary>
        public void Settle()
        {
            shown = value;
            SetVerticesDirty();
        }

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = true;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            list = GetComponentInParent<ScrollRect>();
            Settle();
        }

        protected override void OnDisable()
        {
            Drop();
            pressed = false;
            base.OnDisable();
        }

        void Drop()
        {
            if (held != this)
                return;
            held = null;
            LetGo?.Invoke();
        }

        float Along(float value) => Mathf.Lerp(rectTransform.rect.xMin + Side, rectTransform.rect.xMax - Side, (value + 100) / 200);

        float At(PointerEventData e, Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screen, e.pressEventCamera, out var at);
            return at.x;
        }

        void Go(float x)
        {
            var box = rectTransform.rect;
            int to = Mathf.RoundToInt(Mathf.Lerp(-100, 100, Mathf.InverseLerp(box.xMin + Side, box.xMax - Side, x)));
            if (Mathf.Abs(to) <= Hold)
            {
                if (value != 0)
                    Ui.Tapped?.Invoke();
                to = 0;
            }
            if (to == value)
                return;
            value = to;
            Moved?.Invoke(to);
        }

        public void OnInitializePotentialDrag(PointerEventData e)
        {
            if (list != null)
                list.OnInitializePotentialDrag(e);
        }

        public void OnPointerDown(PointerEventData e) => pressed = true;

        public void OnPointerUp(PointerEventData e) => pressed = false;

        public void OnBeginDrag(PointerEventData e)
        {
            var way = e.position - e.pressPosition;
            bool mine = held == null && Mathf.Abs(way.x) >= Mathf.Abs(way.y);
            if (!mine)
            {
                pressed = false;
                if (list != null)
                {
                    e.pointerDrag = list.gameObject; // the rest of this stroke is for the list
                    list.OnBeginDrag(e);
                }
                return;
            }
            held = this;
            off = Along(value) - At(e, e.pressPosition);
            if (Mathf.Abs(off) > Near)
                off = 0;
            OnDrag(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (held == this)
                Go(At(e, e.position) + off);
        }

        public void OnEndDrag(PointerEventData e) => Drop();

        public void OnPointerClick(PointerEventData e)
        {
            if (e.dragging || held != null)
                return;
            Go(At(e, e.position));
            LetGo?.Invoke();
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime,
                to = Mathf.Lerp(shown, value, 1 - Mathf.Exp(-dt * (held == this ? 60 : 18))),
                size = Mathf.MoveTowards(grown, pressed ? 1 : 0, dt * 8);
            if (Mathf.Abs(to - value) < 0.1f)
                to = value;
            if (to == shown && size == grown)
                return;
            shown = to;
            grown = size;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var box = rectTransform.rect;
            var brush = new Brush(mesh, this);
            float y = box.yMin + 17,
                l = Along(-100),
                r = Along(100),
                m = Along(0),
                x = Along(shown);
            Vector2[] Bar(float from, float until, float half) =>
                new[]
                {
                    new Vector2(from - half, y - half),
                    new Vector2(until - half, y - half),
                    new Vector2(until + half, y + half),
                    new Vector2(from + half, y + half),
                }; // it leans like every bar
            Vector2[] Stone(float at, float wide, float high) =>
                new[] { new Vector2(at - wide, y), new Vector2(at, y + high), new Vector2(at + wide, y), new Vector2(at, y - high) };
            brush.Fill(p => p.y > y ? Ui.Hex(0x7683b4) : Ui.Hex(0x343e66), Bar(l, r, 4.4f));
            brush.Fill(Ui.Hex(0x080b18), Bar(l, r, 3.2f));
            bool some = Mathf.Abs(x - m) > 1;
            if (some)
                brush.Fill(
                    p => Color.Lerp(Ui.Hex(0x2a6fa8), Ui.Blade, Mathf.InverseLerp(m, x, p.x)),
                    Bar(Mathf.Min(m, x), Mathf.Max(m, x), 2.4f)
                );
            brush.Fill(Ui.Hex(0x080b18), Stone(m, 5.5f, 9.5f)); // the middle
            brush.Fill(some ? Ui.Hex(0x93a2d2) : Ui.Blade, Stone(m, 3.2f, 7));
            float k = 1 + 0.18f * grown;
            var halo = Ui.Hex(0x74e0ff, 0.16f + 0.16f * grown);
            brush.Fill(halo, Stone(x, 17 * k, 21 * k));
            brush.Fill(Ui.Hex(0x080b18), Stone(x, 12.4f * k, 16.4f * k));
            float w = 10.4f * k,
                h = 14 * k;
            Vector2 left = new Vector2(x - w, y),
                up = new Vector2(x, y + h),
                right = new Vector2(x + w, y),
                down = new Vector2(x, y - h),
                mid = new Vector2(x, y);
            brush.Fill(Ui.Hex(0xf4fbff), left, up, mid); // four faces
            brush.Fill(Ui.Hex(0xa9e9ff), up, right, mid);
            brush.Fill(Ui.Hex(0x58c4ee), left, down, mid);
            brush.Fill(Ui.Hex(0x2d83bb), down, right, mid);
        }
    }
}
