using System;
using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>One of the crowd on the run, from one frame to the next.</summary>
    class Walker : Stance
    {
        public Swing Swing;

        /// <summary>How far he has turned to you.</summary>
        public double Face;

        /// <summary>Once he has seen you he keeps facing you.</summary>
        public void Turn(Runner you, Mob man, double dt) =>
            Face = Ease(Face, man.Alert ? Math.Atan2(you.X - man.X, Math.Max(-3, man.D - you.D)) : 0, 12, dt);

        /// <summary>Coming at you he really runs. Any other way he goes, he walks. k: how big he is.</summary>
        public void Go(Person f, double k)
        {
            if (Pace > 3.2 && MovedD < 0 && Math.Abs(MovedD) > Math.Abs(MovedX))
                f.Play(Clips.Run, Clips.RunAt(Steps, Stride(k) / k), 0.16);
            else
                Walk(f);
        }
    }
}
