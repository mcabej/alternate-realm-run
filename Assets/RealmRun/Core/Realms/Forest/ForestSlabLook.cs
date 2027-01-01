namespace RealmRun
{
    /// <summary>A crag.</summary>
    sealed class ForestSlabLook : ItemLook<Slab>
    {
        protected override void Draw(Cast cast, Pen pen, Run s, Slab slab)
        {
            pen.Home();
            Edges.Sides(slab.From, slab.To, out double w, out double x);
            pen.Put(ForestParts.Rock, x, 1.6, -(slab.D + slab.Len / 2), w, 3.2, slab.Len, 0, 0, 0, Palette.Shaded);
            pen.Row(ForestParts.Crag, x, w + 0.02, 0, -slab.D + 0.02);
            for (double d = 0.7; d < slab.Len; d += 2.5)
                pen.Put(ForestParts.Fern, x + w * 0.2 * (d % 2 - 1), 3.2, -(slab.D + d), 1.1, 1.1, 1.1, 0, d);
        }
    }
}
