using System;
using UnityEngine;
using UnityEngine.UI;

namespace RealmRun
{
    /// <summary>The signs of the mirror's page, standing on his sword. Light runs along the blade to the one you pick.</summary>
    sealed class TabRail : MonoBehaviour
    {
        const float Side = 18;
        Image[] signs;
        Image halo,
            spark;
        int at;
        float x = -1;

        public static TabRail Make(Transform parent, Action<int> picked)
        {
            var box = Ui.Group("Tabs", parent);
            var rail = box.gameObject.AddComponent<TabRail>();
            rail.halo = Ui.Picture("Halo", box, Ui.Hex(0x74e0ff, 0.38f), Skin.Glow);
            rail.halo.rectTransform.sizeDelta = new Vector2(92, 74);
            var blade = Ui.Group("Blade", box).gameObject.AddComponent<SwordLine>();
            blade.raycastTarget = false;
            var r = blade.rectTransform;
            r.anchorMin = Vector2.zero;
            r.anchorMax = new Vector2(1, 0);
            r.offsetMin = new Vector2(Side - 6, -7);
            r.offsetMax = new Vector2(6 - Side, 7);
            rail.spark = Ui.Picture("Spark", box, Ui.White, Skin.Glow);
            rail.spark.rectTransform.sizeDelta = new Vector2(84, 11);
            foreach (var light in new[] { rail.halo, rail.spark })
                light.rectTransform.anchorMin = light.rectTransform.anchorMax = Vector2.zero;
            rail.signs = new Image[Tab.All.Count];
            for (int i = 0; i < rail.signs.Length; i++)
            {
                int n = i;
                var b = (RectTransform)Ui.Bare(Tab.All[i].Name, box, () => picked(n)).transform;
                b.anchorMin = new Vector2(i / (float)rail.signs.Length, 0);
                b.anchorMax = new Vector2((i + 1f) / rail.signs.Length, 1);
                b.offsetMin = b.offsetMax = Vector2.zero;
                rail.signs[i] = Ui.Picture("Sign", b, Ui.White, Tab.All[i].Sign.Sprite);
                rail.signs[i].rectTransform.sizeDelta = Vector2.one * 30;
                rail.signs[i].rectTransform.anchoredPosition = new Vector2(0, 2);
            }
            return rail;
        }

        public RectTransform Box => (RectTransform)transform;

        public void Pick(int tab) => at = tab;

        void OnDisable() => x = -1;

        void Update()
        {
            float to = Box.rect.width * (at + 0.5f) / signs.Length,
                dt = Time.unscaledDeltaTime;
            x = x < 0 ? to : Mathf.Lerp(x, to, 1 - Mathf.Exp(-dt * 16));
            float beat = 1 + 0.08f * Mathf.Sin(Time.unscaledTime * 2.4f);
            halo.rectTransform.anchoredPosition = new Vector2(x, 22);
            halo.color = Ui.Hex(0x74e0ff, 0.36f * beat);
            spark.rectTransform.anchoredPosition = new Vector2(x, 0);
            for (int i = 0; i < signs.Length; i++)
            {
                float near = Mathf.Clamp01(1 - Mathf.Abs(x - Box.rect.width * (i + 0.5f) / signs.Length) / 42);
                signs[i].color = Color.Lerp(Ui.Hex(0x8290c0), Ui.Hex(0xe2f8ff), near);
                signs[i].transform.localScale = Vector3.one * (0.9f + 0.24f * near);
            }
        }
    }
}
