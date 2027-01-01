namespace RealmRun
{
    /// <summary>One thing you can wear or be made of. The save keeps its Id, so never change that. What it is called on screen can change.</summary>
    public sealed class Choice
    {
        public readonly string Id,
            Name;

        /// <summary>Nothing at all: no beard, no cape.</summary>
        public bool None => Id == "";

        /// <summary>The models that are put together for it, in Resources/Models/Wardrobe.</summary>
        public readonly string[] Pieces;

        internal Choice(string id, string name, params string[] pieces)
        {
            Id = id;
            Name = name;
            Pieces = id == "" || pieces.Length > 0 ? pieces : new[] { id };
        }

        public override string ToString() => Id;
    }
}
