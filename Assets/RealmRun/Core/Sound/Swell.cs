using System;

namespace RealmRun
{
    /// <summary>How far the music has opened up: thin without a chain, fuller with every cut and parry of one, and never louder than it was mixed, so a swing stays as easy to hear.</summary>
    static class Swell
    {
        const double Full = 20; // the chain at which everything is in

        /// <summary>How loud the tune and the drums of whatever is on should be, as factors.</summary>
        public static (double tune, double drums) Parts(Run run)
        {
            double open = Math.Sqrt(Math.Min(1, run.Tally.Chain / Full)); // the first few count most
            var boss = run.Fight?.Boss;
            if (boss != null && boss.Stage > 0)
                return Between(-3, 0, -3, 0, open);
            if (boss != null)
                return Between(-6, -4, -5, -2.5, open);
            return run.Fight != null ? Between(-8, -5, -4, 0, open) : Between(-4, 0, -12, 0, open);
        }

        // All in decibels, from a closed one to an open one
        static (double, double) Between(double tune, double tuneOpen, double drums, double drumsOpen, double open) =>
            (Mixer.Gain(tune + (tuneOpen - tune) * open), Mixer.Gain(drums + (drumsOpen - drums) * open));
    }
}
