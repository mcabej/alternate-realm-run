using System;

namespace RealmRun
{
    /// <summary>The base: its rooms, and the time that goes by there.</summary>
    public sealed class Home
    {
        public readonly Forge Forge;
        public readonly Mirror Mirror;
        public readonly Room[] Rooms;

        readonly SaveData save;
        readonly Func<long> clock;

        /// <summary>changed: called when something at home was bought, chosen or moved. clock: seconds since 1970. chance: for the mirror's surprises.</summary>
        internal Home(SaveData save, Action changed, Func<long> clock, Func<double> chance)
        {
            this.save = save;
            this.clock = clock;
            Rooms = new Room[] { Forge = new Forge(save, changed), Mirror = new Mirror(save, changed, chance) };
        }

        /// <summary>A gate is over, won or lost.</summary>
        internal void Hear(Report report)
        {
            foreach (var room in Rooms)
                room.Hear(report);
        }

        /// <summary>
        /// Counts the time since the last time it was called. True if there was any. The moment is kept in the same save as whatever that time
        /// earned, so nothing is ever counted twice or lost. A clock that was put back gives nothing, and counting goes on from there.
        /// </summary>
        internal bool PassTime()
        {
            long now = clock(),
                gone = save.seen > 0 ? now - save.seen : 0;
            save.seen = now;
            if (gone <= 0)
                return false;
            foreach (var room in Rooms)
                room.Pass(gone);
            return true;
        }
    }
}
