using System.Linq;
using UnityEngine;

namespace RealmRun
{
    /// <summary>Everything flat that lies over the game. It chooses which page is up.</summary>
    public sealed class Hud
    {
        readonly Session session;
        readonly GateRoom room;
        readonly Stage stage;
        readonly PlayScreen play;
        readonly HudPage[] pages;
        readonly Switches switches;
        readonly GateGlow glow;
        HudPage up;

        /// <summary>you: the hero's face, for the menu and his own page. It is always on the same picture.</summary>
        public Hud(Session session, GateRoom room, Sprite you, Transform parent)
        {
            this.session = session;
            this.room = room;
            stage = new Stage(parent);
            play = new PlayScreen(stage, session);
            CreditsPage credits = null;
            pages = new HudPage[]
            {
                new MenuPage(stage, session, room, you),
                new PausePage(stage, session),
                new EndPage(stage, session),
                new DefeatPage(stage, session, you),
                new HunterPage(stage, session, you, () => credits.Open()),
                new ForgePage(stage, session),
                new MirrorPage(stage, session, room),
                credits = new CreditsPage(stage, session),
            };
            switches = new Switches(stage, session, room);
            glow = new GateGlow(stage, session, room);
        }

        /// <summary>One at a time, the last one that is Here, or none while he runs.</summary>
        HudPage Choose() => pages.LastOrDefault(page => page.Here);

        public void Fit(Rect area, Rect safe) // in pixels
        {
            stage.Fit(area, safe);
            play.Fit();
            foreach (var page in pages)
                page.Fit();
            switches.Fit();
        }

        /// <summary>Nothing flat at all, for a clean picture.</summary>
        public bool Hidden
        {
            get => stage.Hidden;
            set => stage.Hidden = value;
        }

        /// <summary>Whether a button over the game is under this spot, in pixels.</summary>
        public bool Covers(Vector2 at) => !Hidden && (play.Covers(at) || up?.Covers(at) == true);

        /// <summary>Whether the page that is up has a button of its own in the top right corner.</summary>
        public bool CornerTaken => Choose()?.TakesCorner == true;

        /// <summary>Escape, or the back button on Android.</summary>
        public void Back()
        {
            if (room.Going > 0)
                return;
            var page = Choose();
            if (page != null)
                page.Back();
            else if (session.Paused)
                session.Resume();
            else
                session.Pause();
        }

        /// <summary>Something changed: puts the right page up, with the latest on it.</summary>
        public void ShowPage()
        {
            up = Choose();
            foreach (var page in pages)
                page.Turn(page == up);
            switches.Stand(up != null ? up.Switches : SwitchPlace.Nowhere);
            play.Renew();
        }

        public void Show(float dt)
        {
            if (Choose() != up)
                ShowPage();
            play.Frame(dt);
            up?.Frame();
            switches.Frame();
            glow.Frame(dt);
        }
    }
}
