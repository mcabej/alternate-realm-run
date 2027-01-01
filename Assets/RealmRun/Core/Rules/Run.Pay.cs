using System;
using static RealmRun.Tuning;

namespace RealmRun
{
    /// <summary>Pay and XP, for cutting the crowd, answering blows and staying unhurt.</summary>
    public sealed partial class Run
    {
        // ---------- Pay: up to what the gate is worth, for cutting the crowd, answering blows and staying unhurt ----------
        double Score =>
            40 * Math.Min(1, Cuts / Math.Max(1, Course.Crowd * 0.65))
            + 35 * (Blows > 0 ? (double)Answered / Blows : 1)
            + 25 * Math.Max(0, 1 - Hits / 4.0);

        int WorkOutPay()
        {
            double n = Score;
            BasePay =
                Gate.Worth
                / 5
                * (
                    n >= 88 ? 5
                    : n >= 74 ? 4
                    : n >= 58 ? 3
                    : n >= 42 ? 2
                    : 1
                );
            return (int)(BasePay * PayTimes[Math.Min(PayTimes.Length, Depth) - 1] * (Gear.Has(Power.Greed) ? 2 : 1));
        }

        /// <summary>What this gate has taught you. Falling still teaches you something, more the further you got.</summary>
        public int Xp => (int)(Gate.Xp * (Mode == Mode.Win ? 0.6 + Score * 0.004 : 0.4 * Math.Min(1, You.D / Course.End)));

        internal void Cut(Mob i, bool free = false)
        {
            i.Done = true;
            i.Coming = false;
            Cuts++;
            Chain++;
            BestChain = Math.Max(BestChain, Chain);
            ChainLeft = ChainTime;
            Charge = Math.Min(FullCharge, Charge + 3.2 + Math.Min(4, Chain / 10.0));
            if (!free)
                Freeze = 0.028;
            Events.Add(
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
            if (Gear.Has(Power.Blood) && Chain % 25 == 0 && Lives < MaxLives)
            {
                Lives++;
                Say(EventKind.Life);
            }
            if (free || !Gear.Has(Power.Bounce) || ++ricochet % 3 != 0)
                return;
            foreach (var o in Course.Items)
                if (o is Mob m && !m.Done && m.D > You.D + 1 && m.D < You.D + 16)
                {
                    Cut(m, true);
                    break;
                }
        }

        // in the order of BlowKind
        static readonly string[] byBlow =
        {
            "You were cut. Tap just as the blow lands to parry it.",
            "A low red blow caught you. Flick up to jump it.",
            "A high red blow caught you. Flick down to slide under it.",
            "A slam caught you. Drag off the red floor.",
        };

        bool Hurt(BlowKind blow) => Hurt(byBlow[(int)blow]);

        /// <summary>You lose a life, unless you have only just lost one. why: what the end screen says if it was the last.</summary>
        internal bool Hurt(string why)
        {
            if (Safe > 0 || You.Carried)
                return false;
            LoseLife(why);
            return true;
        }

        void LoseLife(string why)
        {
            Lives--;
            Hits++;
            Chain = 0;
            ChainLeft = 0;
            Safe = Gate.Mercy;
            Slowed = 1;
            Freeze = 0.09;
            Events.Add(new GameEvent { Kind = EventKind.Hurt, Why = why });
            if (Lives <= 0)
            {
                Mode = Mode.Lose;
                Why = why;
                Say(EventKind.Lose);
            }
        }
    }
}
