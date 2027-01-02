using System;
using static RealmRun.Tuning;

namespace RealmRun
{
    /// <summary>What the end screen says of a gate.</summary>
    public sealed class EndWords
    {
        readonly Run run;
        readonly Gain gain;
        readonly SaveData save;

        public EndWords(Run run, Gain gain, SaveData save)
        {
            this.run = run;
            this.gain = gain;
            this.save = save;
        }

        public string Title =>
            run.Mode != Mode.Win ? "You fell"
            : gain.Rank >= 0 ? Ranks.Hunter(gain.Rank)
            : $"{run.Fight.Boss.Name} down";

        public string Pay
        {
            get
            {
                if (run.Mode == Mode.Win)
                    return $"{run.BasePay} of {run.Gate.Worth} coins";
                var boss = run.Fight?.Boss;
                return boss != null
                    ? $"{boss.Name} at {Math.Ceiling(boss.Hp / boss.MaxHp * 100)}%"
                    : $"{Math.Min(100, Math.Floor(run.You.D / run.Course.End * 100 + 0.5))}% of the way";
            }
        }

        public string Gained
        {
            get
            {
                string s = $"+{gain.Xp} XP";
                if (gain.Levels > 0)
                    s += $", now level {save.Level}";
                if (save.Points > 0)
                    s += $". {HunterSheet.Points(save.Points)} to spend";
                return s;
            }
        }

        /// <summary>How many times the pay the next gate is worth if you go deeper.</summary>
        public double NextPayTimes => PayTimes[Math.Min(PayTimes.Length, run.Depth + 1) - 1];

        /// <summary>What there is to choose between now, or why you fell.</summary>
        public string Story =>
            run.Mode == Mode.Win
                ? $"{(run.Pot != run.BasePay ? $"That makes {run.Pot} so far. " : "")}{(gain.Opened >= 0 ? $"{Gates[gain.Opened].Title} is open. " : "")}Take the coins now, or run {Ranks.Gate(Math.Min(Gates.Length - 1, run.Tier + 1))} for {NextPayTimes}× pay. Fall there and you lose the coins."
                : run.Health.Why + (run.Pot > 0 ? $" You lost {run.Pot} coins." : "");
    }
}
