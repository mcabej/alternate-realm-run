using System;
using static RealmRun.Maths;
using static RealmRun.Tuning;

namespace RealmRun
{
    /// <summary>Everything on the course that hums. Of those that share a loop you hear the loudest.</summary>
    sealed class Hums
    {
        readonly double[] loudness = new double[Surroundings.Many],
            pans = new double[Surroundings.Many];

        /// <summary>0 to 1.</summary>
        public double Loudness(Loop loop) => loudness[(int)loop];

        /// <summary>From which side it came last: -1 to 1.</summary>
        public double Pan(Loop loop) => pans[(int)loop];

        public void Silence() => Array.Clear(loudness, 0, loudness.Length);

        public void Frame(Run run)
        {
            Silence();
            for (int n = run.Course.First; n < run.Course.Items.Count; n++)
            {
                var item = run.Course.Items[n];
                if (item.D - run.You.D > 60)
                    break;
                double away = item.Heard - run.You.D;
                var hum = item.Done ? null : item.Hum;
                if (hum == null)
                    continue;
                int loop = (int)hum.Loop;
                double loud = hum.Loudness(away);
                if (loud <= loudness[loop])
                    continue;
                loudness[loop] = loud;
                pans[loop] = Clamp((item.X - run.You.X) / HalfWidth, -1, 1) * 0.6;
            }
        }
    }
}
