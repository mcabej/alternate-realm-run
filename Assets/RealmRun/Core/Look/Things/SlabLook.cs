namespace RealmRun
{
    /// <summary>A block of dressed stone with a carved face.</summary>
    sealed class SlabLook : ItemLook<Slab>
    {
        protected override void Draw(Look look, Pen pen, Run s, Slab slab)
        {
            pen.Home();
            Edges.Sides(slab.From, slab.To, out double w, out double x);
            pen.Put(Part.Dressed, x, 1.6, -(slab.D + slab.Len / 2), w, 3.2, slab.Len, 0, 0, 0, Palette.Shaded);
            pen.Row(Part.MonolithFace, x, w + 0.02, 0, -slab.D + 0.02);
            pen.Box(Palette.Block, x, 1.6, -(slab.D + slab.Len / 2), w, 3.2, slab.Len);
            pen.Box(Palette.Red, x, 1.6, -slab.D + 0.04, w + 0.02, 3.22, 0.1);
        }
    }
}
