namespace RealmRun
{
    /// <summary>The mark on the floor, and the ones who wait on it.</summary>
    sealed class ArenaLook : ItemLook<Arena>
    {
        readonly FoesLook foes;

        public ArenaLook(FoesLook foes) => this.foes = foes;

        protected override void Draw(Cast cast, Pen pen, Run s, Arena arena) => foes.DrawWaiting(s, arena);
    }
}
