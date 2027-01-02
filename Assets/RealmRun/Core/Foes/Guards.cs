namespace RealmRun
{
    /// <summary>The foes that any realm may post on the way to its king.</summary>
    static class Guards
    {
        public static readonly FoeMaker Goon = (x, z, tough, hardy) => new Goon(x, z, tough, hardy);
        public static readonly FoeMaker Blade = (x, z, tough, hardy) => new Blade(x, z, tough, hardy);
        public static readonly FoeMaker Twin = (x, z, tough, hardy) => new Twin(x, z, tough, hardy);
        public static readonly FoeMaker Brute = (x, z, tough, hardy) => new Brute(x, z, tough, hardy);
        public static readonly FoeMaker BladeChampion = (x, z, tough, hardy) => new BladeChampion(x, z, tough, hardy);
        public static readonly FoeMaker BruteChampion = (x, z, tough, hardy) => new BruteChampion(x, z, tough, hardy);
        public static readonly FoeMaker YoungTwin = (x, z, tough, hardy) => new YoungTwin(x, z, tough, hardy);
    }
}
