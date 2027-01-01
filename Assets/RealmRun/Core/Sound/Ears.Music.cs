using System;
using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>How loud everything is, and the music.</summary>
    public sealed partial class Ears
    {
        // ---------- How loud everything is ----------
        void Levels(Run run, Fight f, bool live, double going, double dt)
        {
            duck *= Math.Exp(-dt * 2.3 / duckTime);
            if (duck > -0.05)
                duck = 0;
            var s = session.Save;
            double sound = s.soundOff ? 0 : 1;
            for (int b = 0; b < Buses.Length; b++)
                Buses[b] = sound * Mixer.Gain(Mixer.Master + Mixer.Mix[b] + duck * Mixer.Gives[b]);
            bool menu = run == null;
            double fast = live && f == null && run.Active ? Clamp((run.You.Speed - 9) / 13, 0, 1) : 0;
            // from one realm into another the old air goes before the new one comes
            string around = run?.Realm.Sound.Around ?? Menu;
            if (around != Around && loops[(int)Loop.Around] < 0.01)
                Around = around;
            Ease(
                Loop.Around,
                around != Around ? 0
                    : menu ? 0.5
                    : !live ? 0.35
                    : f != null ? 0.8
                    : 1,
                around != Around ? 0.1 : 0.5,
                dt
            );
            Ease(Loop.Wind, live && f == null ? (0.15 + 0.85 * fast * fast) * (run.You.Grounded ? 1 : 1.25) : 0, 0.3, dt);
            Ease(Loop.Saw, live ? sawNear : 0, 0.08, dt);
            Ease(
                Loop.Portal,
                menu
                    ? session.Page == Page.Menu
                        ? 0.8 + going
                        : 0.35
                    : 0,
                0.4,
                dt
            );
            Ease(Loop.Heart, live && run.Active && run.Health.Lives == 1 && run.Health.Max > 1 ? 1 : 0, 0.3, dt);
            for (int l = 0; l < loops.Length; l++)
                Loops[l] = sound * loops[l] * Mixer.Gain(Mixer.Master + Mixer.LoopMix + duck * Mixer.LoopsGive);
            hush = session.Paused ? Math.Max(-10, hush - dt * 50) : Math.Min(0, hush + dt * 25);
            Music = s.musicOff ? 0 : Mixer.Gain(Mixer.Master + duck * Mixer.MusicGives + hush);
        }

        void Ease(Loop l, double to, double slow, double dt) => loops[(int)l] += (to - loops[(int)l]) * (1 - Math.Exp(-dt / slow));

        // ---------- The music ----------
        double over,
            drums; // over: seconds since the gate was won or lost

        void Conduct(Run run, Fight f, double going, double now, double dt, Func<Song, bool> ready)
        {
            Song want = Song.Menu;
            double fade = 1.2,
                first = 1 - going,
                second = 0;
            over = run != null && !run.Active ? over + dt : 0;
            if (run != null && run.Active)
            {
                drums += (Clamp(run.Tally.Chain / 14.0, 0, 1) - drums) * (1 - Math.Exp(-dt / 1.5)); // the drums come in with your chain
                if (f?.Boss != null)
                {
                    bool final = f.Boss.LastStage;
                    want = final ? Song.Last : Song.King;
                    fade = 0.25;
                    first = final ? 1 : Mixer.Gain(f.Boss.Stage == 0 ? -4 : 0);
                    second = Mixer.Gain(f.Boss.Stage == 0 ? -2.5 : 0);
                    if (f.Done != 0)
                    {
                        want = Song.None;
                        fade = 0.5;
                    }
                }
                else
                {
                    want = Song.Run;
                    fade = 0.35;
                    first = Mixer.Gain(f != null ? -5 : 0);
                    second = f != null ? 1 : Mixer.Gain(-9 + 9 * drums);
                }
            }
            else if (run != null) // let him fall in silence, then say how it ended
            {
                bool won = run.Mode == Mode.Win;
                double wait = won ? 0.5 : 0.7;
                first = 1;
                if (over < wait)
                {
                    want = Song.None;
                    fade = 0.5;
                }
                else if (over < wait + (won ? 9.5 : 7.5))
                {
                    want = won ? Song.Win : Song.Lose;
                    fade = 0.03;
                }
                else
                {
                    want = Song.Menu;
                    fade = 3;
                    first = 0.6;
                }
            }
            if (run == null || !run.Active)
                drums = 0;
            Band.Frame(now, dt, want, fade, first, second, ready);
            // a blow on the drums carries one over into the other
            foreach (var s in Band.Starts)
                if (s.Song == Song.Last && s.From > 0 && Band.IsOn(Song.King))
                    Say(Cues.Fight, -3, delay: s.At - now);
        }

        /// <summary>Whether a song is on or may be wanted soon, so it should be loaded.</summary>
        public bool Needs(Song s)
        {
            if (Band.IsOn(s))
                return true;
            var run = session.Run;
            double far = run != null && run.Course.End > 0 ? run.You.D / run.Course.End : 0;
            switch (s)
            {
                case Song.Menu:
                    return run == null || !run.Active;
                case Song.Run:
                    return run == null || run.Fight?.Boss == null;
                case Song.King:
                    return run != null && run.Active && far > 0.4 && run.Fight?.Boss?.LastStage != true;
                case Song.Last:
                    return run != null && run.Active && far > 0.9;
                case Song.Win:
                    return run != null && (run.Mode == Mode.Win || run.Active && far > 0.9);
                case Song.Lose:
                    return run != null && run.Mode != Mode.Win;
                default:
                    return false;
            }
        }
    }
}
