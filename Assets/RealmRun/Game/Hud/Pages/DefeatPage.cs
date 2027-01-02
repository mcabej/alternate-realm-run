using UnityEngine;
using UnityEngine.UI;

namespace RealmRun
{
    /// <summary>
    /// You fell. Over the hall, with the bar of the road or of the king still up: how close you were, what beat you and what to do better. A
    /// finger anywhere but on the one button sends you back in (Session.Press).
    /// </summary>
    sealed class DefeatPage : HudPage
    {
        const float FootTall = 82,
            Side = 84,
            Catching = 0.15f; // seconds in which the gate lights up
        readonly CanvasGroup group,
            againGroup;
        readonly RectTransform foot,
            words;
        readonly Text close,
            record,
            cause,
            better;
        readonly Forged again;
        readonly Button toMenu;
        readonly Pick toHunter;

        public DefeatPage(Stage stage, Session session, Sprite you)
            : base(stage, session, Ui.Group("Defeat", stage.Area).Fill())
        {
            Panel.gameObject.AddComponent<Rise>();
            group = Panel.GetComponent<CanvasGroup>();
            var dusk = Ui.Picture("Dusk", Panel, Ui.Hex(0x0d1122, 0.95f), Skin.Fade).rectTransform;
            dusk.anchorMin = Vector2.zero;
            dusk.anchorMax = new Vector2(1, 0);
            dusk.pivot = new Vector2(0.5f, 0);
            dusk.sizeDelta = new Vector2(0, 430);
            dusk.anchoredPosition = new Vector2(0, -30);

            // where the game calls things out during a run
            close = Ui.Title("Close", Panel, 48, Ui.White, TextAnchor.MiddleCenter);
            record = Ui.Title("Record", Panel, 22, Ui.Gold, TextAnchor.MiddleCenter, "Further than ever");

            words = Ui.Group("Words", Panel);
            words.anchorMin = Vector2.zero;
            words.anchorMax = new Vector2(1, 0);
            words.pivot = new Vector2(0.5f, 0);
            words.sizeDelta = Vector2.zero;
            Ui.Stack(words, 24, 0, 0, 4);
            words.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            cause = Ui.Words("Cause", words, 18, Ui.Ink, false, TextAnchor.MiddleCenter).Lift();
            better = Ui.Words("Better", words, 22, Ui.White, true, TextAnchor.MiddleCenter).Lift();

            // as on the menu, so Run is where the thumb knows it
            foot = Ui.Group("Foot", Panel);
            foot.anchorMin = Vector2.zero;
            foot.anchorMax = new Vector2(1, 0);
            foot.pivot = new Vector2(0.5f, 0);
            toMenu = Ui.Press("Menu", foot, "Menu", false, 18, FootTall, Session.ShowMenu).Put(0, 0, Side, FootTall);
            toHunter = Ui.Choice("To hunter", foot, "", 14, Ui.Gold, you, SpendPoints);
            toHunter.Face.Put(0, 0, Side, FootTall);
            toHunter.Face.Bright = 0.5f;
            again = Ui.Plate("Again", foot, Ui.White).Fill(Side + 9);
            again.Kind = Forged.Shape.Gate;
            againGroup = again.gameObject.AddComponent<CanvasGroup>();
            Ui.Title("Text", again.transform, 36, Ui.White, TextAnchor.MiddleCenter, "Run again").Fill(8, 4, 8, 4);
            stage.Lit(again);
        }

        public override bool Here => Session.Defeat != null;

        void SpendPoints()
        {
            Session.ShowMenu();
            Session.ShowHunter();
        }

        protected override void Show()
        {
            var defeat = Session.Defeat;
            close.text = defeat.Close;
            close.color = defeat.Record ? Ui.Gold : Ui.White;
            Ui.On(record, defeat.Record);
            cause.text = defeat.Cause;
            better.text = defeat.Better;
            Ui.On(toHunter.Face, Save.Points > 0);
            Ui.On(toMenu, Save.Points == 0);
            toHunter.Name.text = Save.Points > 1 ? $"{Save.Points} points" : "1 point";
            toHunter.Name.color = Ui.Gold;
        }

        protected override void Enter() => Light(0);

        public override void Frame()
        {
            bool listens = Session.Listens;
            group.blocksRaycasts = listens;
            Light(Mathf.MoveTowards(lit, listens ? 1 : 0, Time.unscaledDeltaTime / Catching));
        }

        float lit;

        void Light(float to)
        {
            lit = to;
            again.Bright = 0.9f * lit;
            againGroup.alpha = 0.3f + 0.7f * lit;
        }

        public override bool Covers(Vector2 at) =>
            Session.Listens && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)toMenu.transform, at, null);

        public override void Back()
        {
            if (Session.Listens)
                Session.ShowMenu();
        }

        public override void Fit()
        {
            float middle = Mathf.Max(Stage.Tall * 0.2f, Stage.Top + PlayKing.HealthEnd + 30); // where the game calls things out
            close.Row(middle - 28, 54);
            record.Row(middle + 20, 26);
            foot.offsetMin = new Vector2(18, Mathf.Max(22, Stage.Bottom + 6));
            foot.offsetMax = new Vector2(-18, foot.offsetMin.y + FootTall);
            words.anchoredPosition = new Vector2(0, foot.offsetMin.y + FootTall + 18);
        }
    }
}
