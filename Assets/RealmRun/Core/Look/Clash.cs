using System;

namespace RealmRun
{
    /// <summary>The moment two blades meet: where that is, how well you did it, and the light it gives.</summary>
    sealed class Clash
    {
        readonly Pen pen;
        readonly Luck luck;
        readonly Debris debris;
        readonly CameraWork camera;
        Vec spark;
        bool burns,
            big;
        double age,
            along; // how fast it goes down the hall, to keep up with you on the run

        public Clash(Pen pen, Luck luck, Debris debris, CameraWork camera)
        {
            this.pen = pen;
            this.luck = luck;
            this.debris = debris;
            this.camera = camera;
        }

        /// <summary>Where the last two met.</summary>
        public Vec At { get; private set; }

        /// <summary>The side his blade came from: 1 his right, -1 his left.</summary>
        public int Hand { get; private set; } = 1;

        /// <summary>The last one was a perfect parry.</summary>
        public bool Clean { get; private set; }

        /// <summary>Seconds two blades stay locked.</summary>
        public static double HoldFor(bool clean) => clean ? 0.15 : 0.085;

        public void Clear() => burns = false;

        public void Seen(GameEvent e)
        {
            if (e.Kind == EventKind.Parry)
                Clean = e.Flag;
            else if (e.Kind == EventKind.Clash)
                Clean = false;
        }

        public void Meet(Vec at) => At = at;

        public void Meet(Vec at, int hand)
        {
            At = at;
            Hand = hand;
        }

        /// <summary>Steel on steel, where they met. along: how fast you run.</summary>
        public void Ring(bool good, double along)
        {
            burns = true;
            age = 0;
            big = good;
            spark = At;
            this.along = along;
            camera.Punch(good ? 0.2 : 0.12);
            camera.Shake(good ? 0.16 : 0.08);
            for (int i = 0; i < (good ? 18 : 9); i++)
            {
                double w = 0.06 + luck.Next() * 0.07;
                debris.Throw(
                    new Bit
                    {
                        X = At.X,
                        Y = At.Y,
                        D = -At.Z,
                        W = w,
                        H = w,
                        L = w * 2.5,
                        Color = good && i % 2 == 0 ? Palette.Gold : Palette.White,
                        Part = Parts.Gem,
                        Vx = luck.Off(9) - Hand * 2,
                        Vy = 1.5 + luck.Next() * 5,
                        Vd = along * 0.8 + luck.Off(7),
                        Vr = luck.Off(24),
                        T = 0.25 + luck.Next() * 0.25,
                    }
                );
            }
        }

        /// <summary>The light where they met. It burns on while everyone holds still.</summary>
        public void Draw(FrameTime time)
        {
            if (!burns)
                return;
            double t = age / (big ? 0.3 : 0.2);
            age += time.Real;
            if (t >= 1)
            {
                burns = false;
                return;
            }
            spark.Z -= along * time.Tick;
            pen.Home();
            double r = (big ? 2.9 : 1.8) * (0.7 + 0.3 * t);
            pen.Put(Parts.Burst, spark.X, spark.Y, spark.Z + 0.1, r, r, 1, 0, 0, spark.X, big ? 0xffd24a : 0xbfe8ff, t);
            if (t < 0.4)
            {
                double g = (big ? 1.9 : 1.2) * (1 - t * 2);
                pen.Put(Parts.Glint, spark.X, spark.Y, spark.Z + 0.14, g, g, 1, 0, 0, 0.5, 0xffffff, 1);
            }
        }
    }
}
