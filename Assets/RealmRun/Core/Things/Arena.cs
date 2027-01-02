using System;
using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>Where a stretch ends in a fight.</summary>
    public sealed class Arena : Item
    {
        // who waits here, and who steps in later
        public bool Boss,
            Crowded;
        public List<Foe> Foes;
        public List<FoeMaker> More;

        internal override void Meet(Run run, double away, double gap, double dt)
        {
            if (away <= 0)
                run.StartFight(this);
        }

        internal override bool Blocks(Mob who, double x, double d) => Math.Abs(D - d) < 2;
    }
}
