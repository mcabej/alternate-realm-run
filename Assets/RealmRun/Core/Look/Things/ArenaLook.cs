namespace RealmRun
{
    /// <summary>The mark on the floor, and the ones who wait on it.</summary>
    sealed class ArenaLook : ItemLook<Arena>
    {
        protected override void Draw(Look look, Pen pen, Run s, Arena arena)
        {
            pen.Home();
            pen.Box(Palette.Line, 0, 0.012, -(arena.D + 1.6), Edges.Room * 2, 0.02, 8);
            look.Circle(s, arena.D, arena.Boss);
            foreach (var e in arena.Foes)
                look.DrawFoe(s, null, e, arena.D);
        }
    }
}
