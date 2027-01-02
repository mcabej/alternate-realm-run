using System;
using static RealmRun.Maths;
using static RealmRun.Swings;
using static RealmRun.Tuning;

namespace RealmRun
{
    /// <summary>He lifts his weapon when he sees you, and what he does with it goes by his Mood. Some turn out to be real fighters.</summary>
    sealed class GruntLook : ItemLook<Grunt>
    {
        static readonly Duellist blade = new BladeDuellist(),
            twin = new TwinDuellist();

        protected override Duellist InDuel(Grunt man) =>
            man.Mood == Mood.Duel ? blade
            : man.Mood == Mood.Block ? twin
            : null;

        protected override void Draw(Cast cast, Pen pen, Run s, Grunt man)
        {
            bool strike = man.Mood == Mood.Strike,
                dark = strike && man.Alert,
                springs = man.Leap > 0 && man.Mood == Mood.Dodge;
            double away = man.D - s.You.D,
                y = man.Y + (man.Leap > 0 ? Math.Sin(man.Leap / SpringTime * Math.PI) * (springs ? 0.12 : 0.3) : 0),
                t = s.Time + man.Nerve * 9;
            var o = cast.StanceOf<Walker>(man);
            o.GoTo(man.X, man.D, 1, cast.Time.Tick);
            if (dark)
                Warn(pen, man, Clamp(1.15 - away / (Math.Max(8, s.You.Speed) * 1.3), 0, 1), t);

            o.Turn(s.You, man, cast.Time.Tick);
            pen.At(man.X, y, man.D, 0, o.Face, -o.Sway);
            var f = cast.Stand(man, Roles.Grunt, pen.Base, man.Y);
            f.Right = Parts.Cleaver;
            f.Gaze = 0.5;
            if (man.Swung > 0)
            {
                Swing(f, o, man, cast.Time.Tick);
                f.Aloft = y > man.Y + 0.05;
            }
            else if (strike)
                f.Play(Slam.Clip, Slam.Time(Smooth(man.Raise) * 0.97 + (man.Raise >= 1 ? Math.Sin(t * 3) * 0.03 : 0)), 0.25);
            else if (springs)
            {
                f.Play(man.LeapX > 0 ? Clips.DodgeLeft : Clips.DodgeRight, 0.1 + (1 - man.Leap / SpringTime) * 0.55, 0.06);
                f.Planted = false;
            }
            else
            {
                Come(f, o, man, away, t);
                // he crouches before he springs
                if (man.Mood == Mood.Dodge && man.Alert && !man.Sprung)
                    f.Sink = Clamp(1.2 - away / Math.Max(8, s.You.Speed), 0, 0.4) * 0.45;
            }
            if (strike)
            {
                f.Grip = 1;
                f.Long = 1.3;
            }
            if (dark)
            {
                f.Eclipsed = 0.45 + 0.55 * man.Raise;
                f.Trail = Palette.Void;
            }
        }

        // The stones lift where his black swing will land, and higher the sooner you get there
        static void Warn(Pen pen, Grunt man, double part, double time)
        {
            pen.Home();
            var way = Swath.Floor(man.X, man.Y, man.D - 0.3 - StrikeLong, StrikeWide * 2, StrikeLong);
            Eclipse.Lift(pen, way, part, time);
            Eclipse.DrawInto(pen, way, new Vec(man.X, man.Y + 2.3, -man.D), 16, time, Math.Min(1, part * 3));
        }

        // He brings it down as you meet
        static void Swing(Person f, Walker o, Grunt man, double dt)
        {
            var m = o.Moves;
            bool strike = man.Mood == Mood.Strike;
            if (m.Act != Act.Strike && m.Act != Act.Follow)
            {
                m.Start(Act.Strike);
                o.Swing =
                    strike ? Slam
                    : man.Mood == Mood.Rush ? Leap
                    : SlashRight;
            }
            if (man.Swung < 1 && m.Act == Act.Strike)
                m.At = 1 + (strike ? Math.Min(1, man.Swung * 2.2) : Math.Pow(man.Swung, 1.6));
            else
                m.Follow(dt);
            f.Play(o.Swing.Clip, o.Swing.Time(m.At), 0.08);
            f.TrailRight = m.At > 1.1 && m.At < 3;
        }

        static void Come(Person f, Walker o, Grunt man, double away, double t)
        {
            double near = man.Alert && man.Mood == Mood.Rush ? Smooth(1.6 - away / 9) : 0; // the closer he is, the further back it goes
            if (o.Walks)
            {
                o.Go(f, 1);
                if (near > 0)
                    f.Above(Overhead.Clip, Overhead.Time(near));
                else
                    f.Above(Clips.Ready, t % Clips.Ready.Length);
            }
            else if (near > 0)
                f.Play(SlashRight.Clip, SlashRight.Time(near), 0.25);
            else if (man.Alert)
                f.OnGuard(Clips.Ready, t, 0.25);
            else
                f.Wait(t, 0.25);
        }
    }
}
