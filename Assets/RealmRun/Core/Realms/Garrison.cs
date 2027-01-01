using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>Who waits where you stop to fight on the way to the king, in every gate below a level.</summary>
    public sealed class Garrison
    {
        public readonly double Below;
        public readonly IReadOnlyList<Post> Posts;

        public Garrison(double below, params Post[] posts)
        {
            Below = below;
            Posts = posts;
        }
    }
}
