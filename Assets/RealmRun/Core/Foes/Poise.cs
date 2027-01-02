namespace RealmRun
{
    /// <summary>What wears his guard down.</summary>
    sealed class Poise
    {
        public static readonly Poise Usual = new Poise();

        /// <summary>What a parry takes off his guard, and a perfect one.</summary>
        public double Parried = 3,
            Perfect = 5;

        /// <summary>Off, and the single parries of a flurry take nothing off it. Parrying all of them still breaks it.</summary>
        public bool FlurryWears = true;

        /// <summary>Scales what a hit takes off it while he winds up, whatever the weapon.</summary>
        public double Pressed = FightTuning.Pressed;

        public double Worn(bool perfect, bool flurry) =>
            flurry && !FlurryWears ? 0
            : perfect ? Perfect
            : Parried;
    }
}
