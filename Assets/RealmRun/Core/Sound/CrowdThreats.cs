using System;
using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>The blows on their way from the crowd: the duels you can parry, whoever swings at you, and what they cry as they come. What those are, each of them says himself.</summary>
    sealed class CrowdThreats
    {
        sealed class Threat
        {
            public double Left = 9;
            public bool Called,
                Swung;
            public Cue Cried;
        }

        readonly Ears ears;
        readonly Dictionary<Mob, Threat> threats = new Dictionary<Mob, Threat>();
        readonly List<Mob> gone = new List<Mob>();

        public CrowdThreats(Ears ears) => this.ears = ears;

        public void Forget() => threats.Clear();

        /// <summary>pace: how fast the rules run against the clock.</summary>
        public void Frame(Run run, double pace)
        {
            for (int n = run.Course.First; n < run.Course.Items.Count; n++)
            {
                var item = run.Course.Items[n];
                double away = item.D - run.You.D;
                if (away > 60)
                    break;
                if (!item.Done && away >= -3 && item is Mob mob)
                    Watch(mob, mob.X - run.You.X, pace);
            }
            if (threats.Count > 12)
                Tidy(run.You.D - 4);
        }

        void Watch(Mob mob, double aside, double pace)
        {
            threats.TryGetValue(mob, out var t);
            if (mob.Coming)
            {
                if (t == null || mob.Due > t.Left + 0.1)
                    threats[mob] = t = new Threat { Cried = t?.Cried };
                double left = t.Left = mob.Due / pace;
                if (left < 0.4 && !t.Called)
                {
                    t.Called = true;
                    mob.Strains(ears);
                }
                if (!t.Swung)
                    t.Swung = ears.SayAhead(Cues.WindLight, left, 1, aside);
                return;
            }
            if (mob.Beaten > 0 || mob.Past)
                return;
            if (mob.Swung > 0 && (t == null || !t.Swung))
            {
                if (t == null)
                    threats[mob] = t = new Threat();
                t.Swung = true;
                if (Math.Abs(aside) < 2.6)
                    mob.Swings(ears, aside);
            }
            else if (mob.Cry != t?.Cried)
            {
                if (t == null)
                    threats[mob] = t = new Threat();
                t.Cried = mob.Cry;
                if (mob.Cry != null)
                    ears.Say(mob.Cry, 0, mob.X);
            }
        }

        // behind: how far down the course anybody is out of it
        void Tidy(double behind)
        {
            foreach (var mob in threats.Keys)
                if (mob.Done || mob.D < behind)
                    gone.Add(mob);
            foreach (var mob in gone)
                threats.Remove(mob);
            gone.Clear();
        }
    }
}
