using System;

namespace RealmRun
{
    /// <summary>One way to get the better of a blow.</summary>
    public sealed class Answer
    {
        public static readonly Answer Parry = new Answer((a, you) => a.Parried),
            Jump = new Answer((a, you) => you.Y > 0.35, again: 0.76),
            Slide = new Answer((a, you) => you.SlideLeft > 0);

        /// <summary>wide: metres to either side of where he aims that it still hits. A wave fills the hall, so there is no stepping off its line.</summary>
        public static Answer Aside(double wide) => new Answer((a, you) => !a.Now.IsWave && Math.Abs(you.X - a.Aim) >= wide);

        readonly Func<Attack, Runner, bool> beats;

        /// <summary>Seconds before you can do it once more.</summary>
        internal readonly double Again;

        /// <summary>beats: whether you have done it, as the blow is about to land.</summary>
        internal Answer(Func<Attack, Runner, bool> beats, double again = 0)
        {
            this.beats = beats;
            Again = again;
        }

        internal bool Beats(Attack a, Runner you) => beats(a, you);
    }
}
