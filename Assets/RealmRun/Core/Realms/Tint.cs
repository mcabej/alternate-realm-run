namespace RealmRun
{
    /// <summary>A colour of light. 1 is as bright as the screen gets, and light may be brighter than that.</summary>
    public readonly struct Tint
    {
        public readonly float R,
            G,
            B,
            A;

        public Tint(float r, float g, float b, float a = 1)
        {
            R = r;
            G = g;
            B = b;
            A = a;
        }
    }
}
