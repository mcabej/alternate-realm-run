namespace RealmRun
{
    /// <summary>You read a cut from his blade, so there is no mark for it. Only the wave of one is drawn.</summary>
    sealed class CutLook : BlowLook
    {
        public override void Warn(Look look, Attack a, double d, double go) { }

        public override void Come(Look look, Attack a, double d, double left) => look.Wave(1.05, d, left, 0xe6f4ff);
    }
}
