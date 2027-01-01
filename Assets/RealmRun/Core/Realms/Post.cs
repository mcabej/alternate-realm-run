using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>One place where you stop to fight a group.</summary>
    public sealed class Post
    {
        /// <summary>Who steps in, one by one, as others fall.</summary>
        public readonly IReadOnlyList<FoeKind> Later;

        /// <summary>The groups that can wait there: who stands left, in the middle and right.</summary>
        public readonly IReadOnlyList<FoeKind[]> Groups;

        public Post(FoeKind[] later, params FoeKind[][] groups)
        {
            Later = later;
            Groups = groups;
        }
    }
}
