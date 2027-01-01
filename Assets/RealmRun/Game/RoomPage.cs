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

        /// <summary>You have just come in. Show follows.</summary>
        public virtual void Open() { }

        /// <summary>The screen has another size now. All in points: how high it is, and how much of it at the top and at the bottom belongs to the phone.</summary>
        public virtual void Fit(float high, float top, float bottom) { }
    }
}
