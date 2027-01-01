using System;
using static RealmRun.FightTuning;
using static RealmRun.Maths;
using static RealmRun.Tuning;

namespace RealmRun
{
    /// <summary>
    /// The real fighters among the crowd. Their blows count: tap as one lands to parry it, and he is cut down without you slowing.
    /// A Duel strikes as he meets you. A Block catches your first cut, is thrown back down the hall and comes at you again.
    /// Everything is timed in seconds, so it feels the same at any speed.
    /// </summary>
    public sealed partial class Run
    {
        double lateTap,
            calm; // lateTap: he has only just hit you. calm: a second tap right after a parry is a nervous thumb

        /// <summary>Whose blow lands next, or nothing.</summary>
        public Mob Incoming
        {
            get
            {
                Mob best = null;
                for (int n = First; n < Course.Items.Count; n++)
                {
                    var i = Course.Items[n];
                    if (i.D - You.D > 60)
                        break;
                    if (i is Mob m && !m.Done && m.Coming && (best == null || m.Due < best.Due))
                        best = m;
                }
                return best;
            }
        }

        double LastDue()
        {
            double last = -9;
            for (int n = First; n < Course.Items.Count; n++)
            {
                var i = Course.Items[n];
                if (i.D - You.D > 60)
                    break;
                if (i is Mob m && !m.Done && m.Coming)
                    last = Math.Max(last, m.Due);
            }
            return last;
        }

        // Nothing else to deal with between these two spots, so a duel never asks for a jump and a parry at once
        bool Open(double from, double to)
        {
            if (You.Y > 0.3 && You.Grounded || You.Wall != 0 || You.Carried)
                return false;
            foreach (var p in Course.Pits)
                if (p.D < to && p.D + p.Len > from)
                    return false;
            foreach (var k in Course.Decks)
                if (k.D < to && k.D + k.Len > from)
                    return false;
            for (int n = First; n < Course.Items.Count; n++)
            {
                var i = Course.Items[n];
                if (i.D > to + 12)
                    break;
                if (!i.Done && i.Busy(this, from, to))
                    return false;
            }
            return true;
        }

        // He picks his moment. If the road is not clear by then he is only one of the crowd
        void Engage(Mob i, double away)
        {
            double due = (away - 1) / (You.Speed + 6);
            if (due > 1.3 || away < 3)
                return;
            due = Math.Max(due, LastDue() + Gate.Every);
            if (due > 2.4 || !Open(You.D + You.Speed * (due - 0.35), Math.Max(i.D, You.D + You.Speed * (due + 0.3))))
            {
                i.Mood = Mood.Rush;
                return;
            }
            i.Coming = true;
            i.Due = i.Span = due;
            i.Close = (away - 1) / due;
            i.Raise = 1;
        }

        // Steel on steel. He is thrown back ahead of you and comes again
        internal bool Clash(Mob i)
        {
            double due = Math.Max(Gate.Rebound, LastDue() + Gate.Every);
            if (i.Bounced || Health.Safe > 0 || !Open(You.D + 2, You.D + You.Speed * (due + 0.35) + 5))
                return false;
            i.Bounced = i.Coming = true;
            i.Due = i.Span = due;
            You.Speed *= 0.86;
            Tally.KeepChain(0.6);
            Moment.Freeze = 0.075;
            Moment.OtherSide();
            Moment.Add(
                new GameEvent
                {
                    Kind = EventKind.Clash,
                    X = i.X,
                    Y = i.Y,
                    Z = i.D - You.D,
                }
            );
            return true;
        }

        void StepDuel(Mob i, double dt)
        {
            if (i.Beaten > 0) // parried: he reels in front of you, and your blade comes round
            {
                i.Beaten -= dt;
                i.D = You.D + 1.1 + (1 - Math.Max(0, i.Beaten) / Riposte) * 0.8;
                i.X += Clamp(You.X - i.X, -3 * dt, 3 * dt);
                if (i.Beaten <= 0)
                {
                    Moment.Freeze = 0.05;
                    Cut(i, true);
                }
                return;
            }
            i.Due -= dt;
            double left = Math.Max(0, i.Due);
            i.D = You.D + (i.Bounced ? 1.1 + 4.6 * Math.Sin(Math.PI * Math.Pow(1 - left / i.Span, 0.8)) : 1 + i.Close * left);
            // he follows you until he commits
            if (i.Due > 0.1)
            {
                double follow = i.Bounced ? 12 : 9;
                i.X = Clamp(i.X + Clamp(You.X - i.X, -follow * dt, follow * dt), -HalfWidth + 0.4, HalfWidth - 0.4);
            }
            if (i.Due < SwingTime)
                i.Swung = Clamp(1 - i.Due / SwingTime, 0.01, 1);
            if (i.Due > -LateBy)
                return;
            i.Coming = false;
            i.Swung = 1;
            i.Past = true; // it lands, and he is behind you
            if (Math.Abs(i.X - You.X) < 1.4 && Math.Abs(You.Y - i.Y) < 1.3 && Health.Hurt(BlowKind.Cut))
            {
                Tally.AddBlow(false);
                lateTap = 0.2;
            }
        }

        // A little kinder than in a fight, because you are steering as well. Never so wide that hammering away works
        double RunWindow => Math.Min(0.33, ParryWindow * 1.3);

        // A tap on the run. With nobody striking it does nothing, so putting your thumb down to steer is always safe
        void TapOnRun()
        {
            if (Course.Asleep || calm > 0)
                return;
            var i = Incoming;
            if (i == null || i.Due > Spoil)
            {
                if (lateTap > 0)
                {
                    lateTap = 0;
                    Moment.Say(EventKind.Late);
                }
                return;
            }
            if (i.Early < 2 && i.Due <= RunWindow * (i.Early > 0 ? 0.45 : 1))
            {
                bool perfect = Math.Abs(i.Due) < PerfectWindow;
                i.Coming = false;
                i.Beaten = Riposte;
                i.Swung = 1;
                calm = 0.16;
                Moment.OtherSide();
                Moment.Freeze = perfect ? 0.11 : 0.06;
                Tally.AddCharge(perfect ? 8 : 4);
                Tally.AddBlow(true);
                Moment.Add(
                    new GameEvent
                    {
                        Kind = EventKind.Parry,
                        X = i.X,
                        Y = i.Y,
                        Z = i.D - You.D,
                        Flag = perfect,
                    }
                );
                return;
            }
            i.Early++;
            Moment.Say(EventKind.Early);
        }
    }
}
