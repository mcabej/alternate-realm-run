using static RealmRun.Swings;

namespace RealmRun
{
    sealed class BladeBody : Humanoid
    {
        public BladeBody()
            : base(Roles.Blade) { }

        protected override HeldModel Right => Parts.Saber;

        public override Swing SwingOf(BlowKind blow, int nth, bool leaps) =>
            blow == BlowKind.Low ? Rising
            : blow == BlowKind.High ? SlashLeft
            : blow == BlowKind.Slam ? Pounce
            : nth % 2 == 1 ? Sweep
            : Overhead;
    }
}
