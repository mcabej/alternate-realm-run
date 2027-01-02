using UnityEngine;

namespace RealmRun
{
    /// <summary>One page of the screens. Build it under Panel in the constructor. The hud switches it on when it is Here, and asks it to Show the latest whenever something changed.</summary>
    abstract class HudPage
    {
        protected readonly Stage Stage;
        protected readonly Session Session;
        protected SaveData Save => Session.Save;
        protected readonly RectTransform Panel;

        protected HudPage(Stage stage, Session session, RectTransform panel)
        {
            Stage = stage;
            Session = session;
            Panel = panel;
        }

        /// <summary>Whether this is the page to be on now.</summary>
        public abstract bool Here { get; }

        /// <summary>Where the music and sound switches stand on it.</summary>
        public virtual SwitchPlace Switches => SwitchPlace.Nowhere;

        /// <summary>Whether it has a button of its own in the top right corner.</summary>
        public virtual bool TakesCorner => false;

        public void Turn(bool on)
        {
            // first, or its buttons come on looking the way they were left
            if (on)
                Frame();
            Ui.On(Panel, on);
            if (on)
                Show();
        }

        protected abstract void Show();

        /// <summary>Every frame while it is on.</summary>
        public virtual void Frame() { }

        /// <summary>Escape, or the back button on Android.</summary>
        public abstract void Back();

        /// <summary>The screen has another size. The stage knows how much room there is.</summary>
        public virtual void Fit() { }
    }
}
