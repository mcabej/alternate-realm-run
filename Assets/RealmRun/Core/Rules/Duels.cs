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
    public sealed class Duels
    {
        static readonly Advice blocked = new Advice("clash", "He blocked you. Tap as he strikes back", turn: 90),
            strikes = new Advice("duel", "He strikes back. Tap as his blade lands to parry", turn: 100);

        readonly Course course;
        readonly Runner you;
        readonly GateTuning gate;
        readonly Reflexes reflexes;
        readonly Cutter cutter;
        readonly Tally tally;
        readonly Health health;
        readonly Moment moment;
        double lateTap,
            calm; // lateTap: he has only just hit you. calm: a second tap right after a parry is a nervous thumb

        internal Duels(
            Course course,
            Runner you,
            GateTuning gate,
            Reflexes reflexes,
            Cutter cutter,
            Tally tally,
            Health health,
            Moment moment
        )
        {
            this.course = course;
            this.you = you;
            this.gate = gate;
            this.reflexes = reflexes;
            this.cutter = cutter;
            this.tally = tally;
            this.health = health;
            this.moment = moment;
        }

        internal void Pass(double dt)
        {
            lateTap = Math.Max(0, lateTap - dt);
            calm = Math.Max(0, calm - dt);
        }

        /// <summary>Whose blow lands next, or nothing.</summary>
        public Mob Incoming
        {
            get
            {
                Mob best = null;
                for (int n = course.First; n < course.Items.Count; n++)
                {
                    var i = course.Items[n];
                    if (i.D - you.D > 60)
                        break;
                    if (i is Mob m && !m.Done && m.Coming && (best == null || m.Due < best.Due))
                        best = m;
                }
                return best;
            }
        }

        /// <summary>What you need to know at this moment. Null if nothing.</summary>
        internal Advice Advice
        {
            get
            {
                var i = Incoming;
                return i == null || i.Due >= 0.8 ? null
                    : i.Bounced ? blocked
                    : strikes;
            }
        }

        double LastDue()
        {
            double last = -9;
            for (int n = course.First; n < course.Items.Count; n++)
            {
                var i = course.Items[n];
                if (i.D - you.D > 60)
                    break;
                if (i is Mob m && !m.Done && m.Coming)
                    last = Math.Max(last, m.Due);
            }
            return last;
        }

        // Nothing else to deal with between these two spots, so a duel never asks for a jump and a parry at once
        bool Open(double from, double to)
        {
            if (you.Y > 0.3 && you.Grounded || you.Wall != 0 || you.Carried)
                return false;
            foreach (var p in course.Pits)
                if (p.D < to && p.D + p.Len > from)
                    return false;
            foreach (var k in course.Decks)
                if (k.D < to && k.D + k.Len > from)
                    return false;
            for (int n = course.First; n < course.Items.Count; n++)
            {
                var i = course.Items[n];
                if (i.D > to + 12)
                    break;
                if (!i.Done && i.Busy(you, from, to))
                    return false;
            }
            return true;
        }

        /// <summary>He picks his moment. If the road is not clear by then he is only one of the crowd.</summary>
        internal void Engage(Mob i, double away)
        {
            double due = (away - 1) / (you.Speed + 6);
            if (due > 1.3 || away < 3)
                return;
            due = Math.Max(due, LastDue() + gate.Every);
            if (due > 2.4 || !Open(you.D + you.Speed * (due - 0.35), Math.Max(i.D, you.D + you.Speed * (due + 0.3))))
            {
                i.Mood = Mood.Rush;
                return;
            }
            i.Coming = true;
            i.Due = i.Span = due;
            i.Close = (away - 1) / due;
            i.Raise = 1;
        }

        /// <summary>Steel on steel: he is thrown back ahead of you and comes again. False if he cannot.</summary>
        internal bool Clash(Mob i)
        {
            double due = Math.Max(gate.Rebound, LastDue() + gate.Every);
            if (i.Bounced || health.Safe > 0 || !Open(you.D + 2, you.D + you.Speed * (due + 0.35) + 5))
                return false;
            i.Bounced = i.Coming = true;
            i.Due = i.Span = due;
            you.Speed *= 0.86;
            tally.KeepChain(0.6);
            moment.Freeze = 0.075;
            moment.OtherSide();
            moment.Add(
                new GameEvent
                {
                    Kind = EventKind.Clash,
                    X = i.X,
                    Y = i.Y,
                    Z = i.D - you.D,
                }
            );
            return true;
        }

        internal void Step(Mob i, double dt)
        {
            if (i.Beaten > 0) // parried: he reels in front of you, and your blade comes round
            {
                i.Beaten -= dt;
                i.D = you.D + 1.1 + (1 - Math.Max(0, i.Beaten) / Riposte) * 0.8;
                i.X += Clamp(you.X - i.X, -3 * dt, 3 * dt);
                if (i.Beaten <= 0)
                {
                    moment.Freeze = 0.05;
                    cutter.Cut(i, true);
                }
                return;
            }
            i.Due -= dt;
            double left = Math.Max(0, i.Due);
            i.D = you.D + (i.Bounced ? 1.1 + 4.6 * Math.Sin(Math.PI * Math.Pow(1 - left / i.Span, 0.8)) : 1 + i.Close * left);
            // he follows you until he commits
            if (i.Due > 0.1)
            {
                double follow = i.Bounced ? 12 : 9;
                i.X = Clamp(i.X + Clamp(you.X - i.X, -follow * dt, follow * dt), -HalfWidth + 0.4, HalfWidth - 0.4);
            }
            if (i.Due < SwingTime)
                i.Swung = Clamp(1 - i.Due / SwingTime, 0.01, 1);
            if (i.Due > -LateBy)
                return;
            i.Coming = false;
            i.Swung = 1;
            i.Past = true; // it lands, and he is behind you
            health.Facing = i;
            if (Math.Abs(i.X - you.X) < 1.4 && Math.Abs(you.Y - i.Level) < 1.3 && BlowKind.Cut.Harm(health, you))
            {
                tally.AddBlow(false);
                lateTap = 0.2;
            }
            health.Facing = null;
        }

        // A little kinder than in a fight, because you are steering as well. Never so wide that hammering away works
        double RunWindow => Math.Min(0.33, reflexes.Parry * 1.3);

        /// <summary>With nobody striking it does nothing, so putting your thumb down to steer is always safe.</summary>
        internal void Tap()
        {
            if (course.Asleep || calm > 0)
                return;
            var i = Incoming;
            if (i == null || i.Due > Spoil)
            {
                if (lateTap > 0)
                {
                    lateTap = 0;
                    moment.Say(EventKind.Late);
                }
                return;
            }
            if (i.Early < 2 && i.Due <= RunWindow * (i.Early > 0 ? 0.45 : 1))
            {
                bool perfect = Math.Abs(i.Due) < reflexes.Perfect;
                i.Coming = false;
                i.Beaten = Riposte;
                i.Swung = 1;
                calm = 0.16;
                moment.OtherSide();
                moment.Freeze = perfect ? 0.11 : 0.06;
                tally.AddCharge(perfect ? 8 : 4);
                tally.AddBlow(true);
                moment.Add(
                    new GameEvent
                    {
                        Kind = EventKind.Parry,
                        X = i.X,
                        Y = i.Y,
                        Z = i.D - you.D,
                        Flag = perfect,
                    }
                );
                return;
            }
            i.Early++;
            moment.Say(EventKind.Early);
        }
    }
}
