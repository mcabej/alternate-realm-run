namespace RealmRun
{
    /// <summary>What wears his guard down.</summary>
    sealed class Poise
    {
        public static readonly Poise Usual = new Poise();

        /// <summary>What a parry takes off his guard, and a perfect one.</summary>
        public double Parried = 3,
            Perfect = 5;

        /// <summary>Scales what a hit takes off it while he winds up, whatever the weapon.</summary>
        public double Pressed = FightTuning.Pressed;
    }
}
