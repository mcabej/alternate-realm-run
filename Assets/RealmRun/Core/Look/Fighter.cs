namespace RealmRun
{
    /// <summary>Somebody you fight, from one frame to the next.</summary>
    class Fighter : Stance
    {
        // the blow he is busy with, and which side it comes from: 1 his right, -1 his left
        public Blow Blow;
        public Swing Swing = Swings.SlashRight;
        public int Hand = 1;
        public double Winding,
            Face,
            Step,
            Shove,
            Jolt,
            JoltSide,
            Aside,
            X,
            D; // seconds he takes to wind up. Step: towards you. Shove: away from you. Jolt: shaken by a hit. Aside: how far he has sunk into the mist while somebody else is the one to watch, from 0 to 1

        // Caught: seconds left of him holding your blade off. Clash: seconds since you parried him. Down: seconds since he was beaten, and Falling: how many of those he was on his way down
        public double Clash = -1,
            Reel,
            Struck,
            After,
            Down = -1,
            Falling,
            Drift;
        public Drop Drop;
        public bool Rang,
            Clean,
            Guarded;
        public double Caught;
        public double Recoil,
            Flinch; // last frame's, to see when a new one starts
    }
}
