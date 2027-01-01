namespace RealmRun
{
    /// <summary>A Cut can be parried. The others are red: jump a Low one, slide under a High one, step off a Slam.</summary>
    public enum BlowKind
    {
        Cut,
        Low,
        High,
        Slam,
    }

    // Beaten: you were out of its way as it landed
    public sealed class Blow
    {
        public BlowKind Kind;
        public Foe Foe;
        public bool Far,
            Beaten;
        public double After;
    }
}
