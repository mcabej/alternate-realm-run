using System;

namespace RealmRun
{
    /// <summary>A high bar, on posts where it does not reach the edge.</summary>
    sealed class BeamLook : ItemLook<Beam>
    {
        readonly Part beam,
            post;

        /// <param name="beam">A metre of it.</param>
        public BeamLook(Part beam, Part post)
        {
            this.beam = beam;
            this.post = post;
        }

        protected override void Draw(Cast cast, Pen pen, Run s, Beam b)
        {
            pen.Home();
            Edges.Sides(b.From, b.To, out double w, out double x);
            pen.Row(beam, x, w, 0, -b.D);
            if (Math.Abs(b.From) < Edges.Room - 0.1)
                pen.Put(post, b.From, 0, -b.D);
            if (Math.Abs(b.To) < Edges.Room - 0.1)
                pen.Put(post, b.To, 0, -b.D);
        }
    }
}
