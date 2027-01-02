using System;
using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>What a Wolf is at.</summary>
    public enum Hunt
    {
        Lurking,
        Running,
        Crouching,
        Leaping,
        Landed,
    }

    /// <summary>It runs at you, crouches, and leaps down the line you were on. Get off that line and you cut it as it comes past, or slide under it.</summary>
    public sealed class Wolf : Mob
    {
        // seconds: how long it crouches, and after taking off how long until it is on you and until it is down again
        public const double Crouch = 0.38,
            Strike = 0.42,
            Down = 0.68;

        /// <summary>Metres a second on the run.</summary>
        public const double Gallop = 8.5;
        const double flight = 7,
            wide = 0.8, // how far to either side of it you are still hit
            high = 2.2, // the top of its back as it comes down on you. Any higher and it goes by under you
            sharpest = 0.6;

        static readonly Advice advice = new Advice("black-wolf", "Stones lift where it leaps. Get clear, or slide under");

        public Hunt Hunt { get; private set; }

        /// <summary>Seconds it has been at it.</summary>
        public double Since { get; private set; }

        /// <summary>Which way it faces: 0 is straight up the course, and more is towards where X is more.</summary>
        public double Turn { get; private set; }

        void Begin(Hunt next)
        {
            Hunt = next;
            Since = 0;
        }

        internal override void Come(Crowd crowd, double away, double soon, double dt)
        {
            if (Hunt > Hunt.Running)
                return;
            Turn = Ease(Turn, Clamp(Math.Atan2(crowd.You.X - X, away), -sharpest, sharpest), 8, dt);
            if (away < crowd.You.Speed * (Crouch + Strike) + flight * Strike)
            {
                Begin(Hunt.Crouching);
                return;
            }
            double was = D;
            crowd.Shift(this, Math.Sin(Turn) * Gallop * dt, -Math.Cos(Turn) * Gallop * dt);
            var now = D < was ? Hunt.Running : Hunt.Lurking; // at the edge of a pit it waits for you
            if (now != Hunt)
                Begin(now);
            Since += dt;
        }

        internal override void Meet(Run run, double away, double gap, double dt)
        {
            if (Hunt >= Hunt.Crouching)
                Spring(run.Course, dt);
            away = D - run.You.D;
            gap = Math.Abs(X - run.You.X);
            bool underIt = run.You.SlideLeft > 0;
            if (Hunt == Hunt.Leaping && gap < wide && run.You.Y - Y < high && !underIt)
            {
                if (away < 1 && away > -0.6 && run.Health.Hurt("A wolf leapt on you. Get clear of the lifting stones, or slide under it."))
                    Done = true;
            }
            else if (InReach(run, away, gap))
                run.Cutter.Cut(this);
        }

        void Spring(Course course, double dt)
        {
            Since += dt;
            if (Hunt == Hunt.Crouching && Since >= Crouch)
                Begin(Hunt.Leaping);
            if (Hunt != Hunt.Leaping)
                return;
            double x = X + Math.Sin(Turn) * flight * dt,
                d = D - Math.Cos(Turn) * flight * dt;
            if (!course.Solid(x, d))
            {
                X = Clamp(x, -Tuning.HalfWidth, Tuning.HalfWidth);
                D = d;
            }
            if (Since >= Down)
                Begin(Hunt.Landed);
        }

        public override void Calm()
        {
            if (Hunt > Hunt.Running)
                Begin(Hunt.Landed);
        }

        internal override Advice Advice => Hunt == Hunt.Crouching ? advice : null;

        internal override Cue Cry =>
            Hunt == Hunt.Crouching ? WolfCues.Snarl
            : Hunt == Hunt.Leaping ? WolfCues.Bark
            : null;

        internal override void Dies(Ears ears, double x)
        {
            ears.Say(Cues.Cut, 0, x, ears.Heft);
            ears.Say(WolfCues.Die, 0, x, delay: 0.03);
        }

        internal override bool Busy(Runner you, double from, double to) => D > from && D < to + 12; // it comes to meet you
    }
}
