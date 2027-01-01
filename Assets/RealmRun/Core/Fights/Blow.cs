namespace RealmRun
{
    // Beaten: you were out of its way as it landed
    public sealed class Blow
    {
        public BlowKind Kind;
        public Foe Foe;
        public bool Far,
            Beaten;
        public double After;

        /// <summary>He throws it from down the hall and comes flying in with it.</summary>
        public bool Leaps => Far && Kind.Leaps;

        /// <summary>He throws it from down the hall and stays there.</summary>
        public bool IsWave => Far && !Kind.Leaps;
    }
}
