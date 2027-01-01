using UnityEngine;

namespace RealmRun
{
    /// <summary>What the game says to you: a hint, a call for what just happened, and the count before a paused run carries on.</summary>
    sealed class PlayWords : PlayPart
    {
        readonly Bubble hint,
            call,
            ready;

        public PlayWords(Session session, Transform parent)
            : base(session, Ui.Group("Words", parent).Fill())
        {
            hint = new Bubble("Hint", Body, 0.83f, 16, 11, true);
            call = new Bubble("Call", Body, 0.2f, 0, 0, false);
            ready = new Bubble("Ready", Body, 0.42f, 0, 0, false);
        }

        // always, so that each can go away by itself and land again the next time
        protected override bool Now => true;

        protected override void Show(float dt)
        {
            hint.Show(Moving ? Session.Hint?.Words : null, 20, Stage.Width - 40, dt);
            call.Show(Moving ? Session.Call : null, Session.CallBig ? 32 : 24, Stage.Width - 32, dt);
            ready.Show(Session.Paused && Session.CountDown > 0 ? Session.CountDown.ToString() : null, 96, 200, dt);
        }

        public override void Fit(Stage stage)
        {
            hint.Reset();
            call.Reset();
        }
    }
}
