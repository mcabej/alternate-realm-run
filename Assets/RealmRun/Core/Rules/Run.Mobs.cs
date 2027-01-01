using System;
using static RealmRun.Maths;
using static RealmRun.Tuning;

namespace RealmRun
{
    /// <summary>How one of the crowd on the run fights. Rush: charges you. Dodge: springs out of your way, so go after him. Strike: a red swing straight ahead of him, so clip him from beside it. Duel and Block: the real fighters, see Run.Duels.cs.</summary>
    public enum Mood
    {
        None,
        Rush,
        Dodge,
        Strike,
        Duel,
        Block,
    }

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

        internal void Rouse(Item i) // as he is put in the hall
        {
            if (!Lively)
                return;
            i.X0 = i.X;
            i.Nerve = Roll();
            double roll = Roll();
            if (i.Kind != ItemKind.Enemy || i.Mood != Mood.None)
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

        void Act(Item i, double dt)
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
                if (i.Kind == ItemKind.Enemy)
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
            switch (i.Kind)
            {
                case ItemKind.Climber:
                    if (soon < 1.6)
                        i.D -= 2.5 * dt;
                    return;
                case ItemKind.Shield:
                    if (away > 3)
                        Shift(i, 0, -1.5 * dt);
                    return;
                case ItemKind.Lancer:
                    return;
            }
            if (i.Mood == Mood.Strike)
            {
                if (away < Speed * SwingTime * 0.6 && i.Swung == 0)
                    i.Swung = 0.01;
                return;
            }
            if (i.Mood == Mood.Dodge)
            {
                if (soon > 0.95)
                    Shift(i, 0, -2 * dt);
                else if (soon < 0.7 && !i.Sprung && Math.Abs(i.X - X) < Reach + 0.2)
                    Spring(i);
                return;
            }
            if (soon < 1.5) // straight at you, but he only comes so far across. The last step is a leap with his weapon coming down
            {
                double across = Clamp(X - i.X, -2.4 * dt, 2.4 * dt);
                if (Math.Abs(i.X + across - i.X0) > 1.1)
                    across = 0;
                Shift(i, across, -(4.5 + i.Nerve * 2.5) * dt);
            }
            if (i.Swung == 0 && away < (Speed + 6) * SwingTime)
            {
                i.Swung = 0.01;
                i.Leap = SpringTime;
            }
        }

        void Spring(Item i)
        {
            i.Sprung = true;
            int side = i.X >= X ? 1 : -1;
            const double far = 1.7;
            for (int n = 0; n < 2; n++, side = -side)
                if (Clear(i, i.X + side * far, i.D) && Clear(i, i.X + side * far / 2, i.D))
                {
                    i.Leap = SpringTime;
                    i.LeapX = side * far;
                    return;
                }
        }

        void Shift(Item i, double x, double d)
        {
            if (d != 0 && Clear(i, i.X, i.D + d))
                i.D += d;
            if (x != 0 && Clear(i, i.X + x, i.D))
                i.X += x;
        }

        // He keeps to his own floor, and out of traps, walls and the others
        bool Clear(Item i, double x, double d)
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
                switch (o.Kind)
                {
                    case ItemKind.Low:
                    case ItemKind.High:
                        if (Math.Abs(by) < 0.9 && x > o.From - 0.4 && x < o.To + 0.4)
                            return false;
                        break;
                    case ItemKind.Saw:
                        if (Math.Abs(by) < 1.1 && Math.Abs(o.Y - i.Y) < 1 && Math.Abs(x - o.X0) < o.Swing + 1)
                            return false;
                        break;
                    case ItemKind.Gate:
                    case ItemKind.Arena:
                        if (Math.Abs(by) < 2)
                            return false;
                        break;
                    case ItemKind.Climber:
                        break;
                    default:
                        // moving apart is always fine
                        if (Math.Abs(o.Y - i.Y) < 1 && Hypot(o.X - x, by) < Math.Min(1, Hypot(o.X - i.X, o.D - i.D)))
                            return false;
                        break;
                }
            }
            return true;
        }

        /// <summary>Straight in front of him is where his red swing lands. Over it or beside it he is yours.</summary>
        bool InSwing(Item i, double away, double gap) => i.Mood == Mood.Strike && gap < StrikeWide && Y - i.Y < 1.2 && away > -0.3;
    }
}
