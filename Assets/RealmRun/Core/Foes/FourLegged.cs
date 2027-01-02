using System;
using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>
    /// On four legs, with clips of his own. Here is which of them he plays and how high he is put for it, and his own class says what they are.
    /// </summary>
    abstract class FourLegged : Body
    {
        const double low = 0.2, // how much of the height of a leap there is to see: he goes far, not high
            dives = 1.55, // how far along a leap he tips over and comes down, see Swing.Time
            rises = 0.15, // seconds he needs at least to get up there
            hurry = 12, // how many times a second he could wind up, if he has to. Every blow he can start in time lands in time with that
            still = 0.5, // slower than this he only stands there, and faster than the other he trots
            quick = 2.6,
            swerve = 0.85; // the furthest he turns aside from you as he prowls

        protected FourLegged(BeastRole role)
            : base(role) { }

        /// <summary>He has nobody to fight yet.</summary>
        protected abstract Clip Waits { get; }

        /// <summary>He stands and watches you.</summary>
        protected abstract Clip Stalks { get; }
        protected abstract Gait Walks { get; }
        protected abstract Gait Trots { get; }

        /// <summary>In the air, his paws under him.</summary>
        protected abstract Clip Hangs { get; }

        /// <summary>He holds your blade off.</summary>
        protected abstract Stretch Blocks { get; }
        protected abstract Stretch Flinches { get; }

        /// <summary>You parried him.</summary>
        protected abstract Stretch Recoils { get; }

        /// <summary>Your combo throws him off you.</summary>
        protected abstract Stretch Tumbles { get; }

        /// <summary>His guard is broken.</summary>
        protected abstract Sway Reels { get; }

        /// <summary>You dodged him, and he is open.</summary>
        protected abstract Sway Stumbles { get; }

        internal sealed override Fighter Appear() => new Prowler();

        public sealed override void Pose(Figure f, Foe e, Fighter o, double time)
        {
            var p = (Prowler)o;
            bool guards = o.Moves.Act == Act.Guard;
            p.Aside = Ease(p.Aside, guards && o.Pace > still ? Clamp(Across(o) * 0.4, -swerve, swerve) : 0, 7, f.Beat);
            p.Watchful = Ease(p.Watchful, guards ? 1 : 0, 9, f.Beat);
            ((Animal)f).Watches = new Vec(Math.Sin(o.Face), 0, Math.Cos(o.Face)) * p.Watchful;
            f.Body *= Mat.Of(0, 0, 0, 0, p.Aside, 0, 1, 1, 1);
            double paws = low * e.Y + Move(f, e, p, time) * e.Size;
            f.Body = Mat.Of(0, p.Grounding.At(f, paws - f.Move.Paws(f.At) * e.Size) - e.Y, 0, 0, 0, 0, 1, 1, 1) * f.Body;
        }

        public sealed override void Lay(Figure f, Fighter o) =>
            f.Body = Mat.Of(0, ((Prowler)o).Grounding.At(f, -f.Move.Under(f.At) * f.Size), 0, 0, 0, 0, 1, 1, 1) * f.Body;

        // Plays his clip, and gives back how far his paws are off the spot he is at, in metres, when his Size is 1
        double Move(Figure f, Foe e, Prowler o, double time)
        {
            var m = o.Moves;
            switch (m.Act)
            {
                case Act.Wind:
                case Act.Strike:
                case Act.Follow:
                case Act.Clash:
                    return Throw(f, e, o, time);
                case Act.Stagger when e.Thrown > 0:
                    f.Play(Tumbles.Clip, Tumbles.After(m.Since), 0.07);
                    break;
                case Act.Stagger:
                    f.Play(Recoils.Clip, Recoils.After(m.Since), 0.05);
                    break;
                case Act.Block:
                    f.Play(Blocks.Clip, Blocks.After(m.Since), o.Caught > 0 ? Moves.Snap : 0.05);
                    break;
                case Act.Hurt:
                    f.Play(Flinches.Clip, Flinches.After(m.Since), 0.04);
                    break;
                case Act.Broken:
                    f.Play(Reels.Clip, Reels.After(m.Since), 0.3);
                    break;
                case Act.Open:
                    f.Play(Stumbles.Clip, Stumbles.After(m.Since), 0.2);
                    break;
                case Act.Wait:
                    f.Loop(Waits, time, 0.36);
                    break;
                default:
                    Prowl(f, e, o, time);
                    break;
            }
            return 0;
        }

        double Throw(Figure f, Foe e, Prowler o, double time)
        {
            var swing = o.Swing;
            var m = o.Moves;
            double at = o.Swung = Along(o, f.Beat);
            bool far = o.Blow != null && o.Blow.Far,
                wave = o.Blow != null && o.Blow.IsWave,
                falls = e.Y < o.High,
                springs = swing.Springs && at > 1;
            double leaps = springs && !far ? low * Math.Max(0, swing.Clip.Paws(swing.Time(at))) * Smooth(m.Since / rises) : 0; // from far away the rules lift him themselves
            o.High = e.Y;
            if (springs ? at < dives : far && e.Y > 0.05 && !(wave && falls)) // he draws back for a wave on his way down, and it leaves him as he lands
                f.Loop(Hangs, time, 0.15);
            else
                f.Play(
                    swing.Clip,
                    springs && at < 2 ? Lerp(swing.Clip.Top, swing.Lands, (at - dives) / (2 - dives))
                        : swing.Ends < swing.Lands ? swing.Time(Math.Min(3, at)) // his clip runs backwards, and would go on forwards from there
                        : swing.Time(at),
                    m.Act == Act.Clash ? Moves.Snap
                        : wave ? 0.2
                        : Math.Min(0.2, o.Winding * 0.8)
                );
            return leaps;
        }

        // How far along his swing he is. Moves skips a piece when a blow comes before he is wound up, and when one is over
        static double Along(Prowler o, double beat)
        {
            var m = o.Moves;
            return m.Act == Act.Clash ? m.At
                : o.Swung < 3 ? Math.Min(m.At, Math.Min(3, o.Swung + beat * hurry))
                : m.Act == Act.Follow ? Math.Min(m.At, o.Swung + beat)
                : m.At;
        }

        void Prowl(Figure f, Foe e, Prowler o, double time)
        {
            var gait = o.Pace > quick ? Trots : Walks;
            double way = o.Face + o.Aside,
                ahead = Math.Sin(way) * o.MovedX - Math.Cos(way) * o.MovedD;
            o.Rounds += ahead / (e.Size * gait.Stride);
            if (o.Pace > still)
                f.Play(gait.Clip, gait.After(o.Rounds), 0.25);
            else
                f.Loop(Stalks, time, 0.35);
        }

        // Metres a second across the hall
        static double Across(Fighter o) => o.Pace * o.MovedX / Math.Max(1e-6, Hypot(o.MovedX, o.MovedD));
    }
}
