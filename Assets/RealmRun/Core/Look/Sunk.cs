using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>
    /// How far somebody is let down so that the paws of his clip meet the floor. Every clip asks for a depth of its own, and with another clip he
    /// gets from one to the other in the time his bones take for it.
    /// </summary>
    sealed class Sunk
    {
        Clip clip;
        int cue;
        double depth,
            gap,
            since;

        /// <summary>f: the clip he plays this frame. wanted: how deep that clip has to be. Gives back how deep he is.</summary>
        public double At(Figure f, double wanted)
        {
            if (clip != f.Move || cue != f.Cue)
            {
                gap = clip == null ? 0 : depth - wanted;
                since = 0;
                clip = f.Move;
                cue = f.Cue;
            }
            since += f.Beat;
            return depth = wanted + gap * (1 - Smooth(since / f.Ease));
        }
    }
}
