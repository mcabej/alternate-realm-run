using UnityEngine;

namespace RealmRun
{
    /// <summary>One thing on the play screen. Build it under Body in the constructor. It is on while there is a run and Now holds, and Show puts the latest on it every frame.</summary>
    abstract class PlayPart
    {
        protected readonly Session Session;
        protected readonly RectTransform Body;

        protected PlayPart(Session session, RectTransform body)
        {
            Session = session;
            Body = body;
        }

        protected Run Run => Session.Run;
        protected bool Running => Session.Page == Page.Playing;

        /// <summary>You fell, and the bar that says how close you were stays up.</summary>
        protected bool Fallen => Session.Defeat != null;

        /// <summary>He runs or fights, and nobody paused it.</summary>
        protected bool Moving => Running && !Session.Paused;

        protected abstract bool Now { get; }

        public void Frame(float dt)
        {
            bool now = Now;
            Ui.On(Body, now);
            if (now)
                Show(dt);
        }

        protected abstract void Show(float dt);

        /// <summary>A run began, or something about it was changed from outside: forget what is on the screen.</summary>
        public virtual void Renew() { }

        /// <summary>The screen has another size.</summary>
        public virtual void Fit(Stage stage) { }

        /// <summary>Whether a finger on this spot, in pixels, is for this and not for the game.</summary>
        public virtual bool Covers(Vector2 at) => false;
    }
}
