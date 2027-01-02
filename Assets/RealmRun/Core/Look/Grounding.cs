using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>
    /// How high somebody is put so that the paws of his clip are where they belong. Every clip asks for a height of its own, and with another clip
    /// he gets from one to the other in the time his bones take for it.
    /// </summary>
    sealed class Grounding
    {
        Clip clip;
        int cue;
        double height,
            gap,
            since;

        /// <summary>f: the clip he plays this frame. wanted: how high it has to be. Gives back how high he is.</summary>
        public double At(Figure f, double wanted)
        {
            if (clip != f.Move || cue != f.Cue)
            {
                gap = clip == null ? 0 : height - wanted;
                since = 0;
                clip = f.Move;
                cue = f.Cue;
            }
            since += f.Beat;
            return height = wanted + gap * (1 - Smooth(since / f.Ease));
        }
    }
}
