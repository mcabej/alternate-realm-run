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

        void Add(ItemKind kind, double d, double x, double y, Mood mood = Mood.None)
        {
            var i = new Item
            {
                Kind = kind,
                D = start + d * k,
                X = x,
                Y = y,
                Mood = mood,
            };
            run.Rouse(i);
            run.Items.Add(i);
        }

        void Span(ItemKind kind, double d, double a, double b, double len = 0) =>
            run.Items.Add(
                new Item
                {
                    Kind = kind,
                    D = start + d,
                    From = m > 0 ? a : -b,
                    To = m > 0 ? b : -a,
                    Len = len,
                }
            );

        public void Enemy(double d, double x, double y = 0) => Add(ItemKind.Enemy, d, x * m, y);

        public void Fighter(double d, double x) => Add(ItemKind.Enemy, d, x * m, 0, Mood.Duel);

        public void Blocker(double d, double x) => Add(ItemKind.Enemy, d, x * m, 0, Mood.Block);

        public void Shield(double d, double x, double y = 0) => Add(ItemKind.Shield, d, x * m, y);

        public void Lancer(double d, double x) => Add(ItemKind.Lancer, d, x * m, 0);

        public void Climber(double d, int side) => Add(ItemKind.Climber, d, HalfWidth * side * m, 1.5);

        public void Low(double d, double a, double b) => Span(ItemKind.Low, d, a, b);

        public void High(double d, double a, double b) => Span(ItemKind.High, d, a, b);

        public void Tall(double d, double a, double b, double len) => Span(ItemKind.Tall, d, a, b, len);

        public void Saw(double d, double x, double swing, double y = 0) =>
            run.Items.Add(
                new Item
                {
                    Kind = ItemKind.Saw,
                    D = start + d,
                    X0 = x * m,
                    X = x * m,
                    Y = y,
                    Swing = swing,
                    Phase = run.Rand() * 6.28,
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
