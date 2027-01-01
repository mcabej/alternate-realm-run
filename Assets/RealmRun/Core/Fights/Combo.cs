using System;
using static RealmRun.FightTuning;

namespace RealmRun
{
    // Sharp: every flick on the beat so far
    public sealed class Combo
    {
        public Foe Foe;
        public string Keys = "";
        public double Time,
            Left = BrokenTime;
        public bool Sharp = true;

        public static string SwapSides(string keys) => keys.Replace('l', '*').Replace('r', 'l').Replace('*', 'r');

        /// <summary>Whether these flicks could still turn into this combo.</summary>
        public static bool Fits(ComboKind k, string keys)
        {
            string all = FightTuning.Of(k).Keys;
            return all.StartsWith(keys, StringComparison.Ordinal) || SwapSides(all).StartsWith(keys, StringComparison.Ordinal);
        }
    }
}
