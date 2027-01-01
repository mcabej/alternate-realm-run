namespace RealmRun
{
    public static partial class FightTuning
    {
        public const double WaveTime = 0.85,
            LeapTime = 0.62,
            AwayAt = 8.5; // seconds a wave takes to reach you, seconds he is in the air, and how far off he goes

        public static ComboTuning Of(ComboKind k) => Combos[(int)k];

        public const double LateBy = 0.06; // a parry still counts this long after the blow lands
        public const double Spoil = 0.48; // tap this long before a blow, but outside the parry window, and the window shrinks. Do it twice and it is gone
        public const double OpenGood = 0.95,
            OpenPerfect = 1.35,
            OpenDodge = 1.15; // how long he stays open, in seconds
        public const double BeatTime = 0.42; // seconds between combo flicks
        public const double BrokenTime = 2.8; // how long you have to start a combo
        public const double Pressed = 1; // scales a hit on one who presses you while he winds up, whatever the weapon
    }
}
