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

        /// <summary>Every cue that is not in Cues, so that they can be got ready before the run.</summary>
        public readonly IReadOnlyList<Cue> Own;

        public Soundscape(Cue step, string around, IReadOnlyList<Cue> own, Song run, Song king, Song last)
        {
            Step = step;
            Around = around;
            Own = own;
            Run = run;
            King = king;
            Last = last;
        }
    }
}
