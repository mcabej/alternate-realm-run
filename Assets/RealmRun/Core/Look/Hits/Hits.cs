namespace RealmRun
{
    /// <summary>What hits look like in this run.</summary>
    sealed class Hits
    {
        readonly HitStyle plain,
            heavy;

        public Hits(Pen pen, Luck luck, Debris debris, CameraWork camera)
        {
            plain = new PlainHits(pen, luck, debris, camera);
            heavy = new HeavyHits(pen, luck, debris, camera);
            Clear();
        }

        public HitStyle Now { get; private set; }

        /// <summary>Another run begins.</summary>
        public void Clear()
        {
            Now = Trials.HeavyHits.On ? heavy : plain;
            Now.Clear();
        }
    }
}
