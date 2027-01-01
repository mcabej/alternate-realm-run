namespace RealmRun
{
    /// <summary>What a realm looks like round one course: the floor, what stands along it and what lies beyond.</summary>
    public abstract class Scenery
    {
        public readonly Course Course;

        /// <summary>What looks different here than in other realms. Its dangers, above all.</summary>
        internal abstract ItemLooks Things { get; }

        protected Scenery(Course course)
        {
            Course = course;
        }

        /// <summary>Everything between a and b metres down the course, time seconds into the run.</summary>
        public abstract void Draw(Pen pen, double a, double b, double time);
    }
}
