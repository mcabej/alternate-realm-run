namespace RealmRun
{
    /// <summary>A light that burns for one frame.</summary>
    public struct Lamp
    {
        public Vec At;
        public double Reach, // metres
            Strength;
        public int Color;
    }
}
