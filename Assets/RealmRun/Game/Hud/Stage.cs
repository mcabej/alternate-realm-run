using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RealmRun
{
    /// <summary>The flat area that lies over the game, always 390 points wide. What is put on it later lies on top.</summary>
    sealed class Stage
    {
        public const float Width = 390;
        readonly Canvas canvas;
        readonly List<Forged> glowing = new List<Forged>();

        public Stage(Transform parent)
        {
            var root = new GameObject("Screens", typeof(Canvas), typeof(GraphicRaycaster));
            root.transform.SetParent(parent, false);
            canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.TexCoord2; // Forged.shader needs them
            MakeEventSystem(parent);
            Area = Ui.Group("Stage", root.transform);
            Area.anchorMin = Area.anchorMax = Area.pivot = Vector2.zero;
        }

        public RectTransform Area { get; }

        /// <summary>How high it is, in points.</summary>
        public float Tall => Area.sizeDelta.y;

        /// <summary>How much of the top and the bottom the phone keeps for itself, in points.</summary>
        public float Top { get; private set; }
        public float Bottom { get; private set; }

        static void MakeEventSystem(Transform parent)
        {
            if (EventSystem.current != null)
                return;
            var e = new GameObject("Event system", typeof(EventSystem));
            e.transform.SetParent(parent, false);
#if ENABLE_INPUT_SYSTEM && REALMRUN_INPUT_SYSTEM
            e.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            e.AddComponent<StandaloneInputModule>();
#endif
        }

        public void Fit(Rect area, Rect safe) // in pixels
        {
            float k = area.width / Width;
            canvas.scaleFactor = k;
            Area.anchoredPosition = new Vector2(area.x / k, 0);
            Area.sizeDelta = new Vector2(Width, area.height / k);
            // a thumb wobbles further than a mouse
            if (EventSystem.current != null)
                EventSystem.current.pixelDragThreshold = Mathf.Max(10, Mathf.RoundToInt(8 * k));
            Top = Mathf.Max(16, (area.height - safe.yMax) / k + 6);
            Bottom = safe.yMin / k;
        }

        /// <summary>Nothing flat at all, for a clean picture.</summary>
        public bool Hidden
        {
            get => !canvas.enabled;
            set
            {
                if (canvas.enabled == value)
                    canvas.enabled = !value;
            }
        }

        /// <summary>From now on this button glows in the colour of the gate.</summary>
        public void Lit(Component button) => glowing.Add(button.GetComponent<Forged>());

        public Color Light
        {
            set
            {
                foreach (var button in glowing)
                    button.Light = value;
            }
        }
    }
}
