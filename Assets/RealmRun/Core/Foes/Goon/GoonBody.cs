using static RealmRun.Swings;

namespace RealmRun
{
    sealed class GoonBody : Humanoid
    {
        public GoonBody()
            : base(Roles.Grunt) { }

        protected override HeldModel Right => Parts.Cleaver;

        public override Swing SwingOf(BlowKind blow, int nth, bool leaps) =>
            blow == BlowKind.Low ? Rising
            : blow == BlowKind.High ? SlashLeft
            : blow == BlowKind.Slam ? Overhead
            : nth % 2 == 1 ? SlashLeft
            : SlashRight;
    }
}
