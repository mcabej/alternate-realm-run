namespace RealmRun
{
    /// <summary>What wears his guard down, and what makes him angry enough to strike back.</summary>
    sealed class Poise
    {
        public static readonly Poise Usual = new Poise();

        /// <summary>What a parry takes off his guard, and a perfect one.</summary>
        public double Parried = 3,
            Perfect = 5;

        /// <summary>Scales what a hit takes off it while he winds up, whatever the weapon.</summary>
        public double Pressed = FightTuning.Pressed;

        /// <summary>Scales how angry a hit on his closed guard makes him: while he winds up, and once his blow is on its way.</summary>
        public double AngerPressed = 1,
            AngerLate = 1;
    }
}
