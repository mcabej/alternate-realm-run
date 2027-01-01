namespace RealmRun
{
    /// <summary>A model made to be held: its grip is at its origin and it points down its own -Z.</summary>
    public sealed class HeldModel : Model
    {
        public HeldModel(string name, Finish finish, string picture = "Parts", string file = "Parts")
            : base(name, finish, picture, file) { }
    }
}
