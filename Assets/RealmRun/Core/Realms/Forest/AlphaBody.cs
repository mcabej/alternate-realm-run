using System;
using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>What the alpha looks like, and how he moves on his four legs.</summary>
    sealed class AlphaBody : Body
    {
        const string file = "Models/Alpha";

        static readonly Clip stalk = new Clip("idle-alert", 1.958, file),
            walk = new Clip("walk", 0.917, file),
            trot = new Clip("trot", 0.625, file),
            sneak = new Clip("sneak", 1.583, file),
            jump = new Clip("jump", 2.125, file),
            fall = new Clip("fall", 0.5, file),
            howl = new Clip("howl", 2.833, file),
            bite = new Clip("bite", 0.833, file),
            biteBack = new Clip("bite-mirrored", 0.833, file),
            death = new Clip("death", 1.417, file);

        static readonly Vec fangs = new Vec(0, 1.3, 0.95);

        static readonly Swing bites = new Swing(bite, 1, 0, 0.125, 0.36, 0.44, fangs),
            bitesBack = new Swing(biteBack, -1, 0, 0.125, 0.36, 0.44, fangs),
            rushes = new Swing(sneak, 1, 0, 0.25, 0.58, 0.67, new Vec(0, 0.25, 0.8)) { Reach = 1 },
            rears = new Swing(jump, 1, 0.2, 0.47, 0.40, 0.33, new Vec(0, 0.85, 0.5)), // up on his hind legs, and back down with his claws
            pounces = new Swing(jump, 1, 0, 0.33, 1.33, 1.42, new Vec(0, 0.15, 0.7)) { Springs = true, Reach = 0.7 },
            howls = new Swing(howl, 1, 0.1, 0.354, 0.708, 0.95, new Vec(0, 0.7, 0.6));

        // Seconds into jump, and how far the lowest of his paws is off the floor by then
        static readonly (double At, double High)[] lifts =
        {
            (0.38, 0),
            (0.42, 0.03),
            (0.46, 0.19),
            (0.50, 0.40),
            (0.54, 0.57),
            (0.63, 0.88),
            (0.75, 1.33),
            (0.83, 1.49),
            (1.00, 1.68),
            (1.08, 1.17),
            (1.17, 0.64),
            (1.25, 0.22),
            (1.33, 0.07),
            (1.38, 0),
        };

        const double flat = 0.8, // how much of the height of a leap is left out: a wolf goes far, not high
            hangs = 0.4, // his paws in fall, off the spot he is at
            dives = 1.55, // how far along a leap he tips over, see Swing.Time, and the second of jump where he does
            dive = 1,
            hurry = 12, // how many times a second he could wind up, if he has to
            still = 0.5, // slower than this he only stands there
            swerve = 0.85, // the furthest he turns aside from you as he prowls
            walkStride = 1.25, // metres to one round of each, when his Size is 1
            trotStride = 1.05;

        static readonly BeastRole role = new BeastRole(
            "Alpha",
            many: 1,
            Finish.Alive(new Tint(0.50f, 0.68f, 0.80f), 1.9f),
            eyes: new Tint(1, 0.62f, 0.14f),
            eye: new Vec(0.126, 1.394, 0.82),
            tumble: new Tumble(death, from: 0.1, pace: 1)
        );

        public static readonly Creature Creature = new Creature(role, cues: AlphaCues.All);

        readonly Sunk sunk = new Sunk();
        double swung, // how far along his swing he was, see Swing.Time
            turn, // away from you, in radians
            watchful,
            rounds;

        public AlphaBody()
            : base(role) { }

        public override double Tall => 1.85;
        public override double Middle => 0.85;
        public override Vec Shield => new Vec(0, 1, 1);

        public override double Locks(double size) => 0.9 * size;

        public override Downfall Downfall { get; } =
            new Downfall
            {
                Clip = death,
                Pace = 0.8,
                Ease = 0.15,
                Drift = 1,
                Lands = 1.05,
                Stays = 1.9,
                Fades = 1.3,
                Heavy = true,
            };

        public override Swing SwingOf(BlowKind blow, int nth, bool far) =>
            blow == BlowKind.Slam ? pounces
            : far ? howls
            : blow == BlowKind.Low ? rushes
            : blow == BlowKind.High ? rears
            : nth % 2 == 1 ? bitesBack
            : bites;

        public override void Pose(Figure f, Foe e, Fighter o, double time)
        {
            var m = o.Moves;
            bool prowls = m.Act == Act.Guard && e.Y <= 0.05;
            turn = Ease(turn, prowls && o.Pace > still ? Clamp(Aside(o) * 0.4, -swerve, swerve) : 0, 7, f.Beat);
            watchful = Ease(watchful, m.Act == Act.Guard ? 1 : 0, 9, f.Beat);
            ((Animal)f).Watches = new Vec(Math.Sin(o.Face), 0, Math.Cos(o.Face)) * watchful;
            f.Body *= Mat.Of(0, 0, 0, 0, turn, 0, 1, 1, 1);
            double deep = Move(f, e, o, time);
            // The rules lift him as high as the king leaps, and the clip has a height of its own: metres, when his Size is 1
            f.Body = Mat.Of(0, -sunk.At(f, deep) * e.Size - flat * e.Y, 0, 0, 0, 0, 1, 1, 1) * f.Body;
        }

        // Plays his clip, and gives back how deep he has to be for it
        double Move(Figure f, Foe e, Fighter o, double time)
        {
            var m = o.Moves;
            switch (m.Act)
            {
                case Act.Wind:
                case Act.Strike:
                case Act.Follow:
                case Act.Clash:
                    return Throw(f, e, o);
                case Act.Stagger:
                    if (e.Thrown > 0)
                        f.Play(death, 0.17 + m.Since * 0.6, 0.07);
                    else // his bite, knocked back up
                        f.Play(bite, Math.Max(0.1, 0.36 - m.Since * 2.2), 0.05);
                    return 0;
                case Act.Block: // your blade between his teeth
                    f.Play(bite, 0.2 + Math.Min(0.1, m.Since * 0.5), o.Caught > 0 ? Moves.Snap : 0.05);
                    return 0;
                case Act.Hurt:
                    f.Play(bite, 0.04 + m.Since * 0.5, 0.04);
                    return 0;
                case Act.Broken: // he sits, and his head hangs
                    f.Play(howl, 0.33 + Math.Sin(m.Since * 3) * 0.05, 0.3);
                    return 0;
                case Act.Open: // down on his elbows
                    f.Play(jump, 0.24 + Math.Sin(m.Since * 4) * 0.03, 0.2);
                    return 0;
                case Act.Wait:
                    f.Loop(howl, time, 0.36);
                    return 0;
            }
            return Prowl(f, e, o, time);
        }

        double Throw(Figure f, Foe e, Fighter o)
        {
            var swing = o.Swing;
            var m = o.Moves;
            double at = swung = Along(m, f.Beat);
            bool far = o.Blow != null && o.Blow.Far,
                leaps = swing.Springs && at > 1,
                tips = leaps && at >= dives;
            if (!tips && (leaps || far && e.Y > 0.05))
            {
                f.Loop(fall, m.Since, 0.15);
                return far ? hangs : hangs - (1 - flat) * Lift(swing.Time(at));
            }
            f.Play(
                swing.Clip,
                tips && at < 2 ? Lerp(dive, swing.Lands, (at - dives) / (2 - dives))
                    : swing == rears ? swing.Time(Math.Min(3, at)) // or he would go up again
                    : swing.Time(at),
                m.Act == Act.Clash ? Moves.Snap : Math.Min(0.2, o.Winding * 0.8)
            );
            return swing == rears || swing == pounces && far ? Lift(f.At)
                : swing == pounces ? flat * Lift(f.At)
                : 0;
        }

        // How far along his swing he is. Moves skips a piece when a blow comes before he is wound up, and when one is over
        double Along(Moves m, double beat) =>
            m.Act == Act.Follow ? Math.Min(m.At, Math.Max(3, swung + beat))
            : swung < 1 ? Math.Min(m.At, swung + beat * hurry)
            : m.At;

        double Prowl(Figure f, Foe e, Fighter o, double time)
        {
            if (e.Y > 0.05)
            {
                f.Loop(fall, time, 0.15);
                return hangs;
            }
            var gait = o.Pace > 2.6 ? trot : walk;
            double way = o.Face + turn,
                ahead = Math.Sin(way) * o.MovedX - Math.Cos(way) * o.MovedD;
            rounds += ahead / (e.Size * (gait == trot ? trotStride : walkStride));
            if (o.Pace > still)
                f.Play(gait, (rounds - Math.Floor(rounds)) * gait.Length, 0.25);
            else
                f.Loop(stalk, time, 0.35);
            return 0;
        }

        // Metres a second across the hall
        static double Aside(Fighter o) => o.Pace * o.MovedX / Math.Max(1e-6, Hypot(o.MovedX, o.MovedD));

        static double Lift(double at)
        {
            if (at <= lifts[0].At)
                return 0;
            for (int i = 1; i < lifts.Length; i++)
                if (at < lifts[i].At)
                    return Lerp(lifts[i - 1].High, lifts[i].High, (at - lifts[i - 1].At) / (lifts[i].At - lifts[i - 1].At));
            return 0;
        }
    }
}
