namespace RealmRun
{
    /// <summary>Somebody you fight, from one frame to the next.</summary>
    sealed class Fighter : Stance
    {
        // the blow he is busy with, and which side it comes from: 1 his right, -1 his left
        public Blow Blow;
        public Swing Swing = Swings.SlashRight;
        public BlowKind Met; // the one you parried last
        public int Hand = 1;
        public double Winding,
            Face,
            Step,
            Shove,
            Jolt,
            JoltSide,
            X,
            D; // seconds he takes to wind up. Step: towards you. Shove: away from you. Jolt: shaken by a hit

        // Caught: seconds left of him holding your blade off. Clash: seconds since you parried him. Down: seconds since he fell
        public double Clash = -1,
            Reel,
            Struck,
            After,
            Down = -1,
            Drift;
        public bool Rang,
            Clean,
            Guarded;
        public double Caught;
        public double Recoil,
            Flinch; // last frame's, to see when a new one starts
    }
}
