using System;
using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>One kind of somebody you can meet, with everything that has to be ready before you do. Put it in a realm's Cast, and it is.</summary>
    public sealed class Creature
    {
        public readonly Role Role;

        /// <summary>How he is drawn on the run. Null for one you only meet in a fight: his Body does that.</summary>
        internal readonly ItemLook Look;

        /// <summary>His sounds that are not in Cues.</summary>
        public readonly IReadOnlyList<Cue> Cues;

        /// <summary>What he carries that is not in Parts.</summary>
        public readonly IReadOnlyList<Part> Parts;

        /// <summary>Who he may turn out to be. They come with him.</summary>
        public readonly IReadOnlyList<Creature> Guises;

        internal Creature(
            Role role,
            ItemLook look = null,
            IReadOnlyList<Cue> cues = null,
            IReadOnlyList<Part> parts = null,
            IReadOnlyList<Creature> guises = null
        )
        {
            Role = role;
            Look = look;
            Cues = cues ?? Array.Empty<Cue>();
            Parts = parts ?? Array.Empty<Part>();
            Guises = guises ?? Array.Empty<Creature>();
        }
    }
}
