namespace RealmRun
{
    /// <summary>A person. He moves by the clips that all people share, whatever his proportions are.</summary>
    public sealed class PersonRole : Role
    {
        static readonly Tumble tumble = new Tumble(Clips.Fall, from: 0.12, pace: 1.3);

        internal override Tumble Tumble => tumble;

        public PersonRole(string name, int many, Finish finish, Tint? eyes, double face = 0.56)
            : base(name, many, finish, eyes, face) { }

        public override string Head => "head";

        public override Vec FaceAt(Vec head) => head + new Vec(0, Face * 0.12, 0);

        public PersonRole(string name, int many)
            : this(name, many, Finish.Bone, new Tint(0.66f, 0.55f, 1)) { }
    }
}
