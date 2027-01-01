using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>A piece of music. It is cut to whole bars, with a little of what comes before the loop left on the front, so one copy can start under the end of the last.</summary>
    public sealed class Song
    {
        /// <summary>The files in Resources/Music that always run together. Only how loud each is changes.</summary>
        public readonly IReadOnlyList<string> Parts;
        public double Length,
            Lead,
            Bar;
        public bool Loops = true;

        /// <summary>The song it is the end of: it comes in at once, on a bar of that one.</summary>
        public Song After;

        public Song(string body, string drums = null) => Parts = drums == null ? new[] { body } : new[] { body, drums };

        public override string ToString() => Parts[0];
    }
}
