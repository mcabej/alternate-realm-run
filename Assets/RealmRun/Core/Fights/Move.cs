using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>One attack as he knows it: each blow, and seconds since the one before. The gate's pace scales the seconds.</summary>
    public sealed class Move
    {
        public readonly IReadOnlyList<(BlowKind Kind, double After)> Blows;
        public bool Far; // he jumps away, sends waves down the hall and comes back with a leap. A Cut is a white wave: parry it back at him
        public bool Flurry; // parry every cut of it and his guard breaks on the spot

        public Move(params (BlowKind, double)[] blows) => Blows = blows;
    }
}
