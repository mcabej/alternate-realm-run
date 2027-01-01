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
        public Item Incoming
        {
            get
            {
                Item best = null;
                for (int n = First; n < Items.Count; n++)
                {
                    var i = Items[n];
                    if (i.D - D > 60)
                        break;
                    if (!i.Done && i.Coming && (best == null || i.Due < best.Due))
                        best = i;
                }
                return best;
            }
        }

        double LastDue()
        {
            double last = -9;
            for (int n = First; n < Items.Count; n++)
            {
                var i = Items[n];
                if (i.D - D > 60)
                    break;
                if (!i.Done && i.Coming)
                    last = Math.Max(last, i.Due);
            }
            return last;
        }

        // Nothing else to deal with between these two spots, so a duel never asks for a jump and a parry at once
        bool Open(double from, double to)
        {
            if (Y > 0.3 && Grounded || Wall != 0 || Carry != 0)
                return false;
            foreach (var p in Pits)
                if (p.D < to && p.D + p.Len > from)
                    return false;
            foreach (var k in Decks)
                if (k.D < to && k.D + k.Len > from)
                    return false;
            for (int n = First; n < Items.Count; n++)
            {
                var i = Items[n];
                if (i.D > to + 12)
                    break;
                if (i.Done)
                    continue;
                bool there = i.D < to && i.D + i.Len > from;
                switch (i.Kind)
                {
                    case ItemKind.Enemy:
                        if (there && i.Mood == Mood.Strike && Math.Abs(i.X - X) < 2.4)
                            return false;
                        break;
                    case ItemKind.Shield:
                        if (there && Math.Abs(i.X - X) < 1.8)
                            return false;
                        break;
                    case ItemKind.Lancer:
                        // he comes to meet you
                        if (i.D > from && i.D < to + 12)
                            return false;
                        break;
                    case ItemKind.Climber:
                        break;
                    default:
                        if (there)
                            return false;
                        break;
                }
            }
            return true;
        }

        // He picks his moment. If the road is not clear by then he is only one of the crowd
        void Engage(Item i, double away)
        {
            double due = (away - 1) / (Speed + 6);
            if (due > 1.3 || away < 3)
                return;
            due = Math.Max(due, LastDue() + Gate.Every);
            if (due > 2.4 || !Open(D + Speed * (due - 0.35), Math.Max(i.D, D + Speed * (due + 0.3))))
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
        bool Clash(Item i)
        {
            double due = Math.Max(Gate.Rebound, LastDue() + Gate.Every);
            if (i.Bounced || Safe > 0 || !Open(D + 2, D + Speed * (due + 0.35) + 5))
                return false;
            i.Bounced = i.Coming = true;
            i.Due = i.Span = due;
            Speed *= 0.86;
            ChainLeft = Math.Max(ChainLeft, ChainTime * 0.6);
            Freeze = 0.075;
            SwingSide = -SwingSide;
            Events.Add(
                new GameEvent
                {
                    Kind = EventKind.Clash,
                    X = i.X,
                    Y = i.Y,
                    Z = i.D - D,
                }
            );
            return true;
        }

        void StepDuel(Item i, double dt)
        {
            if (i.Beaten > 0) // parried: he reels in front of you, and your blade comes round
            {
                i.Beaten -= dt;
                i.D = D + 1.1 + (1 - Math.Max(0, i.Beaten) / Riposte) * 0.8;
                i.X += Clamp(X - i.X, -3 * dt, 3 * dt);
                if (i.Beaten <= 0)
                {
                    Freeze = 0.05;
                    Cut(i, true);
                }
                return;
            }
            i.Due -= dt;
            double left = Math.Max(0, i.Due);
            i.D = D + (i.Bounced ? 1.1 + 4.6 * Math.Sin(Math.PI * Math.Pow(1 - left / i.Span, 0.8)) : 1 + i.Close * left);
            // he follows you until he commits
            if (i.Due > 0.1)
            {
                double follow = i.Bounced ? 12 : 9;
                i.X = Clamp(i.X + Clamp(X - i.X, -follow * dt, follow * dt), -HalfWidth + 0.4, HalfWidth - 0.4);
            }
            if (i.Due < SwingTime)
                i.Swung = Clamp(1 - i.Due / SwingTime, 0.01, 1);
            if (i.Due > -LateBy)
                return;
            i.Coming = false;
            i.Swung = 1;
            i.Past = true; // it lands, and he is behind you
            if (Math.Abs(i.X - X) < 1.4 && Math.Abs(Y - i.Y) < 1.3 && Hurt(HurtBy.CutBlow))
            {
                Blows++;
                lateTap = 0.2;
            }
        }

        // A little kinder than in a fight, because you are steering as well. Never so wide that hammering away works
        double RunWindow => Math.Min(0.33, ParryWindow * 1.3);

        // A tap on the run. With nobody striking it does nothing, so putting your thumb down to steer is always safe
        void TapOnRun()
        {
            if (!Lively || calm > 0)
                return;
            var i = Incoming;
            if (i == null || i.Due > Spoil)
            {
                if (lateTap > 0)
                {
                    lateTap = 0;
                    Say(EventKind.Late);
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
                SwingSide = -SwingSide;
                Freeze = perfect ? 0.11 : 0.06;
                Charge = Math.Min(FullCharge, Charge + (perfect ? 8 : 4));
                Answer();
                Events.Add(
                    new GameEvent
                    {
                        Kind = EventKind.Parry,
                        X = i.X,
                        Y = i.Y,
                        Z = i.D - D,
                        Flag = perfect,
                    }
                );
                return;
            }
            i.Early++;
            Say(EventKind.Early);
        }
    }
}
