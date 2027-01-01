namespace RealmRun
{
    /// <summary>He shares everything with the shieldman but his weapon: see Look.Mobs.cs.</summary>
    sealed class GruntLook : ItemLook<Grunt>
    {
        protected override void Draw(Look look, Pen pen, Run s, Grunt man)
        {
            look.DrawMob(s, man);
        }
    }
}
