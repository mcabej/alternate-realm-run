using System;

namespace RealmRun
{
    /// <summary>Grates with embers under them, and the fire that stands on them.</summary>
    sealed class FireJetsLook : ItemLook<FireJets>
    {
        const double Peeps = 0.22, // how high it licks out before it goes off, of all it can
            Tall = 3.7;
        const int Fire = 0xff5a14;

        protected override void Draw(Cast cast, Pen pen, Run s, FireJets jets)
        {
            pen.Home();
            Edges.Sides(jets.From, jets.To, out double w, out double x);
            if (jets.Warns)
                Eclipse.Lift(pen, Swath.Floor(x, 0, jets.D - FireJets.Deep / 2, w, FireJets.Deep), 0.3 + 0.5 * jets.Warning, s.Time);
            int n = Math.Max(1, (int)Math.Round(w));
            double one = w / n,
                glow = Math.Max(jets.Warning, jets.Out);
            for (int i = 0; i < n; i++)
                pen.Put(TrapParts.FireGrate, x - w / 2 + (i + 0.5) * one, 0, -jets.D, one, 1, FireJets.Deep, 0, 0, 0, 0xffffff, glow);
            double high = jets.Shows(Peeps, 1);
            if (high <= 0.01)
                return;
            // three sheets one behind the other, so it is deep as you come past. Each is half a metre wider than the row, which Light.shader knows
            for (int k = 1; k >= -1; k--)
                pen.Put(
                    k == 0 ? Parts.Jet : Parts.JetEdge,
                    x,
                    Tall / 2,
                    -(jets.D + k * 0.35),
                    w + 0.5,
                    Tall,
                    1,
                    0,
                    0,
                    0,
                    Fire,
                    high * (k == 0 ? 1 : 0.88)
                );
        }

        protected override void Stir(Cast cast, Debris debris, CameraWork camera, Run s, FireJets jets)
        {
            if (jets.Out > 0.5)
                camera.Shake(0.03);
        }

        protected override void Sprung(Debris debris, CameraWork camera, FireJets jets, GameEvent e)
        {
            for (double x = jets.From + 0.5; x < jets.To; x++)
                debris.Chips(3, x, 0, e.Z, Fire, up: 7, w: 0.09);
            camera.Shake(0.1);
        }
    }
}
