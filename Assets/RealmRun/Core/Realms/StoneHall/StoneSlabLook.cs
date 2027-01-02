namespace RealmRun
{
    /// <summary>A block of dressed stone with a carved face.</summary>
    sealed class StoneSlabLook : ItemLook<Slab>
    {
        protected override void Draw(Cast cast, Pen pen, Run s, Slab slab)
        {
            pen.Home();
            Edges.Sides(slab.From, slab.To, out double w, out double x);
            pen.Put(StoneParts.Dressed, x, 1.6, -(slab.D + slab.Len / 2), w, 3.2, slab.Len, 0, 0, 0, Palette.Shaded);
            pen.Row(StoneParts.MonolithFace, x, w + 0.02, 0, -slab.D + 0.02);
        }
    }
}
