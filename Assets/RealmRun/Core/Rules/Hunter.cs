using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>What you have earned, as far as a run cares: the points you put in yourself, the combos you carry, and what you have met.</summary>
    public sealed class Hunter
    {
        public const int MostPoints = 8,
            MostMoves = 4; // in one stat, and carried into a run

        public int Strength,
            Vitality,
            Senses;
        public ComboKind[] Moves = { ComboKind.Flurry, ComboKind.Launcher };

        /// <summary>The names of all the Advice you were ever given.</summary>
        public ISet<string> Told = new HashSet<string>();

        // scales what your hits, parries and combos take off
        public double Might => 1 + Strength * 0.05;
        public int ExtraLives => Vitality / 4;

        // scales the time you have to parry and to keep a combo on the beat
        public double Eye => 1 + Senses * 0.04;
    }

    /// <summary>Levels. Every gate you run teaches you something, even if you fall, and every level is a point to spend.</summary>
    public static class Growth
    {
        public const int MostLevel = 1 + Hunter.MostPoints * 3;

        /// <summary>All the XP it takes to be this level.</summary>
        public static int XpFor(int level) => 30 * level * (level - 1);

        public static int LevelAt(int xp)
        {
            int level = 1;
            while (level < MostLevel && xp >= XpFor(level + 1))
                level++;
            return level;
        }
    }
}
