using System;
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

        /// <summary>One of these steps in after all the others.</summary>
        public IReadOnlyList<FoeMaker> Last = Array.Empty<FoeMaker>();

        /// <summary>They stand so close that they cut in from the sides every other time, and one you parry falls against whoever is next.</summary>
        public bool Crowded;

        public Post(FoeMaker[] later, params FoeMaker[][] groups)
        {
            Later = later;
            Groups = groups;
        }
    }
}
