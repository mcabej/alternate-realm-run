namespace RealmRun
{
    /// <summary>How somebody stands when there is nothing to do. Whole clips, and nothing is done to them.</summary>
    public sealed class Bearing
    {
        /// <summary>In front of a gate, before a run.</summary>
        public readonly Clip Waiting;

        /// <summary>To be looked at, with nothing in front of what is worn.</summary>
        public readonly Clip Shown;

        Bearing(Clip waiting, Clip shown)
        {
            Waiting = waiting;
            Shown = shown;
        }

        static readonly Bearing his = new Bearing(Clips.Folded, Clips.AtEase),
            hers = new Bearing(Clips.HandOnHip, Clips.HandOnHip); // folded arms in a wide stance make a man of anybody

        public static Bearing Of(Looks looks) => looks.Feminine ? hers : his;
    }
}
