using System;
using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>A place on somebody where one thing out of a few goes, such as a fringe or a cape.</summary>
    public sealed class Slot
    {
        /// <summary>The save keeps this, so never change it.</summary>
        public readonly string Id;
        public readonly string Name;

        /// <summary>The first one is what somebody has who never chose.</summary>
        public readonly IReadOnlyList<Choice> Choices;

        internal Slot(string id, string name, params Choice[] choices)
        {
            Id = id;
            Name = name;
            Choices = choices;
        }

        /// <summary>The one with this Id, or the first if this version of the game does not know it.</summary>
        public Choice Find(string id)
        {
            foreach (var c in Choices)
                if (c.Id == id)
                    return c;
            return Choices[0];
        }

        /// <summary>The one this many further, and round again at the end.</summary>
        public Choice Next(Choice from, int way)
        {
            int at = 0;
            for (int i = 0; i < Choices.Count; i++)
                if (Choices[i] == from)
                    at = i;
            return Choices[((at + way) % Choices.Count + Choices.Count) % Choices.Count];
        }

        public override string ToString() => Id;
    }
}
