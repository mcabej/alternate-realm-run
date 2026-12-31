using System;

namespace RealmRun
{
    /// <summary>What you have earned, as far as a run cares: the points you put in yourself, and the combos you carry.</summary>
    public sealed class Hunter
    {
        public const int MostPoints = 8, MostMoves = 4; // in one stat, and carried into a run

        public int Strength, Vitality, Senses;
        public ComboKind[] Moves = { ComboKind.Flurry, ComboKind.Launcher };

        public double Might => 1 + Strength * 0.05;  // scales what your hits, parries and combos take off
        public int ExtraLives => Vitality / 4;
        public double Eye => 1 + Senses * 0.04;      // scales the time you have to parry and to keep a combo on the beat
    }

    /// <summary>Levels. Every gate you run teaches you something, even if you fall, and every level is a point to spend.</summary>
    public static class Growth
    {
        public const int MostLevel = 1 + Hunter.MostPoints * 3;

        /// <summary>All the XP it takes to be this level.</summary>
        public static int XpFor(int level) => 30 * level * (level - 1);
        public static int LevelAt(int xp) { int level = 1; while (level < MostLevel && xp >= XpFor(level + 1)) level++; return level; }
    }
}
