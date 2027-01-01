using System;
using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>What just happened, for the picture, the sound and the words, and how long everything holds still for it.</summary>
    public sealed class Moment
    {
        /// <summary>Since somebody last cleared them.</summary>
        public readonly List<GameEvent> Events = new List<GameEvent>();

        /// <summary>Seconds left of the short stop when a blow lands.</summary>
        public double Freeze;

        /// <summary>The side your blade comes from next: -1 or 1.</summary>
        public int SwingSide = 1;

        public void Add(GameEvent e) => Events.Add(e);

        public void Say(EventKind kind) => Add(new GameEvent { Kind = kind });

        public void OtherSide() => SwingSide = -SwingSide;

        public void FreezeAtLeast(double seconds) => Freeze = Math.Max(Freeze, seconds);
    }
}
