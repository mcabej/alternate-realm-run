using System;

namespace RealmRun
{
    /// <summary>
    /// The notes your blade rings as you play well. Every cut and parry of a chain is a step higher than the last. After a few steps the climb
    /// starts again, one step above where it last began, so a long chain goes on rising without getting shrill. When the chain breaks it is back at the bottom.
    /// </summary>
    sealed class Climb
    {
        const int Steps = 6,
            Climbs = 6,
            Lowest = -12; // in semitones, from the D the blades were recorded at

        readonly Ears ears;

        public Climb(Ears ears) => this.ears = ears;

        public void Hear(Run run, GameEvent e)
        {
            double note = Note(run.Tally.Chain);
            switch (e.Kind)
            {
                case EventKind.Cut:
                    ears.Say(Cues.Ring, 0, e.X, note);
                    break;
                case EventKind.Parry:
                    ears.Say(Cues.RingLong, 0, e.X, note);
                    if (e.Flag)
                        ears.Say(Cues.Ring, 0, e.X, note + 12);
                    break;
            }
        }

        /// <summary>In semitones from the D the blades were recorded at.</summary>
        internal static double Note(int chain)
        {
            int before = Math.Max(0, chain - 1);
            return Lowest + Scale.Above(Math.Min(before / Steps, Climbs - 1) + before % Steps);
        }
    }
}
