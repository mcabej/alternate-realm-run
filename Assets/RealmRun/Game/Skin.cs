using System;
using UnityEngine;

namespace RealmRun
{
    /// <summary>The soft fades behind the screens. Drawn in code, once.</summary>
    static class Skin
    {
        static Sprite fade,
            haze,
            hazeLeft,
            glow;

        /// <summary>Solid at the bottom, nothing at the top.</summary>
        public static Sprite Fade => fade != null ? fade : fade = Draw(4, 64, (x, y) => 1 - Mathf.SmoothStep(0, 1, y));

        /// <summary>Clear in the middle, solid at the corners.</summary>
        public static Sprite Haze =>
            haze != null
                ? haze
                : haze = Draw(
                    64,
                    64,
                    (x, y) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.55f, 1.3f, new Vector2(x * 2 - 1, y * 2 - 1).magnitude))
                );

        /// <summary>The same, but only on the left.</summary>
        public static Sprite HazeLeft =>
            hazeLeft != null
                ? hazeLeft
                : hazeLeft = Draw(
                    64,
                    64,
                    (x, y) =>
                        Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.42f, 0, x))
                        * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, 0.35f, 0.5f - Mathf.Abs(y - 0.5f)))
                );

        /// <summary>Solid in the middle, nothing at the edge.</summary>
        public static Sprite Glow =>
            glow != null
                ? glow
                : glow = Draw(64, 64, (x, y) => Mathf.Pow(Mathf.Clamp01(1 - new Vector2(x * 2 - 1, y * 2 - 1).magnitude), 1.8f));

        static Sprite Draw(int w, int h, Func<float, float, float> alpha)
        {
            var dots = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                dots[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255 * alpha((x + 0.5f) / w, (y + 0.5f) / h)));
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            t.SetPixels32(dots);
            t.Apply(false, true);
            var s = Sprite.Create(t, new Rect(0, 0, w, h), Vector2.one / 2);
            s.hideFlags = HideFlags.HideAndDontSave;
            return s;
        }
    }
}
