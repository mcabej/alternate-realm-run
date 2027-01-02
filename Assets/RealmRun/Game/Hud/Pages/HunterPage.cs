using System;
using UnityEngine;
using UnityEngine.UI;

namespace RealmRun
{
    /// <summary>The hunter's page, where points go.</summary>
    sealed class HunterPage : PanelPage
    {
        sealed class StatRow
        {
            public Text Words;
            public Forged Points;
            public Pick More;
            public Button Press;
        }

        readonly Text title,
            xp,
            points;
        readonly Forged level;
        readonly StatRow[] stats = new StatRow[3];
        readonly Button takeBack;

        /// <summary>toCredits: somebody wants to read who made it all.</summary>
        public HunterPage(Stage stage, Session session, Sprite you, Action toCredits)
            : base(stage, session, "Hunter", 10)
        {
            var top = Ui.Group("Top", Panel); // who he is, and next to that how he looks
            Ui.Tall(top, 104);
            title = Ui.Title("Title", top, 30, Ui.White).Row(0, 38, 0, 112);
            title.resizeTextForBestFit = true;
            title.resizeTextMaxSize = 30;
            title.verticalOverflow = VerticalWrapMode.Truncate;
            level = Ui.Track("XP", top, Ui.Gold).Row(45, 12, 0, 112);
            xp = Ui.Words("XP", top, 15, Ui.Soft).Row(63, 40, 0, 112);
            var toMirror = Ui.Choice("To the mirror", top, "Your look", 15, Ui.Blade, you, () => session.Visit(session.Home.Mirror));
            toMirror.Face.Put(252, 0, 102, 104);
            toMirror.Mark(true);
            points = Ui.Words("Points", Panel, 19, Ui.Gold, true);
            for (int i = 0; i < stats.Length; i++)
                stats[i] = MakeStat((Stat)i);
            takeBack = Ui.Press("Take back", Panel, "Take every point back", false, 16, 48, session.Sheet.TakeBack);
            var last = Ui.Group("Last row", Panel);
            Ui.Tall(last, 58);
            Ui.Press("Credits", last, "Credits", false, 15, 58, () => toCredits()).Fill(262);
            stage.Lit(Ui.Press("Back", last, "Back", true, 28, 58, session.ShowMenu).Fill(0, 0, 101));
        }

        StatRow MakeStat(Stat stat)
        {
            var paper = Ui.Plate(stat.ToString(), Panel, Ui.Stone);
            Ui.Tall(paper, 98);
            var row = new StatRow();
            Ui.Title("Name", paper.transform, 23, Ui.White, text: stat.ToString()).Row(9, 26, 14, 76);
            row.Points = Ui.Track("Points", paper.transform, Ui.Gold, Hunter.MostPoints).Row(38, 11, 15, 80);
            row.Words = Ui.Words("Words", paper.transform, 14, Ui.Ink).Row(53, 34, 14, 76);
            row.More = Ui.Choice("More", paper.transform, "+", 34, Ui.Gold, null, () => Session.Sheet.Raise(stat));
            row.Press = row.More.Face.GetComponent<Button>();
            var r = row.More.Face.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(1, 0.5f);
            r.sizeDelta = new Vector2(54, 54);
            r.anchoredPosition = new Vector2(-41, 0);
            return row;
        }

        public override bool Here => Session.Page == Page.Hunter;

        protected override void Show()
        {
            var sheet = Session.Sheet;
            title.text = sheet.Title;
            level.Part = (float)sheet.LevelPart;
            xp.text = $"{sheet.XpWords}. {sheet.NextGoal}";
            points.text = sheet.PointWords;
            points.color = Save.Points > 0 ? Ui.Gold : Ui.Soft;
            for (int i = 0; i < stats.Length; i++)
            {
                var stat = (Stat)i;
                bool can = Save.CanRaise(stat);
                stats[i].Words.text = sheet.StatWords(stat);
                stats[i].Points.Part = Save.Of(stat) / (float)Hunter.MostPoints;
                stats[i].Press.interactable = can;
                stats[i].More.Mark(can, !can);
            }
            Ui.On(takeBack, Save.strength + Save.vitality + Save.senses > 0);
        }

        public override void Back() => Session.ShowMenu();
    }
}
