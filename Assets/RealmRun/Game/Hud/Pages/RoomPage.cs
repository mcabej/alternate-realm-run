namespace RealmRun
{
    /// <summary>The page of one room of your base, which is on while you are in that room.</summary>
    abstract class RoomPage : PanelPage
    {
        readonly Room room;

        protected RoomPage(Stage stage, Session session, Room room, string name, float gap)
            : base(stage, session, name, gap)
        {
            this.room = room;
        }

        public sealed override bool Here => Session.Page == Page.Room && Session.Room == room;

        public override void Back() => Session.ShowMenu();
    }
}
