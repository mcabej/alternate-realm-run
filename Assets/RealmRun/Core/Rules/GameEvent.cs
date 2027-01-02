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

        // A trap went off
        Trap,
    }

    /// <summary>
    /// Something that just happened, for the picture, the words and the buzzes. In a fight X, Y and Z are where he stands:
    /// across the hall, how high, and how far in front of you, but for those that only name the Foe. X of a Swing is where it lands.
    /// </summary>
    public struct GameEvent
    {
        public EventKind Kind;
        public double X,
            Y,
            Z;
        public bool Flag; // Fight: the king. Cut: he was mid-swing. Hit: he was open. Parry: perfect. Slash, Combo: on the beat. Dodge: he is open now. Swing: the king landed a leap
        public int Number; // Fight: first strike, percent. Wind: how many blows
        public Mob Mob; // Cut, Aim
        public Item Item; // Hurt: what did it on the run, or nothing. Trap: X is where it struck across the hall, and Z how far down it
        public Foe Foe; // Kill, Join, Front, Wind, Stage, and Clash in a fight
        public BlowKind Blow; // Swing
        public string Why; // Hurt
        public ComboKind? Combo; // Combo: nothing if it was dropped
        public char Way; // Slash: l, r, u or d
        public Power Power;
        public bool Far,
            IsFlurry; // Wind. Far on a Parry: his wave goes back at him
        public bool Pressed; // Hit: he was winding up
    }
}
