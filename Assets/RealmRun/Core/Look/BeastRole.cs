namespace RealmRun
{
    /// <summary>A creature with a skeleton of its own, and clips that were made for it.</summary>
    public sealed class BeastRole : Role
    {
        public readonly Skeleton Skeleton;

        /// <summary>Its right eye, as it was modelled: metres across, up and ahead of the spot it stands on.</summary>
        public readonly Vec Eye;

        internal override Tumble Tumble { get; }

        internal BeastRole(string name, int many, Skeleton skeleton, Finish finish, Tint? eyes, Vec eye, Tumble tumble)
            : base(name, many, finish, eyes)
        {
            Skeleton = skeleton;
            Eye = eye;
            Tumble = tumble;
        }
    }
}
