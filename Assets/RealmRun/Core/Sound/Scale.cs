namespace RealmRun
{
    /// <summary>The notes that go with every song there is: all of them are in D minor, and these five of it never clash with the rest.</summary>
    static class Scale
    {
        static readonly int[] semitones = { 0, 3, 5, 7, 10 };

        /// <summary>How far above the first D so many steps up are, in semitones.</summary>
        public static int Above(int steps) => 12 * (steps / semitones.Length) + semitones[steps % semitones.Length];
    }
}
