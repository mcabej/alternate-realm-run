namespace RealmRun
{
    public enum EventKind
    {
        // The run
        Jump,
        Slide,
        Kick,
        Wall,
        Land,
        Cut,
        Drop,
        Aim,
        Power,
        Life,
        Hurt,
        Lose,
        Win,

        // The fights
        Fight,
        Front,
        Join,
        Wind,
        Hit,
        Parry,
        Dodge,
        Swing,
        Early,
        Late,
        Break,
        Slash,
        Combo,
        Missed,
        Flurry,
        Stage,
        Kill,
        Go,

        // The duels on the run. Parry, Early and Late happen there too, and the brute and the king Clash
        Clash,
    }

    public enum HurtBy
    {
        Pit,
        Low,
        High,
        Tall,
        Shield,
        Lancer,
        Saw,
        Striker,
        CutBlow,
        LowBlow,
        HighBlow,
        SlamBlow,
    }

    /// <summary>
    /// Something that just happened, for the picture, the words and the buzzes. In a fight X and Z are where he stands:
    /// across the hall, and how far in front of you.
    /// </summary>
    public struct GameEvent
    {
        public EventKind Kind;
        public double X,
            Y,
            Z;
        public bool Flag; // Fight: the king. Cut: he was mid-swing. Hit: he was open. Parry: perfect. Slash, Combo: on the beat. Dodge: he is open now. Swing: the king landed a leap
        public int Number; // Fight: first strike, percent. Stage: which one
        public ItemKind Item; // Cut
        public FoeKind Foe; // Kill, Join, Front
        public BlowKind Blow; // Dodge, Swing
        public HurtBy Why; // Hurt
        public ComboKind? Combo; // Combo: nothing if it was dropped
        public char Way; // Slash: l, r, u or d
        public Power Power;
        public bool Far,
            IsFlurry; // Wind. Far on a Parry: his wave goes back at him
        public bool Pressed; // Hit: he was winding up
    }
}
