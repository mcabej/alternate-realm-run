using System;
using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>What a realm sounds like.</summary>
    public sealed class Soundscape
    {
        /// <summary>His foot on its ground.</summary>
        public readonly Cue Step;

        /// <summary>What goes on all round him: a file in Resources/Sounds that loops.</summary>
        public readonly string Around;

        /// <summary>The music as he runs, as he fights the king, and in the king's last stage.</summary>
        public readonly Song Run,
            King,
            Last;

        /// <summary>Every sound of the place itself that is not in Cues. Whoever is in it brings his own.</summary>
        public readonly IReadOnlyList<Cue> Own;

        public Soundscape(Cue step, string around, Song run, Song king, Song last, IReadOnlyList<Cue> own = null)
        {
            Step = step;
            Around = around;
            Own = own ?? Array.Empty<Cue>();
            Run = run;
            King = king;
            Last = last;
        }
    }
}
