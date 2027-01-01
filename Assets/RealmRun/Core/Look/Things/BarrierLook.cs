namespace RealmRun
{
    /// <summary>A low bar.</summary>
    sealed class BarrierLook : ItemLook<Barrier>
    {
        protected override void Draw(Look look, Pen pen, Run s, Barrier bar)
        {
            pen.Home();
            Edges.Sides(bar.From, bar.To, out double w, out double x);
            pen.Row(Part.Barrier, x, w, 0, -bar.D);
            pen.Box(Palette.Block, x, 0.3, -bar.D, w, 0.6, 0.4);
            pen.Box(Palette.Red, x, 0.68, -bar.D, w, 0.18, 0.44);
        }
    }
}
