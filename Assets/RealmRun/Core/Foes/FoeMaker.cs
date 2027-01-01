namespace RealmRun
{
    /// <summary>One kind of foe, before he is there. x, z: where he stands. tough: times his guard. hardy: times his health.</summary>
    public delegate Foe FoeMaker(double x, double z, double tough, double hardy = 1);
}
