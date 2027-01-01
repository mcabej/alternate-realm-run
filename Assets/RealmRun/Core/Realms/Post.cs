using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>One place where you stop to fight a group.</summary>
    public sealed class Post
    {
        /// <summary>Who steps in, one by one, as others fall.</summary>
        public readonly IReadOnlyList<FoeMaker> Later;

        /// <summary>The groups that can wait there: who stands left, in the middle and right.</summary>
        public readonly IReadOnlyList<FoeMaker[]> Groups;

        public Post(FoeMaker[] later, params FoeMaker[][] groups)
        {
            Later = later;
            Groups = groups;
        }
    }
}
