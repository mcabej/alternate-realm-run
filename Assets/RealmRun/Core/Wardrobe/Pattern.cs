namespace RealmRun
{
    /// <summary>One mesh somebody is put together from. File: its name in Resources/Models/Wardrobe.</summary>
    public readonly struct Pattern
    {
        public readonly string File,
            Mesh;

        internal Pattern(string file, string mesh)
        {
            File = file;
            Mesh = mesh;
        }

        public override string ToString() => $"{File}/{Mesh}";
    }
}
