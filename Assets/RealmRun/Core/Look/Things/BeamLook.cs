using System;

namespace RealmRun
{
    /// <summary>A high bar, on posts where it does not reach the wall.</summary>
    sealed class BeamLook : ItemLook<Beam>
    {
        protected override void Draw(Look look, Pen pen, Run s, Beam beam)
        {
            pen.Home();
            Edges.Sides(beam.From, beam.To, out double w, out double x);
            pen.Row(Part.Beam, x, w, 0, -beam.D);
            if (Math.Abs(beam.From) < Edges.Room - 0.1)
                pen.Put(Part.Post, beam.From, 0, -beam.D);
            if (Math.Abs(beam.To) < Edges.Room - 0.1)
                pen.Put(Part.Post, beam.To, 0, -beam.D);
            pen.Box(Palette.Block, x, 1.85, -beam.D, w, 0.9, 0.4);
            pen.Box(Palette.Red, x, 1.3, -beam.D, w, 0.2, 0.44);
            if (Math.Abs(beam.From) < Edges.Room - 0.1)
                pen.Box(Palette.ManDark, beam.From, 1.15, -beam.D, 0.12, 2.3, 0.3);
            if (Math.Abs(beam.To) < Edges.Room - 0.1)
                pen.Box(Palette.ManDark, beam.To, 1.15, -beam.D, 0.12, 2.3, 0.3);
        }
    }
}
