namespace RealmRun
{
    /// <summary>A low bar.</summary>
    sealed class BarrierLook : ItemLook<Barrier>
    {
        readonly Part bar;

        /// <param name="bar">A metre of it.</param>
        public BarrierLook(Part bar) => this.bar = bar;

        protected override void Draw(Cast cast, Pen pen, Run s, Barrier b)
        {
            pen.Home();
            Edges.Sides(b.From, b.To, out double w, out double x);
            pen.Row(bar, x, w, 0, -b.D);
        }
    }
}
