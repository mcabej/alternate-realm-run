using static RealmRun.Tuning;

namespace RealmRun
{
    /// <summary>Lays one piece into a run, mirrored if asked.</summary>
    public sealed class Layer
    {
        readonly Run run;
        readonly int m;
        readonly double start,
            k;

        public Layer(Run run, bool mirrored, double start, double stretch = 1)
        {
            this.run = run;
            m = mirrored ? -1 : 1;
            this.start = start;
            k = stretch;
        }

        /// <summary>Puts anything in the hall, d metres into the piece. Everything below is short for this.</summary>
        public void Put(double d, Item i)
        {
            i.D = start + d * k;
            if (m < 0)
                i.Mirror();
            i.Placed(run);
            run.Items.Add(i);
        }

        public void Enemy(double d, double x, double y = 0) => Put(d, new Grunt { X = x, Y = y });

        public void Fighter(double d, double x) => Put(d, new Grunt { X = x, Mood = Mood.Duel });

        public void Blocker(double d, double x) => Put(d, new Grunt { X = x, Mood = Mood.Block });

        public void Shield(double d, double x, double y = 0) => Put(d, new Shieldman { X = x, Y = y });

        public void Lancer(double d, double x) => Put(d, new Lancer { X = x });

        public void Climber(double d, int side) => Put(d, new Climber { X = HalfWidth * side, Y = 1.5 });

        public void Low(double d, double a, double b) => Put(d, new Barrier { From = a, To = b });

        public void High(double d, double a, double b) => Put(d, new Beam { From = a, To = b });

        public void Tall(double d, double a, double b, double len) =>
            Put(
                d,
                new Slab
                {
                    From = a,
                    To = b,
                    Len = len,
                }
            );

        public void Saw(double d, double x, double swing, double y = 0) =>
            Put(
                d,
                new Saw
                {
                    X = x,
                    Middle = x,
                    Y = y,
                    Swing = swing,
                }
            );

        public void Pit(double d, double a, double b, double len) =>
            run.Pits.Add(
                new Pit
                {
                    D = start + d,
                    From = m > 0 ? a : -b,
                    To = m > 0 ? b : -a,
                    Len = len,
                }
            );

        public void Deck(double d, double a, double b, double len, double height, bool flat = false) =>
            run.Decks.Add(
                new Deck
                {
                    D = start + d,
                    From = m > 0 ? a : -b,
                    To = m > 0 ? b : -a,
                    Len = len,
                    Height = height,
                    Ramp = flat ? 0 : 4.5,
                }
            );
    }
}
