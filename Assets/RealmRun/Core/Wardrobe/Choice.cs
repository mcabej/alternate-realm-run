namespace RealmRun
{
    /// <summary>One thing you can wear or be made of. The save keeps its Id, so never change that. What it is called on screen can change.</summary>
    public sealed class Choice
    {
        public readonly string Id,
            Name;

        /// <summary>The colour it is dyed in, if it has one to itself. A scar is only darker skin.</summary>
        public readonly Dye Dye;

        /// <summary>Nothing at all: no beard, no cape.</summary>
        public bool None => Id == "";

        internal Choice(string id, string name, Dye dye = null)
        {
            Id = id;
            Name = name;
            Dye = dye;
        }

        public override string ToString() => Id;
    }
}
