namespace RealmRun
{
    /// <summary>He shares everything with the grunt but his shield: see Look.Mobs.cs.</summary>
    sealed class ShieldmanLook : ItemLook<Shieldman>
    {
        protected override void Draw(Look look, Pen pen, Run s, Shieldman man)
        {
            look.DrawMob(s, man);
        }
    }
}
