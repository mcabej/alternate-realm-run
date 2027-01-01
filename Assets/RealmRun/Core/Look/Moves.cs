namespace RealmRun
{
    /// <summary>What somebody is doing, and how far along he is.</summary>
    sealed class Moves
    {
        public const double Snap = 0.03; // seconds for two blades to meet once one is parried

        // Since: seconds into this. At: how far along the swing, see Swing.Time
        public Act Act;
        public double Since,
            At;
        public int Cue;
        public Swing Swing;

        public void Start(Act act)
        {
            Since = Act == Act.None ? 99 : 0;
            Act = act;
            Cue++;
        }
    }
}
