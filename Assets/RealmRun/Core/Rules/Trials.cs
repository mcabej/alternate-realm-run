using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>Every change that waits for a verdict. The dev menu shows them in this order.</summary>
    public static class Trials
    {
        static readonly List<Trial> all = new List<Trial>();
        public static IReadOnlyList<Trial> All => all;

        public static readonly Trial GentlerD = Add("Gentler gate D", "4 lives, and a shorter, steadier king");
        public static readonly Trial HeavyHits = Add("Heavy hits", "Each hit lands harder than the one below it");
        public static readonly Trial TheKing = Add("A king you can learn", "Starts slow, ends wild. Mash, and he hits back");
        public static readonly Trial SoundOfAChain = Add("Music of the chain", "The music opens up as your chain grows");
        public static readonly Trial OneMoreGo = Add("One more go", "Fall, tap anywhere, and you run again");
        public static readonly Trial Rhythm = Add("Rhythm of the road", "Each trap taught, then again. More to cut");
        public static readonly Trial Crowded = Add("Crowded groups on D", "Parry one into the next. Each fight ends on a mini boss");

        static Trial Add(string name, string what)
        {
            var trial = new Trial(name, what);
            all.Add(trial);
            return trial;
        }
    }
}
