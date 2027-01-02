using System;

namespace RealmRun
{
    /// <summary>
    /// Everything you hear of a game. It hands each event to whoever knows what that sounds like, and asks once a frame what is on its way.
    /// It knows nothing of Unity: whoever plays the sounds takes what the Ears were told, the Levels and the music once a frame.
    /// </summary>
    public sealed class Hearing
    {
        public readonly Ears Ears;
        public readonly Surroundings Surroundings;
        public readonly Levels Levels;
        public readonly Conductor Conductor;

        readonly Session session;
        readonly Duck duck = new Duck();
        readonly Stillness still = new Stillness();
        readonly Footsteps feet;
        readonly CrowdThreats crowd;
        readonly FightThreats blows;
        readonly Presence presence;
        readonly ScreenSounds screens;
        Run was;

        public Hearing(Session session, int seed = 1)
        {
            this.session = session;
            Ears = new Ears(new Random(seed), duck, () => session.Run.Gear.Weapon);
            Surroundings = new Surroundings(session);
            Levels = new Levels(session.Save, duck, still, Surroundings);
            Conductor = new Conductor(session, Ears);
            feet = new Footsteps(Ears);
            crowd = new CrowdThreats(Ears);
            blows = new FightThreats(Ears);
            presence = new Presence(Ears);
            screens = new ScreenSounds(session, Ears);
            var run = new RunSounds(Ears);
            var fight = new FightSounds(Ears);
            var climb = new Climb(Ears);
            session.Happened += e =>
            {
                run.Hear(session.Run, e);
                fight.Hear(session.Run, e);
                if (Trials.SoundOfAChain.On)
                    climb.Hear(session.Run, e);
            };
        }

        /// <summary>Any button.</summary>
        public void Tapped() => Ears.Say(Cues.Tap);

        /// <summary>Once a frame, after the session's. Now: the sound card's clock. Going: 0 to 1 while he runs into the gate on the menu. Ready: whether a song is loaded.</summary>
        public void Frame(double dt, double going, double now, Func<Song, bool> ready)
        {
            Ears.Pass(dt);
            var run = session.Run;
            bool live = session.Page == Page.Playing && !session.Paused;
            if (run != was)
            {
                was = run;
                blows.Forget();
                crowd.Forget();
                feet.Begin(session.Look.Steps);
            }
            if (live && run.Active)
                Listen(run, dt);
            screens.Frame(going);
            duck.Pass(dt);
            still.Frame(Trials.SoundOfAChain.On && live && run.Active ? run.Fight?.Attack : null, session.Pace, dt);
            Surroundings.Frame(live, going, dt);
            Levels.Frame(session.Paused, dt);
            Conductor.Frame(going, now, dt, ready);
        }

        void Listen(Run run, double dt)
        {
            feet.Frame(run, session.Look.Steps);
            if (run.Fight == null)
            {
                blows.Forget();
                crowd.Frame(run, session.Pace);
            }
            else if (run.Fight.Done == 0)
            {
                blows.Frame(run.Fight, session.Pace, dt);
                presence.Frame(run.Fight);
            }
        }
    }
}
