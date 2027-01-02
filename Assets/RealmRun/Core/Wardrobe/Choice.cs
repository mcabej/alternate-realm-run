namespace RealmRun
{
    /// <summary>One thing you can wear or be made of. The save keeps its Id, so never change that. What it is called on screen can change.</summary>
    public sealed class Choice
    {
        public readonly string Id,
            Name;

        /// <summary>Nothing at all: no beard, no cape.</summary>
        public bool None => Id == "";

        internal Choice(string id, string name)
        {
            Id = id;
            Name = name;
        }

        public override string ToString() => Id;
    }
}
