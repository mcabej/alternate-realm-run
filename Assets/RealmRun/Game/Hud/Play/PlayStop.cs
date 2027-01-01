using UnityEngine;
using UnityEngine.UI;

namespace RealmRun
{
    /// <summary>The pause button, with room round it for a thumb.</summary>
    sealed class PlayStop : PlayPart
    {
        public PlayStop(Session session, Transform parent)
            : base(session, Ui.Block("Pause", parent, Ui.Clear).rectTransform)
        {
            Body.anchorMin = Body.anchorMax = Body.pivot = Vector2.one;
            Body.sizeDelta = new Vector2(66, 62);
            Body.anchoredPosition = new Vector2(16, 12);
            Body.GetComponent<Image>().raycastTarget = true;
            var face = Ui.Plate("Face", Body, Ui.Stone).Put(8, 12, 42, 42);
            for (int i = 0; i < 2; i++)
                Ui.Block("Bar", face.transform, Ui.Ink).Put(14 + i * 9, 13, 5, 16);
            face.gameObject.AddComponent<Squeeze>();
            var stop = Body.gameObject.AddComponent<Button>();
            stop.transition = Selectable.Transition.None;
            stop.navigation = new Navigation { mode = Navigation.Mode.None };
            stop.onClick.AddListener(() => Ui.Tapped?.Invoke());
            stop.onClick.AddListener(session.Pause);
        }

        protected override bool Now => Moving;

        protected override void Show(float dt) { }

        public override bool Covers(Vector2 at) =>
            Body.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(Body, at, null);
    }
}
