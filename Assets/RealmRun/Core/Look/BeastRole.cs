namespace RealmRun
{
    /// <summary>A creature with a skeleton of its own, and clips that were made for it.</summary>
    public sealed class BeastRole : Role
    {
        public readonly Skeleton Skeleton;

        /// <summary>Its right eye, as it was modelled: metres across, up and ahead of the spot it stands on.</summary>
        public readonly Vec Eye;

        internal override Tumble Tumble { get; }

        internal BeastRole(string name, int many, Skeleton skeleton, Finish finish, Tint? eyes, Vec eye, Tumble tumble, double face = 1.4)
            : base(name, many, finish, eyes, face)
        {
            Skeleton = skeleton;
            Eye = eye;
            Tumble = tumble;
        }

        public override string Head => Skeleton.Head;

        // Its muzzle stands out in front of its head
        public override Vec FaceAt(Vec head) => (head + new Vec(0, Eye.Y, Eye.Z)) * 0.5;
    }
}
