using System;

namespace RealmRun
{
    /// <summary>How far off you may be at this gate and still be in time, in seconds.</summary>
    public sealed class Reflexes
    {
        readonly GateTuning gate;
        readonly Gear gear;

        public Reflexes(GateTuning gate, Gear gear)
        {
            this.gate = gate;
            this.gear = gear;
        }

        public double Parry => gate.Window * gear.Hunter.Eye * gear.Hand.Parry * (gear.Has(Power.Steady) ? 1.4 : 1);

        public double Perfect => Math.Min(0.075, gate.Window * 0.38);

        /// <summary>For the next flick of a combo.</summary>
        public double Beat => gate.Beat * gear.Hunter.Eye;
    }
}
