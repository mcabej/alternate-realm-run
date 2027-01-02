using System;

namespace RealmRun
{
    /// <summary>
    /// The notes your blade rings as you play well. Each cut and parry is a step higher than the last. After a few steps the climb starts
    /// again, one step above where it last began, so a long chain goes on rising without getting shrill. When the chain breaks it is back at
    /// the bottom.
    /// </summary>
    sealed class Climb
    {
        const int Steps = 6,
            Climbs = 6,
            Lowest = -12,
            Top = 12; // in semitones, from the D the blades were recorded at

        readonly Ears ears;
        Tally gate; // a new one begins at every gate
        int rung;

        public Climb(Ears ears) => this.ears = ears;

        public void Hear(Run run, GameEvent e)
        {
            if (run.Tally != gate)
            {
                gate = run.Tally;
                rung = 0;
            }
            switch (e.Kind)
            {
                case EventKind.Cut:
                    Ring(Cues.Ring, e.X);
                    break;
                case EventKind.Parry:
                    Ring(Cues.RingLong, e.X);
                    if (e.Flag)
                        ears.Say(Cues.Ring, 0, e.X, Top);
                    break;
                case EventKind.Hurt:
                case EventKind.Drop:
                    rung = 0;
                    break;
            }
        }

        // Of several cuts at once only the first is heard, so only that one is a step
        void Ring(Cue blade, double x)
        {
            if (ears.Say(blade, 0, x, Lowest + Scale.Above(Math.Min(rung / Steps, Climbs - 1) + rung % Steps)))
                rung++;
        }
    }
}
