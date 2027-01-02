namespace RealmRun
{
    /// <summary>Hits as they were before Trials.HeavyHits: chips that fly everywhere, and a burst of light where blades meet.</summary>
    sealed class PlainHits : HitStyle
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

        public PlainHits(Pen pen, Luck luck, Debris debris, CameraWork camera)
        {
            this.pen = pen;
            this.luck = luck;
            this.debris = debris;
            this.camera = camera;
        }

        public override double Reels => -1;
        public override double? HurtFrom => null;

        public override void Clear() => burns = false;

        public override void Seen(Run s, GameEvent e, char way)
        {
            camera.Seen(e);
            double d = s.You.D + e.Z;
            switch (e.Kind)
            {
                case EventKind.Cut when e.Flag: // sparks, if you caught him mid-swing
                    debris.Chips(6, e.X, e.Y, s.You.D + (e.Z - s.You.D), Palette.White, 6, 0.18);
                    break;
                case EventKind.Hit:
                    debris.Chips(e.Flag ? 7 : 2, e.X, e.Y, d, e.Flag ? Palette.Gold : Palette.Plate, e.Flag ? 5 : 3);
                    if (e.Pressed)
                        debris.Chips(4, e.X, e.Y, d, Palette.White, 4);
                    break;
                case EventKind.Slash:
                    debris.Chips(e.Flag ? 9 : 5, e.X, e.Y, d, e.Flag ? Palette.Gold : Palette.Man, 5);
                    break;
                case EventKind.Stage when e.Foe != null:
                    var q = e.Foe;
                    debris.Dust(q.X, 0, s.You.D + q.Z, 30, 5, -3, 0.2);
                    debris.Chips(18, q.X, q.Y, s.You.D + q.Z, Palette.Red, 9, 0.2);
                    break;
                case EventKind.Break:
                    debris.Chips(16, e.X, e.Y, d, Palette.Gold, 7);
                    break;
                case EventKind.Combo when e.Combo != null:
                    debris.Chips(10, e.X, e.Y, d, e.Flag ? Palette.Gold : Palette.Man, 7, 0.22);
                    break;
                case EventKind.Kill:
                    bool heavy = e.Foe.Body.Downfall.Heavy;
                    debris.Chips(heavy ? 16 : 5, e.X, e.Y, d, Palette.Man, heavy ? 8 : 5, heavy ? 0.22 : 0.14);
                    break;
            }
        }

        public override void Ring(Clash met, bool good, double along)
        {
            burns = true;
            age = 0;
            big = good;
            spark = met.At;
            this.along = along;
            camera.Punch(good ? 0.2 : 0.12);
            camera.Shake(good ? 0.16 : 0.08);
            for (int i = 0; i < (good ? 18 : 9); i++)
            {
                double w = 0.06 + luck.Next() * 0.07;
                debris.Throw(
                    new Bit
                    {
                        X = met.At.X,
                        Y = met.At.Y,
                        D = -met.At.Z,
                        W = w,
                        H = w,
                        L = w * 2.5,
                        Color = good && i % 2 == 0 ? Palette.Gold : Palette.White,
                        Part = Parts.Gem,
                        Vx = luck.Off(9) - met.Hand * 2,
                        Vy = 1.5 + luck.Next() * 5,
                        Vd = along * 0.8 + luck.Off(7),
                        Vr = luck.Off(24),
                        T = 0.25 + luck.Next() * 0.25,
                    }
                );
            }
        }

        // The light where they met. It burns on while everyone holds still
        public override void Draw(Run s, FrameTime time)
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

        public override Mob Downs(Run s, GameEvent e) => e.Kind == EventKind.Cut ? e.Mob : null;

        public override Throw Tosses(Run s, GameEvent e) =>
            new Throw((e.X - s.You.X) * 1.6 + (e.X < s.You.X ? -1.2 : 1.2), 4.5, s.You.Speed * 0.75);

        public override (Downfall Fall, double Aside) Fells(Foe foe) => (foe.Body.Downfall, 0);

        public override bool Blinks(Run s) => s.Health.Safe > 0 && s.Time * 16 % 2 < 0.8 && s.Active;
    }
}
