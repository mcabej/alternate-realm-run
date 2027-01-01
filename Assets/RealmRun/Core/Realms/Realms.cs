namespace RealmRun
{
    /// <summary>Which realm is behind which gate.</summary>
    public static class Realms
    {
        static readonly Realm stoneHall = new StoneHall();

        public static Realm Behind(int tier) => stoneHall;
    }
}
