namespace RealmRun
{
    /// <summary>How somebody stands when there is nothing to do. Whole clips, and nothing is done to them: a hand on the hip and the weight on one leg, with nothing in front of what is worn.</summary>
    public static class Bearing
    {
        public static Clip Of(Looks looks) => looks.Feminine ? Clips.HandOnHip : Clips.AtEase;
    }
}
