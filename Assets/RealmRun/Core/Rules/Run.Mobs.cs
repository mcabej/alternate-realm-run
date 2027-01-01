using System;
using static RealmRun.Maths;
using static RealmRun.Tuning;

namespace RealmRun
{
    /// <summary>The crowd you cut down on the run. They see you coming, and each has his own way of fighting back.</summary>
    public sealed partial class Run
    {
        // A chance of its own, so what they do never changes the hall you get
        uint mobSeed;
        double mobLevel,
            lastStriker;

        double Roll()
        {
            mobSeed = unchecked(mobSeed * 1664525u + 1013904223u);
            return mobSeed / 4294967296.0;
        }

        internal void Rouse(Mob i) // as he is put in the hall
        {
            if (!Lively)
                return;
            i.Home = i.X;
            i.Nerve = Roll();
            double roll = Roll();
            if (!(i is Grunt) || i.Mood != Mood.None)
                return;
            double strikers = mobLevel <= 0 || duelling ? 0 : Clamp(0.1 + (mobLevel - 1) * 0.09, 0.1, 0.4);
            i.Mood =
                roll < strikers && Math.Abs(i.D - lastStriker) > 7 ? Mood.Strike
                : roll > 0.68 && mobLevel > 0 ? Mood.Dodge
                : Mood.Rush;
            // a real fighter hiding in the crowd
            if (i.Mood == Mood.Rush && i.Y == 0 && mobLevel >= 1.5 && !duelling)
            {
                double real = Roll(),
                    many = 0.05 + mobLevel * 0.035;
                if (real < many)
                    i.Mood = real < many * 0.35 ? Mood.Block : Mood.Duel;
            }
            if (i.Mood == Mood.Strike)
                lastStriker = i.D;
        }

        void Act(Mob i, double dt)
        {
            if (i.Coming || i.Beaten > 0)
            {
                StepDuel(i, dt);
                return;
            }
            double away = i.D - D,
                soon = away / Math.Max(8, Speed); // soon: seconds until you get there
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
                    Engage(i, away);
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

        internal void Shift(Mob i, double x, double d)
        {
            if (d != 0 && Clear(i, i.X, i.D + d))
                i.D += d;
            if (x != 0 && Clear(i, i.X + x, i.D))
                i.X += x;
        }

        // He keeps to his own floor, and out of traps, walls and the others
        internal bool Clear(Mob i, double x, double d)
        {
            if (
                Math.Abs(x) > HalfWidth - 0.4
                || Math.Abs(FloorAt(x, d - 0.3) - i.Y) > 0.05
                || Math.Abs(FloorAt(x, d) - i.Y) > 0.05
                || Solid(x, d - 0.4)
            )
                return false;
            for (int n = First; n < Items.Count; n++)
            {
                var o = Items[n];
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
