using System;
using static RealmRun.Tuning;

namespace RealmRun
{
    /// <summary>What you have earned at one gate: your chain, your first strike, and what the pay goes by.</summary>
    public sealed class Tally
    {
        public int Chain { get; private set; }
        public int BestChain { get; private set; }

        /// <summary>Seconds until the chain drops.</summary>
        public double ChainLeft { get; private set; }

        /// <summary>Towards your first strike, up to FullCharge.</summary>
        public double Charge { get; set; }
        public int Cuts { get; private set; }
        public int Hits { get; private set; }

        /// <summary>Blows that asked for an answer, and how many got one.</summary>
        public int Blows { get; private set; }
        public int Answered { get; private set; }
        public int Combos { get; private set; }

        readonly GateTuning gate;
        readonly Gear gear;

        public Tally(GateTuning gate, Gear gear)
        {
            this.gate = gate;
            this.gear = gear;
        }

        /// <summary>Seconds a chain lasts without a cut.</summary>
        public double ChainTime => gate.Hold * gear.Hand.Hold;

        /// <summary>How much faster your chain makes you.</summary>
        public double Haste => 1 + Math.Min(1, Chain / 40.0) * 0.28;

        public void AddCut()
        {
            Cuts++;
            AddChain();
            ChainLeft = ChainTime;
            Charge = Math.Min(FullCharge, Charge + 3.2 + Math.Min(4, Chain / 10.0));
        }

        public void AddChain()
        {
            Chain++;
            BestChain = Math.Max(BestChain, Chain);
        }

        public void AddCharge(double charge) => Charge = Math.Min(FullCharge, Charge + charge);

        public void AddCombo() => Combos++;

        public void AddHit()
        {
            Hits++;
            Chain = 0;
            ChainLeft = 0;
        }

        public void AddBlow(bool answered)
        {
            Blows++;
            if (answered)
                Answered++;
        }

        /// <summary>The chain lasts at least this much of its full time from now.</summary>
        public void KeepChain(double share) => ChainLeft = Math.Max(ChainLeft, ChainTime * share);

        /// <summary>Time passes on the run. True if it has just cost you your chain.</summary>
        public bool DropsChain(double dt)
        {
            if (Chain == 0 || (ChainLeft -= dt) > 0)
                return false;
            Chain = 0;
            return true;
        }

        /// <summary>0 to 100, for cutting the crowd, answering blows and staying unhurt.</summary>
        public double Points(int crowd) =>
            40 * Math.Min(1, Cuts / Math.Max(1, crowd * 0.65))
            + 35 * (Blows > 0 ? (double)Answered / Blows : 1)
            + 25 * Math.Max(0, 1 - Hits / 4.0);

        /// <summary>How many fifths of what the gate is worth you get.</summary>
        public int Fifths(int crowd)
        {
            double n = Points(crowd);
            return n >= 88 ? 5
                : n >= 74 ? 4
                : n >= 58 ? 3
                : n >= 42 ? 2
                : 1;
        }
    }
}
