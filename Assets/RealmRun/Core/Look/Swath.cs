namespace RealmRun
{
    /// <summary>The room a blow will pass through: a box round Middle, as far each way as these reach from side to side.</summary>
    readonly struct Swath
    {
        public readonly Vec Middle,
            Along,
            Across;
        public readonly double High;

        public Swath(Vec middle, Vec along, Vec across, double high)
        {
            Middle = middle;
            Along = along;
            Across = across;
            High = high;
        }

        /// <summary>Right across the hall at this height, d metres down.</summary>
        public static Swath Level(double height, double d) =>
            new Swath(new Vec(0, height, -d), new Vec(0, 0, -0.5), new Vec(Edges.Room * 2, 0, 0), 0.24);

        /// <summary>On the floor at y, from this spot on down the hall. turn: 0 is straight down it, and more is towards where X is more.</summary>
        public static Swath Floor(double x, double y, double d, double wide, double far, double turn = 0)
        {
            double sin = System.Math.Sin(turn),
                cos = System.Math.Cos(turn);
            var along = new Vec(sin * far, 0, -cos * far);
            return new Swath(new Vec(x, y, -d) + along * 0.5, along, new Vec(cos * wide, 0, sin * wide), 0);
        }

        /// <summary>A spot in it. Each goes from -0.5 to 0.5.</summary>
        public Vec At(double along, double across, double up) => Middle + Along * along + Across * across + new Vec(0, High * up, 0);
    }
}
