using static RealmRun.Tuning;

namespace RealmRun
{
    /// <summary>What a gate left you with. Everything but the coins is yours at once. Those can still be lost.</summary>
    public sealed class Gain
    {
        public readonly int Xp,
            Levels;

        /// <summary>The gate whose king gave you a new rank, or -1.</summary>
        public readonly int Rank = -1;

        /// <summary>The gate that has just opened, or -1.</summary>
        public readonly int Opened = -1;

        /// <summary>Nothing yet.</summary>
        internal Gain() { }

        /// <summary>Puts what this gate was good for, won or lost, in the save.</summary>
        internal static Gain PutIn(SaveData save, Report report) => new Gain(report, save);

        Gain(Report report, SaveData save)
        {
            int level = save.Level,
                rank = save.Rank,
                next = report.Gate + 1;
            Xp = report.Xp;
            save.xp += Xp;
            Levels = save.Level - level;
            if (!report.Won)
                return;
            save.Pays(report.Gate, report.Pay);
            if (save.Rank > rank)
                Rank = save.Rank;
            if (!report.First || next >= Gates.Length)
                return;
            Opened = next;
            save.Gate = next; // the menu moves on with you
        }
    }
}
