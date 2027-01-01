using System;

namespace RealmRun
{
    /// <summary>A bough full of thorns, on a stake where it does not reach the bank.</summary>
    sealed class ForestBeamLook : ItemLook<Beam>
    {
        protected override void Draw(Look look, Pen pen, Run s, Beam beam)
        {
            pen.Home();
            Edges.Sides(beam.From, beam.To, out double w, out double x);
            pen.Row(ForestParts.Bough, x, w, 0, -beam.D);
            if (Math.Abs(beam.From) < Edges.Room - 0.1)
                pen.Put(ForestParts.Stake, beam.From, 0, -beam.D);
            if (Math.Abs(beam.To) < Edges.Room - 0.1)
                pen.Put(ForestParts.Stake, beam.To, 0, -beam.D);
        }
    }
}
