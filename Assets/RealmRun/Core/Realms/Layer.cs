using static RealmRun.Tuning;

namespace RealmRun
{
    /// <summary>Lays one piece into a course, mirrored if asked.</summary>
    public sealed class Layer
    {
        readonly Course course;
        readonly Chance chance;
        readonly int m;
        readonly double start,
            k;

        /// <summary>Seconds more than usual that a trap shows itself before it strikes.</summary>
        public double Notice;

        public Layer(Course course, Chance chance, bool mirrored, double start, double stretch)
        {
            this.course = course;
            this.chance = chance;
            m = mirrored ? -1 : 1;
            this.start = start;
            k = stretch;
        }

        /// <summary>Puts anything down, d metres into the piece. Everything below is short for this.</summary>
        public void Put(double d, Item i)
        {
            i.D = start + d * k;
            if (m < 0)
                i.Mirror();
            i.Placed(chance);
            course.Items.Add(i);
        }

        public void Enemy(double d, double x, double y = 0) => Put(d, new Grunt { X = x, Y = y });

        /// <summary>He always charges at you.</summary>
        public void Rusher(double d, double x, double y = 0) =>
            Put(
                d,
                new Grunt
                {
                    X = x,
                    Y = y,
                    Mood = Mood.Rush,
                }
            );

        public void Striker(double d, double x) => Put(d, new Grunt { X = x, Mood = Mood.Strike });

        /// <summary>A row of the crowd, so many metres apart. 0: side by side.</summary>
        public void Crowd(double d, double apart, params double[] across)
        {
            for (int n = 0; n < across.Length; n++)
                Enemy(d + n * apart, across[n]);
        }

        /// <summary>Rushers one behind the other, so many metres apart.</summary>
        public void File(double d, double apart, params double[] across) => Above(0, d, apart, across);

        /// <summary>The same, on a deck so high.</summary>
        public void Above(double height, double d, double apart, params double[] across)
        {
            for (int n = 0; n < across.Length; n++)
                Rusher(d + n * apart, across[n], height);
        }

        /// <summary>Rushers side by side.</summary>
        public void Rank(double d, params double[] across) => File(d, 0, across);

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
                    Middle = x,
                    Y = y,
                    Swing = swing,
                }
            );

        /// <summary>Its lane reaches len metres further than d.</summary>
        public void Boulder(double d, double x, double len) => Put(d, new Boulder { X = x, Len = len });

        public void Ball(double d) => Put(d, new WreckingBall());

        /// <summary>side: the wall it comes out of, -1 or 1. reach: how far past the middle it comes.</summary>
        public void Ram(double d, int side, double reach = 0.3) =>
            Put(d, new Ram(Notice) { From = side < 0 ? -HalfWidth : -reach, To = side < 0 ? reach : HalfWidth });

        public void Spikes(double d, double a, double b, double len) =>
            Put(
                d,
                new Spikes(Notice)
                {
                    From = a,
                    To = b,
                    Len = len,
                }
            );

        /// <summary>side: the wall they come out of, -1 or 1. high: slide under them, or else jump them.</summary>
        public void Darts(double d, int side, bool high) =>
            Put(
                d,
                new Darts(Notice)
                {
                    Side = side,
                    High = high,
                    Len = 1.5,
                }
            );

        /// <summary>A row of fire from wall to wall, but for a gap 2.2 metres wide. gap: where its middle is.</summary>
        public void Fire(double d, double gap)
        {
            const double half = 1.1;
            if (gap - half > -HalfWidth + 0.5)
                Put(d, new FireJets(Notice) { From = -HalfWidth, To = gap - half });
            if (gap + half < HalfWidth - 0.5)
                Put(d, new FireJets(Notice) { From = gap + half, To = HalfWidth });
        }

        public void Gate(double d) => Put(d, new Portcullis(Notice));

        /// <summary>It holds everywhere but from a to b.</summary>
        public void Weak(double d, double a, double b, double len) =>
            Put(
                d,
                new WeakFloor(Notice)
                {
                    From = a,
                    To = b,
                    Len = len,
                }
            );

        public void Pit(double d, double a, double b, double len) =>
            course.Pits.Add(
                new Pit
                {
                    D = start + d * k,
                    From = m > 0 ? a : -b,
                    To = m > 0 ? b : -a,
                    Len = len,
                }
            );

        public void Deck(double d, double a, double b, double len, double height, bool flat = false) =>
            course.Decks.Add(
                new Deck
                {
                    D = start + d * k,
                    From = m > 0 ? a : -b,
                    To = m > 0 ? b : -a,
                    Len = len,
                    Height = height,
                    Ramp = flat ? 0 : 4.5,
                }
            );
    }
}
