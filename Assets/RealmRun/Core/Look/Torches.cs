namespace RealmRun
{
    /// <summary>Where the light along the sides of a course comes from. Whatever a realm burns there has to be drawn at these spots, or less than a metre off.</summary>
    public static class Torches
    {
        /// <summary>Metres from the middle, above the floor, and between two on one side. The two sides take turns.</summary>
        public const double Out = Edges.Room - 0.5,
            Up = 3.9,
            Apart = 10;

        /// <summary>How far down the course one of them is. side: -1 or 1.</summary>
        internal static double At(int side, int nth) => (nth + (side < 0 ? 0.25 : 0.75)) * Apart;
    }
}
