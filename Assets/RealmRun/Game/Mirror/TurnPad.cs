using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace RealmRun
{
    /// <summary>The part of the screen he stands in: a finger across it turns him, two fingers or a wheel bring him closer.</summary>
    sealed class TurnPad
        : MonoBehaviour,
            IInitializePotentialDragHandler,
            IPointerDownHandler,
            IPointerUpHandler,
            IDragHandler,
            IScrollHandler
    {
        const float Round = 320, // degrees for the whole width of the screen
            Notch = 1.12f;
        readonly Dictionary<int, Vector2> fingers = new Dictionary<int, Vector2>();

        /// <summary>He is taken hold of, and let go.</summary>
        public Action Held,
            LetGo;

        /// <summary>Degrees further round, to the right of the screen.</summary>
        public Action<float> Turned;

        /// <summary>So many times as large.</summary>
        public Action<float> Zoomed;

        public void OnInitializePotentialDrag(PointerEventData e) => e.useDragThreshold = false;

        public void OnPointerDown(PointerEventData e)
        {
            if (fingers.Count == 0)
                Held();
            fingers[e.pointerId] = e.position;
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (fingers.Remove(e.pointerId) && fingers.Count == 0)
                LetGo();
        }

        public void OnDrag(PointerEventData e)
        {
            if (!fingers.TryGetValue(e.pointerId, out var was))
                return;
            float before = Spread();
            fingers[e.pointerId] = e.position;
            if (fingers.Count == 1)
            {
                var r = (RectTransform)transform;
                Turned((e.position.x - was.x) / (r.rect.width * r.lossyScale.x) * Round);
            }
            else if (before > 1)
                Zoomed(Spread() / before);
        }

        float Spread()
        {
            if (fingers.Count < 2)
                return 0;
            Vector2 low = Vector2.positiveInfinity,
                high = Vector2.negativeInfinity;
            foreach (var at in fingers.Values)
            {
                low = Vector2.Min(low, at);
                high = Vector2.Max(high, at);
            }
            return (high - low).magnitude;
        }

        public void OnScroll(PointerEventData e)
        {
            if (e.scrollDelta.y != 0)
                Zoomed(Mathf.Pow(Notch, Mathf.Clamp(e.scrollDelta.y, -3, 3)));
        }

        void OnDisable()
        {
            if (fingers.Count == 0)
                return;
            fingers.Clear();
            LetGo();
        }
    }
}
