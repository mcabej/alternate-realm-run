using UnityEngine;
using UnityEngine.UI;

namespace RealmRun
{
    /// <summary>A page of rows stacked up from the bottom of the screen, on the dark the hall fades into.</summary>
    abstract class PanelPage : HudPage
    {
        readonly VerticalLayoutGroup stack;

        protected PanelPage(Stage stage, Session session, string name, float gap)
            : base(stage, session)
        {
            Panel = Ui.Group(name, stage.Area);
            Panel.anchorMin = Vector2.zero;
            Panel.anchorMax = new Vector2(1, 0);
            Panel.pivot = new Vector2(0.5f, 0);
            Panel.sizeDelta = Vector2.zero;
            Panel.gameObject.AddComponent<Rise>();
            var dark = Ui.Hex(0x0d1122, 0.93f);
            var floor = Ui.Block("Dark", Panel, dark).Fill(0, 40, 0, -40);
            floor.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            floor.raycastTarget = true; // it goes on below, so the page can rise
            var fade = Ui.Picture("Fade", Panel, dark, Skin.Fade);
            fade.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var f = fade.rectTransform;
            f.anchorMin = new Vector2(0, 1);
            f.anchorMax = Vector2.one;
            f.pivot = new Vector2(0.5f, 0);
            f.sizeDelta = new Vector2(0, 150);
            f.anchoredPosition = new Vector2(0, -40);
            stack = Ui.Stack(Panel, 18, 20, 20, gap);
            Panel.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        /// <summary>A row with how far he is to his next level.</summary>
        protected Forged MakeLevelBar()
        {
            var row = Ui.Group("Level bar", Panel);
            Ui.Tall(row, 12);
            return Ui.Track("XP", row, Ui.Gold).Fill();
        }

        public override void Fit()
        {
            stack.padding.bottom = Mathf.RoundToInt(Mathf.Max(20, Stage.Bottom));
            LayoutRebuilder.MarkLayoutForRebuild(Panel);
        }
    }
}
