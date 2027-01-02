using static RealmRun.Swings;

namespace RealmRun
{
    /// <summary>One blade. Some of them jump at you, the others cut as they run by.</summary>
    sealed class BladeDuellist : Duellist
    {
        public override PersonRole Role => Roles.Blade;
        public override double Size => 1.08;
        public override HeldModel Right => Parts.Saber;

        public override Swing SwingOf(Mob man) => man.Nerve < 0.5 ? Pounce : SlashLeft;

        public override bool Leaps(Swing swing) => swing.Springs;

        public override void Guard(Person f, Mob man, double time)
        {
            if (f.Move != null)
                f.Above(Clips.Ready, time % Clips.Ready.Length);
            else if (man.Alert)
                f.OnGuard(Clips.Ready, time, 0.25);
            else
                f.Wait(time, 0.25);
        }
    }
}
