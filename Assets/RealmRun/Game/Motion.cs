using UnityEngine;
using UnityEngine.EventSystems;

namespace RealmRun
{
    /// <summary>A page that fades up into place whenever it is switched on.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    sealed class Rise : MonoBehaviour
    {
        const float Time = 0.22f,
            Far = 18; // seconds and points
        CanvasGroup group;
        float t;

        void Awake() => group = GetComponent<CanvasGroup>();

        void OnEnable()
        {
            t = 0;
            Show();
        }

        void Update()
        {
            if (t < 1)
            {
                t = Mathf.Min(1, t + UnityEngine.Time.unscaledDeltaTime / Time);
                Show();
            }
        }

        void Show()
        {
            float left = (1 - t) * (1 - t);
            group.alpha = 1 - left;
            ((RectTransform)transform).anchoredPosition = new Vector2(0, -Far * left);
        }
    }

    /// <summary>A finger drawn across it turns to the next one, once for each stroke. Left goes on, right goes back.</summary>
    sealed class Swipe : MonoBehaviour, IBeginDragHandler, IDragHandler
    {
        const float Far = 0.045f; // of the screen's height
        public System.Action<int> Turned;
        bool done;

        public void OnBeginDrag(PointerEventData e) => done = false;

        public void OnDrag(PointerEventData e)
        {
            float x = e.position.x - e.pressPosition.x,
                y = e.position.y - e.pressPosition.y;
            if (done || Mathf.Abs(x) < Far * UnityEngine.Screen.height || Mathf.Abs(x) < Mathf.Abs(y))
                return;
            done = true;
            Turned(x < 0 ? 1 : -1);
        }
    }

    /// <summary>A button that gives a little under the finger.</summary>
    sealed class Squeeze : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        bool down;

        public void OnPointerDown(PointerEventData e) => down = true;

        public void OnPointerUp(PointerEventData e) => down = false;

        void OnDisable()
        {
            down = false;
            transform.localScale = Vector3.one;
        }

        void Update()
        {
            float now = transform.localScale.x,
                to = down ? 0.95f : 1;
            if (now != to)
                transform.localScale = Vector3.one * Mathf.MoveTowards(now, to, Time.unscaledDeltaTime * 0.6f);
        }
    }
}
