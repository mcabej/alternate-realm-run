using System;
using System.Collections.Generic;
using System.Linq;

namespace RealmRun
{
    /// <summary>A place a gate can lead to.</summary>
    public abstract class Realm
    {
        /// <summary>Whether this gate leads here. Only one realm can lie behind each.</summary>
        public abstract bool LiesBehind(int tier);

        public abstract Kit Kit { get; }

        /// <summary>There is a wall on either side to run along. Without them the floor just ends there, and you can steer no further.</summary>
        public abstract bool Walled { get; }

        /// <summary>What you run through this time. Only visit and chance decide it, so the same two always give the same course.</summary>
        public Course Lay(Visit visit, Chance chance)
        {
            var course = Build(visit, chance);
            course.Sort();
            return course;
        }

        protected virtual Course Build(Visit visit, Chance chance) => new CourseBuilder(Kit, Walled, visit, chance).Build();

        /// <summary>What that course looks like.</summary>
        internal abstract Scenery Dress(Course course);

        /// <summary>Every part of the place itself that is not in Parts.</summary>
        public abstract IReadOnlyList<Part> MadeOf { get; }

        /// <summary>Everybody you may meet there.</summary>
        public abstract IReadOnlyList<Creature> Cast { get; }

        /// <summary>How it is lit behind this gate.</summary>
        public abstract Lighting Light(int tier);

        public abstract Soundscape Sound { get; }

        /// <summary>The Cast, and whoever they may turn out to be.</summary>
        public IEnumerable<Creature> Everybody => Cast.Concat(Cast.SelectMany(c => c.Guises)).Distinct();

        /// <summary>The parts and the sounds to get ready before a run: those of the place, and those of everybody in it.</summary>
        public IEnumerable<Part> AllParts => MadeOf.Concat(Everybody.SelectMany(c => c.Parts));
        public IEnumerable<Cue> AllCues => Sound.Own.Append(Sound.Step).Concat(Everybody.SelectMany(c => c.Cues));

        readonly Lazy<ItemLooks> looks;

        protected Realm() => looks = new Lazy<ItemLooks>(() => new ItemLooks(Cast.Select(c => c.Look).Where(l => l != null).ToArray()));

        /// <summary>How somebody in its Cast is drawn, or null if this kind is not in it.</summary>
        internal ItemLook LookOf(Type kind) => looks.Value.For(kind);
    }
}
