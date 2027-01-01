namespace RealmRun
{
    /// <summary>A creature with a skeleton of its own, and clips that were made for it.</summary>
    public sealed class BeastRole : Role
    {
        /// <summary>The bones its model has to have: all others hang from the first one, and the eyes are in the second.</summary>
        public const string Hips = "hips",
            Head = "head";

        /// <summary>Its right eye, as it was modelled: metres across, up and ahead of the spot it stands on.</summary>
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
