using static RealmRun.FightTuning;
using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>What you see of one kind of blow, apart from him throwing it. d: metres down the hall to where you stand.</summary>
    abstract class BlowLook
    {
        /// <summary>He winds up in front of you. go: 0 until he lets go, and 1 as it lands.</summary>
        public abstract void Warn(Pen pen, Attack a, double d, double go);

        /// <summary>He threw it from down the hall. left: seconds until it lands.</summary>
        public abstract void Come(Pen pen, Attack a, double d, double left);

        /// <summary>It has come down. x: where across the hall. leapt: he flew in with it.</summary>
        public virtual void Land(Debris debris, CameraWork camera, double x, double d, bool leapt) { }

        /// <summary>Seconds he stays in it after it has landed.</summary>
        public virtual double Stays => 0.2;

        /// <summary>A wave on its way down the hall, once it has left his hands. height: metres off the floor.</summary>
        protected static void Wave(Pen pen, double height, double d, double left, int color)
        {
            if (left < WaveTime)
                pen.Put(Parts.Wave, 0, height, -(d + WaveAt(left)), Edges.Room * 2, 1, 1, 0, 0, 0, color, 1);
        }

        /// <summary>Metres in front of you that a wave still is, this many seconds before it lands.</summary>
        protected static double WaveAt(double left) => Lerp(0.75, AwayAt - 1, left / WaveTime);
    }
}
