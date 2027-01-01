namespace RealmRun
{
    /// <summary>A low bar.</summary>
    sealed class StoneBarrierLook : ItemLook<Barrier>
    {
        protected override void Draw(Look look, Pen pen, Run s, Barrier bar)
        {
            pen.Home();
            Edges.Sides(bar.From, bar.To, out double w, out double x);
            pen.Row(StoneParts.Barrier, x, w, 0, -bar.D);
        }
    }
}
