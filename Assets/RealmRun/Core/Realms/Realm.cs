using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>A place a gate can lead to.</summary>
    public abstract class Realm
    {
        /// <summary>Whether this gate leads here. Only one realm can lie behind each.</summary>
        public abstract bool LiesBehind(int tier);

        public abstract Kit Kit { get; }

        /// <summary>What you run through this time. Only visit and chance decide it, so the same two always give the same course.</summary>
        public Course Lay(Visit visit, Chance chance)
        {
            var course = Build(visit, chance);
            course.Sort();
            return course;
        }

        protected virtual Course Build(Visit visit, Chance chance) => new CourseBuilder(Kit, visit, chance).Build();

        /// <summary>What that course looks like.</summary>
        internal abstract Scenery Dress(Course course);

        /// <summary>Every part of its own, so that they can be got ready before the run.</summary>
        public abstract IReadOnlyList<Part> MadeOf { get; }

        /// <summary>Everybody you may meet there.</summary>
        public abstract IReadOnlyList<Role> Cast { get; }

        /// <summary>How it is lit behind this gate.</summary>
        public abstract Lighting Light(int tier);

        public abstract Soundscape Sound { get; }
    }
}
