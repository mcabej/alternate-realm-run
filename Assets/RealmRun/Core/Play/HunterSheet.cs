using System;
using static RealmRun.Tuning;

namespace RealmRun
{
    /// <summary>The hunter between runs: where the points of every level go, and what that screen says.</summary>
    public sealed class HunterSheet
    {
        readonly SaveData save;
        readonly Action changed;

        /// <summary>changed: called when points were spent or taken back.</summary>
        internal HunterSheet(SaveData save, Action changed)
        {
            this.save = save;
            this.changed = changed;
        }

        public void Raise(Stat s)
        {
            if (!save.CanRaise(s))
                return;
            if (s == Stat.Strength)
                save.strength++;
            else if (s == Stat.Vitality)
                save.vitality++;
            else
                save.senses++;
            changed();
        }

        public void TakeBack()
        {
            save.strength = save.vitality = save.senses = 0;
            changed();
        }

        public string Title => $"{Ranks.Hunter(save.Rank)}, level {save.Level}";
        public string NextGoal =>
            save.Rank + 1 < Gates.Length
                ? $"Next rank: beat the king of {Ranks.Gate(save.Rank + 1)}."
                : "Every king has fallen. How deep can you go?";
        public double LevelPart =>
            save.Level >= Growth.MostLevel
                ? 1
                : (double)(save.xp - Growth.XpFor(save.Level)) / (Growth.XpFor(save.Level + 1) - Growth.XpFor(save.Level));
        public string XpWords =>
            save.Level >= Growth.MostLevel ? "Highest level" : $"{Growth.XpFor(save.Level + 1) - save.xp} XP to level {save.Level + 1}";
        public string PointWords =>
            save.Points > 0 ? $"{Points(save.Points)} to spend"
            : save.Level < Growth.MostLevel ? "Each level gives you a point to spend."
            : "Every point is spent.";

        internal static string Points(int n) => n == 1 ? "1 point" : n + " points";

        public string StatWords(Stat s)
        {
            var h = save.MakeHunter();
            int left = 4 - save.vitality % 4;
            switch (s)
            {
                case Stat.Strength:
                    return $"Hits and combos do {Math.Round(h.Might * 100 - 100)}% more";
                case Stat.Vitality:
                    return (h.ExtraLives > 0 ? $"{h.ExtraLives} more {(h.ExtraLives == 1 ? "life" : "lives")}" : "No extra lives yet")
                        + (save.vitality < Hunter.MostPoints ? $", next in {Points(left)}" : "");
                default:
                    return $"{Math.Round(h.Eye * 100 - 100)}% longer to parry and to stay on the beat";
            }
        }
    }
}
