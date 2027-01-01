namespace RealmRun
{
    /// <summary>Somebody you fight who goes on four legs, from one frame to the next.</summary>
    sealed class Prowler : Fighter
    {
        public readonly Grounding Grounding = new Grounding();

        // Swung: how far along his swing he was, see Swing.Time. Aside: how far he is turned away from you, in radians. Watchful: how much his head is not. Rounds: how many he has walked. High: how high the rules had him
        public double Swung,
            Aside,
            Watchful,
            Rounds,
            High;
    }
}
