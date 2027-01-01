using System;
using static RealmRun.Tuning;

namespace RealmRun
{
    /// <summary>Pay and XP, for cutting the crowd, answering blows and staying unhurt.</summary>
    public sealed partial class Run
    {
        int WorkOutPay()
        {
            BasePay = Gate.Worth / 5 * Tally.Fifths(Course.Crowd);
            return (int)(BasePay * PayTimes[Math.Min(PayTimes.Length, Depth) - 1] * (Gear.Has(Power.Greed) ? 2 : 1));
        }

        /// <summary>What this gate has taught you. Falling still teaches you something, more the further you got.</summary>
        public int Xp => (int)(Gate.Xp * (won ? 0.6 + Tally.Points(Course.Crowd) * 0.004 : 0.4 * Math.Min(1, You.D / Course.End)));

        internal void Cut(Mob i, bool free = false)
        {
            i.Done = true;
            i.Coming = false;
            Tally.AddCut();
            if (!free)
                Moment.Freeze = 0.028;
            Moment.Add(
                new GameEvent
                {
                    Kind = EventKind.Cut,
                    X = i.X,
                    Y = i.Y,
                    Z = i.D,
                    Mob = i,
                    Flag = i.Swung > 0,
                }
            );
            if (Gear.Has(Power.Blood) && Tally.Chain % 25 == 0)
                Health.Heal();
            if (free || !Gear.Has(Power.Bounce) || ++ricochet % 3 != 0)
                return;
            foreach (var o in Course.Items)
                if (o is Mob m && !m.Done && m.D > You.D + 1 && m.D < You.D + 16)
                {
                    Cut(m, true);
                    break;
                }
        }
    }
}
