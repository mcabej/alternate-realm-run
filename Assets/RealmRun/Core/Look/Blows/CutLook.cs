namespace RealmRun
{
    /// <summary>You read a cut from his blade, so there is no mark for it. Only the wave of one is drawn.</summary>
    sealed class CutLook : BlowLook
    {
        public override void Warn(Pen pen, Attack a, double d, double go) { }

        public override void Come(Pen pen, Attack a, double d, double left) => Wave(pen, 1.05, d, left, 0xe6f4ff);
    }
}
