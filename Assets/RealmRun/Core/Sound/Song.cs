using System;
using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>A piece of music.</summary>
    public sealed class Song
    {
        /// <summary>The files in Resources/Music that always run together. Only how loud each is changes.</summary>
        public readonly IReadOnlyList<string> Parts;

        /// <summary>Whether it goes round until something else comes on.</summary>
        public readonly bool Loops;

        /// <summary>In seconds, and only for a song that goes round: one bar, what stands before the first bar, and the whole file.</summary>
        public readonly double Bar,
            Lead,
            Length;

        /// <summary>The song it is the end of: it comes in at once, on a bar of that one.</summary>
        public readonly Song After;

        /// <summary>One that is heard once.</summary>
        public Song(string file) => Parts = new[] { file };

        /// <summary>
        /// One that goes round. The file is cut to whole bars, with a little of what comes before the loop left on the front (lead), so one
        /// copy can start under the end of the last.
        /// </summary>
        public Song(string body, int bars, double bar, double lead, string drums = null, Song after = null)
        {
            if (bar <= 0 || lead < 0 || lead >= bars * bar)
                throw new ArgumentException($"{body} cannot go round: {bars} bars of {bar} seconds after {lead}");
            if (after != null && !after.Loops)
                throw new ArgumentException($"{body} cannot come in on a bar of {after}, which is heard only once");
            Parts = drums == null ? new[] { body } : new[] { body, drums };
            Loops = true;
            Bar = bar;
            Lead = lead;
            Length = lead + bars * bar;
            After = after;
        }

        public override string ToString() => Parts[0];
    }
}
