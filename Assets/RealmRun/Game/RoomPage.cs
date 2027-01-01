using UnityEngine;

namespace RealmRun
{
    /// <summary>The screen of one room of your base. Build it on Panel once, and Show puts the latest on it. The hud lists them all and opens the one you are in.</summary>
    public abstract class RoomPage
    {
        protected readonly Session Session;
        protected SaveData Save => Session.Save;
        readonly Room room;
        public RectTransform Panel { get; protected set; }

        protected RoomPage(Session session, Room room)
        {
            Session = session;
            this.room = room;
        }

        public bool Here => Session.Page == Page.Room && Session.Room == room;
        public abstract void Show();
    }
}
