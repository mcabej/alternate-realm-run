using UnityEngine;
using UnityEngine.UI;

namespace RealmRun
{
    /// <summary>The end of a gate, won or lost: what it gave you, and what you do next.</summary>
    sealed class EndPage : PanelPage
    {
        readonly CanvasGroup group;
        readonly Text title,
            pay,
            gain,
            words,
            again,
            back;
        readonly Forged part,
            level;
        readonly Text[] scores = new Text[4];

        public EndPage(Stage stage, Session session)
            : base(stage, session, "End", 12)
        {
            group = Panel.GetComponent<CanvasGroup>();
            title = Ui.Title("Title", Panel, 64, Ui.White);
            pay = Ui.Words("Pay", Panel, 22, Ui.Ink, true);
            var row = Ui.Group("Part", Panel);
            Ui.Tall(row, 16);
            part = Ui.Track("Bar", row, Ui.Ink).Fill();
            gain = Ui.Words("Gain", Panel, 17, Ui.Gold, true);
            var bar = Ui.Group("Level bar", Panel);
            Ui.Tall(bar, 12);
            level = Ui.Track("XP", bar, Ui.Gold).Fill();
            string[] scoreNames = { "Enemies cut on the run", "Blows parried or dodged", "Combos landed", "Hits taken" };
            var table = Ui.Group("Scores", Panel);
            Ui.Stack(table, 0, 0, 0, 0);
            for (int i = 0; i < 4; i++)
            {
                var line = Ui.Group(scoreNames[i], table);
                Ui.Tall(line, 32);
                Ui.Block("Rule", line, Ui.Line).Row(0, 1);
                Ui.Words("Name", line, 16, Ui.Soft, false, TextAnchor.MiddleLeft, scoreNames[i]).Fill();
                scores[i] = Ui.Words("Value", line, 17, Ui.Ink, true, TextAnchor.MiddleRight).Fill();
            }
            words = Ui.Words("Words", Panel, 16, Ui.Ink);
            var main = Ui.Press("Again", Panel, "", true, 28, 62, Again);
            stage.Lit(main);
            again = main.GetComponentInChildren<Text>();
            back = Ui.Press("Back", Panel, "", false, 16, 48, Home).GetComponentInChildren<Text>();
        }

        public override bool Here => Session.Page == Page.End && Session.Defeat == null;
        bool Won => Session.Run.Mode == Mode.Win;

        void Again()
        {
            if (Won)
                Session.GoDeeper();
            else
                Session.StartRun();
        }

        void Home()
        {
            if (Won)
            {
                Session.Bank();
                return;
            }
            Session.ShowMenu();
            if (Save.Points > 0)
                Session.ShowHunter();
        }

        protected override void Show()
        {
            var r = Session.Run;
            var says = new EndWords(r, Session.Gain, Save);
            title.text = says.Title;
            pay.text = says.Pay;
            pay.color = Won ? Ui.Gold : Ui.Ink;
            words.text = says.Story;
            part.Light = Won ? Ui.Gold : Ui.Red;
            part.Part = Won ? r.BasePay / (float)r.Gate.Worth : (float)(r.You.D / r.Course.End);
            gain.text = says.Gained;
            level.Part = (float)Session.Sheet.LevelPart;
            scores[0].text = $"{r.Tally.Cuts} of {r.Course.Crowd}";
            scores[1].text = $"{r.Tally.Answered} of {r.Tally.Blows}";
            scores[2].text = r.Tally.Combos.ToString();
            scores[3].text = r.Tally.Hits.ToString();
            again.text = Won ? $"Go deeper for {says.NextPayTimes}×" : "Run again";
            back.text =
                Won ? $"Bank {r.Pot} coins"
                : Save.Points > 0 ? "Spend your points"
                : "Back to the menu";
        }

        public override void Frame() => group.blocksRaycasts = Session.Listens;

        // whether to take the coins is for the buttons to ask
        public override void Back() { }
    }
}
