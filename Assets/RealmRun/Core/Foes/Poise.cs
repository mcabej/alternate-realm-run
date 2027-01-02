namespace RealmRun
{
    /// <summary>What wears his guard down.</summary>
    sealed class Poise
    {
        public static readonly Poise Usual = new Poise();

        /// <summary>What a parry takes off his guard, and a perfect one.</summary>
        public double Parried = 3,
            Perfect = 5;

        /// <summary>Off, and only parrying a whole flurry does anything to it. That breaks it on the spot.</summary>
        public bool FlurryWears = true;

        /// <summary>Scales what a hit takes off it while he winds up, whatever the weapon.</summary>
        public double Pressed = FightTuning.Pressed;

        public double Worn(bool perfect, bool flurry) =>
            flurry && !FlurryWears ? 0
            : perfect ? Perfect
            : Parried;
    }
}
