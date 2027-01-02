using static RealmRun.Tuning;

namespace RealmRun
{
    /// <summary>What the gates, and the hunters who beat them, are called.</summary>
    static class Ranks
    {
        const int LastLetter = 4; // the ones after it have names of their own

        /// <summary>A hunter who has beaten the king of this gate. -1: of none.</summary>
        public static string Hunter(int gate) =>
            gate < 0 ? "E-rank hunter"
            : gate > LastLetter ? Gates[gate].Title.Replace(" gate", " hunter")
            : Gates[gate].Name + "-rank hunter";

        /// <summary>The gate, in the middle of a sentence.</summary>
        public static string Gate(int gate) => gate > LastLetter ? "the " + Gates[gate].Title : "gate " + Gates[gate].Name;
    }
}
