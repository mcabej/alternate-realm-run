using System;

namespace RealmRun
{
    /// <summary>A short stretch of a course. The crowded line builds your chain and first strike, the other one is safer. Half of them come out mirrored.</summary>
    public sealed class Piece
    {
        public readonly string Name;
        public readonly double Level,
            Length;
        public readonly Action<Layer> Make;

        public Piece(string name, double level, double length, Action<Layer> make)
        {
            Name = name;
            Level = level;
            Length = length;
            Make = make;
        }

        /// <summary>At this speed nobody gets through it without a wall to run on, or somebody in it hangs on one.</summary>
        public bool NeedsWall(double speed)
        {
            var course = new Course();
            Make(new Layer(course, new Chance(1), false, 0, 1));
            return course.Items.Exists(i => i.NeedsWall) || course.WidestGap() > speed * Tuning.JumpTime;
        }
    }
}
