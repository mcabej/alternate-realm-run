using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>The bones the game has to find in a creature, by the names they have in its model.</summary>
    public sealed class Skeleton
    {
        /// <summary>All others hang from it.</summary>
        public readonly string Hips;

        /// <summary>The bones that turn with its look, from the lowest up to its head.</summary>
        public readonly IReadOnlyList<string> Neck;

        public string Head => Neck[Neck.Count - 1];

        public Skeleton(string hips, params string[] neck)
        {
            Hips = hips;
            Neck = neck;
        }

        /// <summary>The fox of Mesh2Motion, and whoever was made from it.</summary>
        public static readonly Skeleton Fox = new Skeleton("hips", "spine_4", "spine_5", "head");
    }
}
