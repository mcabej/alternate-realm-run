using UnityEngine;
using UnityEngine.UI;

namespace RealmRun
{
    // The hunter's page, where points go
    public sealed partial class Hud
    {
        RectTransform hunter;
        Text hunterTitle,
            hunterXp,
            hunterPoints,
            takeBack;
        Forged hunterBar;
        Pick toMirror;
        readonly StatRow[] stats = new StatRow[3];

        sealed class StatRow
        {
            public Text Words;
            public Forged Points;
            public Pick More;
            public Button Press;
        }

        void MakeHunter()
        {
            hunter = MakePanel("Hunter", 10);
            var top = Ui.Group("Top", hunter); // who he is, and next to that how he looks
            Ui.Tall(top, 104);
            hunterTitle = Ui.Title("Title", top, 30, Ui.White).Row(0, 38, 0, 112);
            hunterTitle.resizeTextForBestFit = true;
            hunterTitle.resizeTextMaxSize = 30;
            hunterTitle.verticalOverflow = VerticalWrapMode.Truncate;
            hunterBar = Ui.Track("XP", top, Ui.Gold).Row(45, 12, 0, 112);
            hunterXp = Ui.Words("XP", top, 15, Ui.Soft).Row(63, 40, 0, 112);
            toMirror = Ui.Choice("To the mirror", top, "Your look", 15, Ui.Blade, you, () => session.Visit(session.Home.Mirror));
            toMirror.Face.Put(252, 0, 102, 104);
            toMirror.Mark(true);
            hunterPoints = Ui.Words("Points", hunter, 19, Ui.Gold, true);
            for (int i = 0; i < 3; i++)
            {
                var stat = (Stat)i;
                var paper = Ui.Plate(stat.ToString(), hunter, Ui.Stone);
                Ui.Tall(paper, 98);
                var row = stats[i] = new StatRow();
                Ui.Title("Name", paper.transform, 23, Ui.White, text: stat.ToString()).Row(9, 26, 14, 76);
                row.Points = Ui.Track("Points", paper.transform, Ui.Gold, Hunter.MostPoints).Row(38, 11, 15, 80);
                row.Words = Ui.Words("Words", paper.transform, 14, Ui.Ink).Row(53, 34, 14, 76);
                row.More = Ui.Choice("More", paper.transform, "+", 34, Ui.Gold, null, () => session.Sheet.Raise(stat));
                row.Press = row.More.Face.GetComponent<Button>();
                var r = row.More.Face.rectTransform;
                r.anchorMin = r.anchorMax = new Vector2(1, 0.5f);
                r.sizeDelta = new Vector2(54, 54);
                r.anchoredPosition = new Vector2(-41, 0);
            }
            takeBack = Ui.Press("Take back", hunter, "Take every point back", false, 16, 48, session.Sheet.TakeBack)
                .GetComponentInChildren<Text>();
            var last = Ui.Group("Last row", hunter);
            Ui.Tall(last, 58);
            Ui.Press("Credits", last, "Credits", false, 15, 58, ShowCredits).Fill(262);
            lit.Add(Ui.Press("Back", last, "Back", true, 28, 58, session.ShowMenu).GetComponent<Forged>().Fill(0, 0, 101));
        }

        static Forged MakeBar(Transform parent)
        {
            var room = Ui.Group("Level bar", parent);
            Ui.Tall(room, 12);
            return Ui.Track("XP", room, Ui.Gold).Fill();
        }

        void ShowHunter()
        {
            var save = session.Save;
            hunterTitle.text = session.Sheet.Title;
            hunterBar.Part = (float)session.Sheet.LevelPart;
            hunterXp.text = $"{session.Sheet.XpWords}. {session.Sheet.NextGoal}";
            hunterPoints.text = session.Sheet.PointWords;
            hunterPoints.color = save.Points > 0 ? Ui.Gold : Ui.Soft;
            for (int i = 0; i < 3; i++)
            {
                var stat = (Stat)i;
                bool can = save.CanRaise(stat);
                stats[i].Words.text = session.Sheet.StatWords(stat);
                stats[i].Points.Part = save.Of(stat) / (float)Hunter.MostPoints;
                stats[i].Press.interactable = can;
                stats[i].More.Mark(can, !can);
            }
            On(takeBack.transform.parent, save.strength + save.vitality + save.senses > 0);
        }
    }
}
