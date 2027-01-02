using System;
using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>Somebody you beat in a fight, on his way down and until he is gone.</summary>
    sealed class FoeFall
    {
        readonly Foe foe;
        readonly Fighter stance;
        readonly Downfall fall;
        readonly double face;
        readonly int cue;
        readonly Drop drop;
        double x,
            d,
            aside,
            drift,
            down, // seconds since he was beaten
            falling; // how many of those he was in the air
        bool thudded;

        /// <summary>stance: what he was in the middle of. x, d: where he stood, across the hall and down it.</summary>
        public FoeFall(Foe foe, Fighter stance, Downfall fall, double aside, double x, double d)
        {
            this.foe = foe;
            this.stance = stance;
            this.fall = fall;
            this.aside = aside;
            this.x = x;
            this.d = d;
            face = stance.Face;
            cue = stance.Moves.Cue;
            drift = fall.Drift;
            drop = new Drop(foe.Y, foe.Flies > 0 ? 0 : fall.Up); // one that flies only drops
        }

        /// <summary>He has crumbled away.</summary>
        public bool Over { get; private set; }

        public void Draw(Course course, Pen pen, Cast cast, Debris debris, CameraWork camera)
        {
            if (Over)
                return;
            double k = foe.Size,
                dt = cast.Time.Tick;
            down += dt;
            x = Edges.Within(x + aside * dt);
            d += drift * dt;
            aside *= Math.Exp(-5 * dt);
            drift *= Math.Exp(-5 * dt);
            drop.Step(new[] { course.FloorAt(x, d) }, dt);
            if (!drop.Over)
                falling += dt;
            double lain = down - falling;
            if (lain > fall.Stays + fall.Fades)
            {
                Over = true;
                return;
            }
            if (drop.Over && lain >= fall.Lands && !thudded)
            {
                thudded = true;
                debris.Dust(x, drop.Height, d + 0.6 * k, fall.Heavy ? 26 : 9, fall.Heavy ? 4 : 2.5, 1, fall.Heavy ? 0.22 : 0.14);
                if (fall.Heavy)
                    camera.Shake(0.25);
            }
            pen.At(x, drop.Height, d, 0, face, 0, k);
            var who = cast.Enter(foe, foe.Body.Role, pen.Base, k);
            foe.Body.Arm(who);
            who.Cue = cue;
            who.Floor = drop.Floor;
            who.Aloft = !drop.Over;
            who.Beaten = true;
            who.Play(fall.Clip, fall.From + down * fall.Pace, fall.Ease);
            foe.Body.Lay(who, stance);
            who.Gone = Clamp((lain - fall.Stays) / fall.Fades, 0, 1);
        }
    }
}
