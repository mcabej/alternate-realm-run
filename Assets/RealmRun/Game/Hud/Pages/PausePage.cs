using UnityEngine.UI;

namespace RealmRun
{
    /// <summary>The pause, until you carry on or leave.</summary>
    sealed class PausePage : PanelPage
    {
        readonly Text atStake;

        public PausePage(Stage stage, Session session)
            : base(stage, session, "Paused", 12)
        {
            Ui.Title("Title", Panel, 50, Ui.White, text: "Paused");
            atStake = Ui.Words("At stake", Panel, 16, Ui.Soft);
            stage.Lit(Ui.Press("Carry on", Panel, "Carry on", true, 28, 62, session.Resume));
            Ui.Press("Leave", Panel, "Leave the run", false, 16, 48, session.ShowMenu);
        }

        public override bool Here => Session.Paused && Session.CountDown == 0;
        public override SwitchPlace Switches => SwitchPlace.Plates;

        protected override void Show()
        {
            var run = Session.Run;
            atStake.text =
                run.Pot > 0
                    ? $"Leave now and you lose the {run.Pot} coins you have at stake."
                    : $"Gate {run.Gate.Name}. A run you leave pays nothing.";
        }

        public override void Back() => Session.Resume();
    }
}
