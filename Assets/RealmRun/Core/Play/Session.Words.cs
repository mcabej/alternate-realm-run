using System;
using static RealmRun.Tuning;

namespace RealmRun
{
    /// <summary>What the game says: a word for what just happened, and the words on the screens.</summary>
    public sealed partial class Session
    {
        // ---------- What the screens say ----------
        public string GateWords // one short line
        {
            get
            {
                if (Shut)
                    return $"Beat the king of {In(locked - 1)} to open it";
                var t = Gates[Save.Gate];
                int best = Save.Paid(Save.Gate),
                    lives = t.Lives + Save.MakeHunter().ExtraLives;
                return $"{(Save.Level < t.For ? $"For level {t.For}. " : "")}{lives} {(lives == 1 ? "life" : "lives")}{(t.NoHeal ? ", none back" : "")}. {(best > 0 ? $"Best pay {best} of {t.Worth}" : $"Pays up to {t.Worth}")}";
            }
        }
        public string FirstStrikeWords =>
            Run.Fight != null ? "" : $"First strike {Math.Floor(Run.Tally.Charge / FullCharge * Run.Gate.First * 100 + 0.5)}%";
        public double NextPayTimes => PayTimes[Math.Min(PayTimes.Length, Run.Depth + 1) - 1];
        public string EndTitle =>
            Run.Mode != Mode.Win ? "You fell"
            : Gain.Rank >= 0 ? RankName(Gain.Rank)
            : $"{Run.Fight.Boss.Name} down";
        public string EndPay
        {
            get
            {
                if (Run.Mode == Mode.Win)
                    return $"{Run.BasePay} of {Run.Gate.Worth} coins";
                var boss = Run.Fight?.Boss;
                return boss != null
                    ? $"{boss.Name} at {Math.Ceiling(boss.Hp / boss.MaxHp * 100)}%"
                    : $"{Math.Min(100, Math.Floor(Run.You.D / Run.Course.End * 100 + 0.5))}% of the way";
            }
        }
        public string EndWords =>
            Run.Mode == Mode.Win
                ? $"{(Run.Pot != Run.BasePay ? $"That makes {Run.Pot} so far. " : "")}{(Gain.Opened >= 0 ? $"{Gates[Gain.Opened].Title} is open. " : "")}Take the coins now, or run {In(Math.Min(Gates.Length - 1, Run.Tier + 1))} for {NextPayTimes}× pay. Fall there and you lose the coins."
                : Run.Health.Why + (Run.Pot > 0 ? $" You lost {Run.Pot} coins." : "");
    }
}
