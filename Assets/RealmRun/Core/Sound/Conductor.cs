using System;
using System.Collections.Generic;
using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>Which song is on, and how loud each part of it is: with your chain, with the stages of a king, and with how it ended.</summary>
    public sealed class Conductor
    {
        public readonly Band Band = new Band();

        readonly Session session;
        readonly Ears ears;
        double over,
            drums; // over: seconds since the gate was won or lost

        internal Conductor(Session session, Ears ears)
        {
            this.session = session;
            this.ears = ears;
        }

        /// <summary>going: 0 to 1 while he runs into the gate on the menu. now: the sound card's clock. ready: whether a song is loaded.</summary>
        internal void Frame(double going, double now, double dt, Func<Song, bool> ready)
        {
            var run = session.Run;
            var f = run?.Fight;
            Song want = Songs.Menu;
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
                    want = final ? run.Realm.Sound.Last : run.Realm.Sound.King;
                    fade = 0.25;
                    first = final ? 1 : Mixer.Gain(f.Boss.Stage == 0 ? -4 : 0);
                    second = Mixer.Gain(f.Boss.Stage == 0 ? -2.5 : 0);
                    if (f.Done != 0)
                    {
                        want = null;
                        fade = 0.5;
                    }
                }
                else
                {
                    want = run.Realm.Sound.Run;
                    fade = 0.35;
                    first = Mixer.Gain(f != null ? -5 : 0);
                    second = f != null ? 1 : Mixer.Gain(-9 + 9 * drums);
                }
                if (Trials.SoundOfAChain.On)
                    (first, second) = Swell.Parts(run);
            }
            else if (run != null) // let him fall in silence, then say how it ended
            {
                bool won = run.Mode == Mode.Win;
                double wait = won ? 0.5 : 0.7;
                first = 1;
                if (over < wait)
                {
                    want = null;
                    fade = 0.5;
                }
                else if (over < wait + (won ? 9.5 : 7.5))
                {
                    want = won ? Songs.Win : Songs.Lose;
                    fade = 0.03;
                }
                else
                {
                    want = Songs.Menu;
                    fade = 3;
                    first = 0.6;
                }
            }
            if (run == null || !run.Active)
                drums = 0;
            Band.Frame(now, dt, want, fade, first, second, ready);
            // a blow on the drums carries one over into the other
            foreach (var s in Band.Starts)
                if (s.Part == 0 && s.Song.After != null && s.From > 0 && Band.IsOn(s.Song.After))
                    ears.Say(Cues.Fight, -3, delay: s.At - now);
        }

        /// <summary>Puts in the songs that may be wanted soon, so they should be loaded.</summary>
        public void Coming(ISet<Song> songs)
        {
            var run = session.Run;
            var realm = (run?.Realm ?? session.Behind).Sound;
            bool playing = run != null && run.Active;
            double far = run != null && run.Course.End > 0 ? run.You.D / run.Course.End : 0;
            if (!playing)
                songs.Add(Songs.Menu);
            if (run?.Fight?.Boss == null)
                songs.Add(realm.Run);
            if (playing && far > 0.4 && run.Fight?.Boss?.LastStage != true)
                songs.Add(realm.King);
            if (playing && far > 0.9)
                songs.Add(realm.Last);
            if (run != null && (run.Mode == Mode.Win || playing && far > 0.9))
                songs.Add(Songs.Win);
            if (run != null && run.Mode != Mode.Win)
                songs.Add(Songs.Lose);
        }
    }
}
