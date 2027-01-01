using System;
using static RealmRun.FightTuning;
using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>
    /// What makes the brute and the king fight on instead of taking turns. They hardly rest between attacks, so the next one is already
    /// coming while you hit them. Hits as they wind up count. Hit a closed guard too often, even then, and they knock your blade
    /// away and cut straight back. A combo throws them off you, and they come running back in.
    /// </summary>
    public sealed partial class Run
    {
        static bool Big(Foe e) => e != null && (e.Kind == FoeKind.Brute || e.Kind == FoeKind.King);

        /// <summary>He is winding up and has not committed yet. A hit now counts, but stay too long and you spoil your parry.</summary>
        public bool CanPress(Foe e)
        {
            var a = Fight?.Attack;
            return a != null && Big(e) && a.Foe == e && !a.Now.Far && a.Left >= Spoil;
        }

        // You hit a closed guard once too often: he knocks it aside and cuts straight back
        void Clash(Foe e)
        {
            // he cuts his own move short, and does it again next
            if (Fight.Attack != null && e.Kind == FoeKind.King)
                Fight.KingStep = Math.Max(0, Fight.KingStep - 1);
            e.Heat = 0;
            e.Patience = 2 + Math.Floor(chance.Next() * 2);
            SwingSide = -SwingSide;
            Freeze = Math.Max(Freeze, 0.05);
            StartAttack(e, 1, chance.Pick(Ripostes));
            Events.Add(
                new GameEvent
                {
                    Kind = EventKind.Clash,
                    X = e.X,
                    Z = e.Z,
                    Foe = e.Kind,
                }
            );
        }

        double BigRest(bool beaten) => beaten ? chance.Between(0.2, 0.35) : chance.Between(0.05, 0.25); // after an attack. The wind-up of the next one comes on top

        // Thrown back by a combo, then straight at you again
        void ThrowBack(Foe e)
        {
            e.Thrown = 0.3;
            Fight.Wait = 0.12;
        }

        void PlaceBig(Foe e, bool mine, double dt)
        {
            var f = Fight;
            double deep = 1.75 + (FightTuning.Of(e.Kind).Size - 1);
            e.Y = 0;
            if (e.Thrown > 0)
            {
                e.Z = Lerp(e.Z, 5.2, 1 - Math.Exp(-13 * dt));
                return;
            }
            if (mine)
            {
                e.X = Toward(e.X, Clamp(You.X, -2.6, 2.6), 7.5 * dt);
                e.Z = Lerp(e.Z, deep, 1 - Math.Exp(-7 * dt));
                return;
            }
            if (e.Open > 0)
            {
                e.Z = Lerp(e.Z, Math.Min(e.Z, 2.6), 1 - Math.Exp(-3.5 * dt));
                return;
            }
            e.X = Toward(e.X, Clamp(You.X * 0.8 + Math.Sin(f.Time * 2.1) * 1.3, -2.3, 2.3), 4.5 * dt);
            e.Z = Lerp(e.Z, f.Attack != null ? 3.5 : 2.7 + Math.Cos(f.Time * 2.7) * 0.4, 1 - Math.Exp(-5 * dt)); // he prowls, never stands
        }
    }
}
