#if UNITY_EDITOR || REALMRUN_STAGING
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RealmRun
{
    // What the menu is made of: a heading, a row, a button, a switch and a number
    sealed partial class Dev
    {
        void Head(string text)
        {
            var t = Ui.Title("Head", list, 26, Ui.White, TextAnchor.LowerLeft, text);
            Ui.Tall(t, 46);
        }

        RectTransform Row(float height)
        {
            var r = Ui.Group("Row", list);
            Ui.Columns(r, 6);
            Ui.Tall(r, height);
            return r;
        }

        // lit: whether it is how things are now. can: whether it does anything now
        Text Chip(Transform row, string text, Action act, Func<bool> lit = null, Func<bool> can = null)
        {
            var b = Ui.Press(text, row, text, false, 16, 46, () => Do(act));
            var face = b.GetComponent<Forged>();
            var words = b.GetComponentInChildren<Text>();
            rows.Add(() =>
            {
                bool on = lit != null && lit();
                face.Bright = on ? 1 : 0;
                face.color = on ? Ui.Lit : Ui.Stone;
                words.color = can != null && !can() ? Ui.Hex(0x66739f) : Ui.Ink;
            });
            return words;
        }

        void Switch(string name, string what, Func<bool> get, Action<bool> set)
        {
            var face = Ui.Plate(name, list, Ui.Stone);
            Ui.Tall(face, 60);
            Ui.Words("Name", face.transform, 17, Ui.Ink, true, text: name).Row(10, 22, 14, 62);
            Ui.Words("What", face.transform, 13, Ui.Soft, text: what).Row(33, 18, 14, 50);
            var state = Ui.Words("State", face.transform, 17, Ui.Ink, true, TextAnchor.MiddleRight).Fill(0, 0, 14);
            Ui.Pressable(face, () => Do(() => set(!get())));
            rows.Add(() =>
            {
                bool on = get();
                face.Bright = on ? 1 : 0;
                face.color = on ? Ui.Lit : Ui.Stone;
                state.text = on ? "On" : "Off";
                state.color = on ? Ui.Gold : Ui.Soft;
            });
        }

        void Number(string name, Func<string> get, Action<int> add) // tap to change it by one, hold to go on
        {
            var face = Ui.Plate(name, list, Ui.Stone);
            Ui.Tall(face, 52);
            Ui.Words("Name", face.transform, 17, Ui.Ink, true, TextAnchor.MiddleLeft, name).Fill(14);
            var value = Ui.Words("Value", face.transform, 17, Ui.Gold, true, TextAnchor.MiddleCenter);
            var v = value.rectTransform;
            v.anchorMin = v.anchorMax = v.pivot = new Vector2(1, 0.5f);
            v.sizeDelta = new Vector2(96, 30);
            v.anchoredPosition = new Vector2(-60, 0);
            rows.Add(() => value.text = get());
            for (int i = 0; i < 2; i++)
            {
                int by = i * 2 - 1;
                var b = Ui.Plate(by < 0 ? "Less" : "More", face.transform, Ui.Lit);
                b.raycastTarget = true;
                b.gameObject.AddComponent<Squeeze>();
                var r = b.rectTransform;
                r.anchorMin = r.anchorMax = r.pivot = new Vector2(1, 0.5f);
                r.sizeDelta = new Vector2(50, 42);
                r.anchoredPosition = new Vector2(by < 0 ? -158 : -6, 0);
                Ui.Words("Sign", b.transform, 26, Ui.Ink, true, TextAnchor.MiddleCenter, by < 0 ? "−" : "+").Fill();
                b.gameObject.AddComponent<Held>().Act = () => Do(() => add(by));
            }
        }

        // A small button on the game itself, with room round it for a thumb
        RectTransform Spot(string name, Transform parent, string text, Vector2 size, int letters, Action act, out Forged face)
        {
            var spot = Ui.Block(name, parent, Ui.Clear);
            spot.raycastTarget = true;
            var r = spot.rectTransform;
            r.anchorMin = r.anchorMax = r.pivot = Vector2.one;
            r.sizeDelta = size;
            face = Ui.Plate("Face", r, Ui.Hex(0x1e2542, 0.7f)).Fill(5, 8, 5, 8);
            Ui.Words("Text", face.transform, letters, Ui.Ink, true, TextAnchor.MiddleCenter, text).Fill();
            spot.gameObject.AddComponent<Squeeze>();
            if (act == null)
                return r;
            var b = spot.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            b.onClick.AddListener(() => act());
            return r;
        }

        void Do(Action act)
        {
            bool was = sure;
            act();
            if (was)
                sure = false;
            session.Keep();
            hud.ShowPage();
            Show();
        }

        void Show()
        {
            foreach (var row in rows)
                row();
        }

        /// <summary>Does its work once for a tap, and again and again while a finger stays on it. A finger that scrolls does nothing.</summary>
        sealed class Held : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
        {
            public Action Act;
            PointerEventData finger;
            float next;
            bool went;

            public void OnPointerDown(PointerEventData e)
            {
                finger = e;
                next = Time.unscaledTime + 0.4f;
                went = false;
            }

            public void OnPointerUp(PointerEventData e) => finger = null;

            public void OnPointerClick(PointerEventData e)
            {
                if (!went)
                {
                    Ui.Tapped?.Invoke();
                    Act();
                }
            }

            void OnDisable() => finger = null;

            void Update()
            {
                if (finger == null || Time.unscaledTime < next)
                    return;
                if (finger.dragging)
                {
                    finger = null;
                    return;
                }
                went = true;
                next = Time.unscaledTime + 0.1f;
                Act();
            }
        }
    }
}
#endif
