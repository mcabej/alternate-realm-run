using System;

namespace RealmRun
{
    /// <summary>A bed of spikes, and the plates in the floor they come out of.</summary>
    sealed class SpikesLook : ItemLook<Spikes>
    {
        const double Peep = 0.16; // how far the points show before they strike

        protected override void Draw(Cast cast, Pen pen, Run s, Spikes bed)
        {
            pen.Home();
            Edges.Sides(bed.From, bed.To, out double w, out double x);
            int rows = Math.Max(1, (int)Math.Round(bed.Len));
            double one = bed.Len / rows,
                up = bed.Shows(Peep, Spikes.High);
            if (bed.Warns)
                pen.Flat(Parts.Strip, x, 0.06, bed.D + bed.Len / 2, w, bed.Len, RamLook.Blink(s, true), 0.9);
            for (int k = 0; k < rows; k++)
            {
                double z = -(bed.D + (k + 0.5) * one);
                pen.Row(TrapParts.SpikePlate, x, w, 0, z);
                if (up > 0)
                    pen.Row(TrapParts.SpikeBed, x, w, up - Spikes.High, z);
            }
        }

        protected override void Sprung(Debris debris, CameraWork camera, Spikes bed, GameEvent e)
        {
            for (double x = bed.From + 0.5; x < bed.To; x += 1.2)
                debris.Dust(x, 0, e.Z + bed.Len / 2, 3, 4, 0, 0.16);
            camera.Shake(0.08);
        }
    }
}
