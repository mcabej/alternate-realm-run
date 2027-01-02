using System;
using System.Linq;

namespace RealmRun
{
    /// <summary>A recorded movement.</summary>
    public sealed class Clip
    {
        /// <summary>What it is called in the file it comes from.</summary>
        public readonly string Take;

        /// <summary>In seconds, as far as it is played.</summary>
        public readonly double Length;

        /// <summary>That file, in Resources. Anything but a person has its clips in the file of its model.</summary>
        public readonly string File;

        /// <summary>Seconds at the end of the take that are never played.</summary>
        public readonly double Spare;

        const double frames = 24; // a second
        readonly double[] paws;

        /// <summary>Seconds into it when his paws are highest off the floor.</summary>
        public double Top => Array.IndexOf(Measured, Measured.Max()) / frames;

        double[] Measured => paws ?? throw new InvalidOperationException($"Nobody has measured the paws in {this}: see Art/clips.py");

        /// <summary>paws: for every frame of it, how far the lowest of its paws is off the floor. People need none: their feet are planted.</summary>
        public Clip(string take, double length, string file = "Moves/Moves", double[] paws = null, double spare = 0)
        {
            this.paws = paws;
            Take = take;
            Length = length;
            File = file;
            Spare = spare;
        }

        /// <summary>How far the lowest of its paws is off the floor so many seconds into it: metres, as it was modelled.</summary>
        public double Paws(double at)
        {
            double frame = Maths.Clamp(at * frames, 0, Measured.Length - 1);
            int last = Math.Min((int)frame, paws.Length - 2);
            return Maths.Lerp(paws[last], paws[last + 1], frame - last);
        }

        /// <summary>
        /// The same for somebody who goes down and stays there. When all his paws come up between two lower moments he is on his side already, and
        /// they do not carry him. So it is never higher than both the lowest before it and the lowest after it.
        /// </summary>
        public double Under(double at) => Math.Max(Lowest(0, at), Lowest(at, Length));

        double Lowest(double from, double to)
        {
            double low = Math.Min(Paws(from), Paws(to));
            for (int n = (int)Math.Ceiling(from * frames); n <= to * frames && n < Measured.Length; n++)
                low = Math.Min(low, paws[n]);
            return low;
        }

        /// <summary>at: seconds into it. Gives them back if there is something to see then.</summary>
        internal double Within(double at) =>
            at >= 0 && at <= Length
                ? at
                : throw new ArgumentOutOfRangeException(nameof(at), $"{Take} goes from 0 to {Length} seconds, and has nothing at {at}");

        public override string ToString() => Take;
    }
}
