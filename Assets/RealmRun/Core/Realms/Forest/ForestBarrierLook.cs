namespace RealmRun
{
    /// <summary>A fallen trunk.</summary>
    sealed class ForestBarrierLook : ItemLook<Barrier>
    {
        protected override void Draw(Look look, Pen pen, Run s, Barrier bar)
        {
            pen.Home();
            Edges.Sides(bar.From, bar.To, out double w, out double x);
            pen.Row(ForestParts.Log, x, w, 0, -bar.D);
        }
    }
}
