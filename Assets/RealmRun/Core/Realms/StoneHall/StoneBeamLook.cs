using System;

namespace RealmRun
{
    /// <summary>A high bar, on posts where it does not reach the wall.</summary>
    sealed class StoneBeamLook : ItemLook<Beam>
    {
        protected override void Draw(Look look, Pen pen, Run s, Beam beam)
        {
            pen.Home();
            Edges.Sides(beam.From, beam.To, out double w, out double x);
            pen.Row(StoneParts.Beam, x, w, 0, -beam.D);
            if (Math.Abs(beam.From) < Edges.Room - 0.1)
                pen.Put(StoneParts.Post, beam.From, 0, -beam.D);
            if (Math.Abs(beam.To) < Edges.Room - 0.1)
                pen.Put(StoneParts.Post, beam.To, 0, -beam.D);
        }
    }
}
