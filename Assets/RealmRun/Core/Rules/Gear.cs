using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>What you have with you on a trip, and what it lets you do.</summary>
    public sealed class Gear
    {
        public readonly Weapon Weapon;
        public readonly Hunter Hunter;
        public readonly List<Power> Powers = new List<Power>();

        public Gear(Weapon weapon, Hunter hunter)
        {
            Weapon = weapon;
            Hunter = hunter;
        }

        public WeaponTuning Hand => Tuning.Of(Weapon);

        public bool Has(Power p) => Powers.Contains(p);

        /// <summary>You go straight through shields.</summary>
        public bool Smashes => Hand.Smash || Has(Power.Smash);

        /// <summary>How far to the side you cut on the run.</summary>
        public double Reach => Hand.Reach + (Has(Power.Reach) ? 0.8 : 0);

        /// <summary>The powers that would still do something for you.</summary>
        public List<Power> Wanted()
        {
            var wanted = new List<Power>();
            for (var p = (Power)0; (int)p < Tuning.PowerCount; p++)
                if (!Has(p) && !(p == Power.Smash && Hand.Smash))
                    wanted.Add(p);
            return wanted;
        }
    }
}
