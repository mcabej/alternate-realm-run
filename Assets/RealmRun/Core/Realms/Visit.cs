using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>One trip through one gate, as far as the realm behind it needs to know.</summary>
    public sealed class Visit
    {
        public readonly GateTuning Gate;
        public readonly int Depth; // 1 for the first gate of a trip, 2 for the one after it
        public readonly bool Easiest; // the gate everybody starts with, so it opens gently
        public readonly IReadOnlyList<Power> Offer; // the powers you could still win

        public Visit(GateTuning gate, int depth, bool easiest, IReadOnlyList<Power> offer)
        {
            Gate = gate;
            Depth = depth;
            Easiest = easiest;
            Offer = offer;
        }
    }
}
