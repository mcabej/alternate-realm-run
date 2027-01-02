namespace RealmRun
{
    /// <summary>The ones who wait for you there. What stands round them is in LostBlades.</summary>
    sealed class ArenaLook : ItemLook<Arena>
    {
        readonly FoesLook foes;

        public ArenaLook(FoesLook foes) => this.foes = foes;

        protected override void Draw(Cast cast, Pen pen, Run s, Arena arena) => foes.DrawWaiting(s, arena);
    }
}
