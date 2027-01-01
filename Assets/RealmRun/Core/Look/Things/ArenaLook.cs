namespace RealmRun
{
    /// <summary>The mark on the floor, and the ones who wait on it.</summary>
    sealed class ArenaLook : ItemLook<Arena>
    {
        protected override void Draw(Look look, Pen pen, Run s, Arena arena)
        {
            pen.Home();
            look.Circle(s, arena.D, arena.Boss);
            foreach (var e in arena.Foes)
                look.DrawFoe(s, null, e, arena.D);
        }
    }
}
