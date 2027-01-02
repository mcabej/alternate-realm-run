using System;
using static RealmRun.Tuning;

namespace RealmRun
{
    /// <summary>The crowd you cut down on the run. They see you coming, and each has his own way of fighting back.</summary>
    sealed class Crowd
    {
        static readonly Advice besideHim = new Advice("black-striker", "Black blade: pass just beside him to cut him", turn: 80);

        readonly Course course;
        readonly Gear gear;
        readonly Duels duels;
        internal readonly Runner You;

        internal Crowd(Course course, Runner you, Gear gear, Duels duels)
        {
            this.course = course;
            this.gear = gear;
            this.duels = duels;
            You = you;
        }

        /// <summary>What you need to know about the way they fight. Null if nothing. What only one kind of them does, he says himself.</summary>
        internal Advice Advice
        {
            get
            {
                for (int n = course.First; n < course.Items.Count; n++)
                    if (course.Items[n] is Mob m && m.StrikesAt(You))
                        return besideHim;
                return null;
            }
        }

        internal double Reach => gear.Reach;

        /// <summary>One tick of one of them. True if he can still be run into, and is not busy with a duel.</summary>
        internal bool Act(Mob i, double dt)
        {
            Move(i, dt);
            return i.InYourWay;
        }

        void Move(Mob i, double dt)
        {
            if (i.Coming || i.Beaten > 0)
            {
                duels.Step(i, dt);
                return;
            }
            double away = i.D - You.D,
                soon = away / Math.Max(8, You.Speed); // soon: seconds until you get there
            if (!i.Alert)
            {
                if (soon > 2.2 - i.Nerve * 0.6)
                    return;
                i.Alert = true;
            }
            i.Raise = Math.Min(1, i.Raise + dt * 5);
            if (i.Swung > 0)
                i.Swung = Math.Min(1, i.Swung + dt / SwingTime);
            if (i.Leap > 0)
            {
                i.Leap = Math.Max(0, i.Leap - dt);
                Shift(i, i.LeapX * dt / SpringTime, 0);
            }
            if (i.Mood == Mood.Duel || i.Mood == Mood.Block)
            {
                if (away > 3)
                    Shift(i, 0, -2 * dt);
                if (i.Mood == Mood.Duel && !i.Past)
                    duels.Engage(i, away);
                return;
            }
            // you got past him, and he swings after you
            if (away < 0)
            {
                if (i.Mood != Mood.None && i.Swung == 0)
                    i.Swung = 0.01;
                return;
            }
            i.Come(this, away, soon, dt);
        }

        /// <summary>Takes a step, if there is room.</summary>
        internal void Shift(Mob i, double x, double d)
        {
            if (d != 0 && Clear(i, i.X, i.D + d))
                i.D += d;
            if (x != 0 && Clear(i, i.X + x, i.D))
                i.X += x;
        }

        /// <summary>He keeps to his own floor unless he flies, and out of traps, walls and the others.</summary>
        internal bool Clear(Mob i, double x, double d)
        {
            if (
                Math.Abs(x) > HalfWidth - 0.4
                || !i.CanBeOver(course.FloorAt(x, d - 0.3))
                || !i.CanBeOver(course.FloorAt(x, d))
                || course.Solid(x, d - 0.4)
            )
                return false;
            for (int n = course.First; n < course.Items.Count; n++)
            {
                var o = course.Items[n];
                double by = o.D - d;
                // they move, so the list is only nearly in order
                if (by > 8)
                    break;
                if (o == i || o.Done)
                    continue;
                if (o.Blocks(i, x, d))
                    return false;
            }
            return true;
        }
    }
}
