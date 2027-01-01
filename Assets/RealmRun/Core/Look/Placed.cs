namespace RealmRun
{
    /// <summary>A model in a spot. Glow means something else for each: how full a Bar is, how far a Slash has come, how bright a Wave burns.</summary>
    public struct Placed
    {
        public Part Part;
        public Mat Place;
        public int Color;
        public double Glow;
    }
}
