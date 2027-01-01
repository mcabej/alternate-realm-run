namespace RealmRun
{
    /// <summary>A place a gate can lead to.</summary>
    public abstract class Realm
    {
        /// <summary>What you run through this time. Only visit and chance decide it, so the same two always give the same course.</summary>
        public Course Lay(Visit visit, Chance chance)
        {
            var course = Build(visit, chance);
            course.Sort();
            return course;
        }

        /// <summary>What that course looks like.</summary>
        public abstract Scenery Dress(Course course);

        /// <summary>How it is lit behind this gate.</summary>
        public abstract Lighting Light(int tier);

        protected abstract Course Build(Visit visit, Chance chance);
    }
}
