namespace RealmRun
{
    /// <summary>A creature with a skeleton of its own, and clips that were made for it. Its model needs a bone called hips, and one called head.</summary>
    public sealed class BeastRole : Role
    {
        /// <summary>Its left eye when it stands still: metres across, up and ahead of the spot it stands on.</summary>
        public readonly Vec Eye;

        internal override Tumble Tumble { get; }

        internal BeastRole(string name, int many, Finish finish, Tint? eyes, Vec eye, Tumble tumble)
            : base(name, many, finish, eyes)
        {
            Eye = eye;
            Tumble = tumble;
        }
    }
}
