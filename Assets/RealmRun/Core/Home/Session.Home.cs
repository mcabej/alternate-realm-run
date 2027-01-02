using System;

namespace RealmRun
{
    // The base: its rooms, and the time that goes by there
    public sealed partial class Session
    {
        public Forge Forge { get; private set; }
        public Mirror Mirror { get; private set; }
        public Room[] Rooms { get; private set; }

        /// <summary>The room you are in, or nothing.</summary>
        public Room Room { get; private set; }
        readonly Func<long> clock; // seconds since 1970

        void MakeRooms() =>
            Rooms = new Room[] { Forge = new Forge(this), Mirror = new Mirror(this, new Random((int)newSeed()).NextDouble) };

        public void Visit(Room room)
        {
            PassTime();
            Room = room;
            room.Enter();
            Page = Page.Room;
            PageChanged?.Invoke();
        }

        /// <summary>Something at home was bought, chosen or moved: write it down and show it.</summary>
        internal void Changed()
        {
            Saved?.Invoke();
            PageChanged?.Invoke();
        }

        /// <summary>Somebody comes back to the game after leaving it open behind something else.</summary>
        public void Return()
        {
            if (Run == null && PassTime())
                PageChanged?.Invoke();
        }

        // The moment it was last counted is kept in the same save as whatever that time earned, so nothing is ever counted twice or lost.
        // A clock that was put back gives nothing, and counting goes on from there
        bool PassTime()
        {
            long now = clock(),
                gone = Save.seen > 0 ? now - Save.seen : 0;
            Save.seen = now;
            if (gone <= 0)
                return false;
            foreach (var r in Rooms)
                r.Pass(gone);
            return true;
        }
    }
}
