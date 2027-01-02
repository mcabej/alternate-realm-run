using System;
using System.Collections.Generic;

namespace RealmRun
{
    public sealed class Hint
    {
        public string Words;
        internal double Time;
        internal Blow Blow;
        internal bool Slow;
    }

    /// <summary>
    /// Says what to do, the first times something new is ahead. Whatever there is to know is asked of the things themselves: every Item, Pit and
    /// BlowKind, the crowd, the duels and the fight bring their own Advice. All that is decided here is which comes first, and how long it stays up.
    /// </summary>
    sealed class Hints
    {
        static readonly Advice steer = new Advice("steer", "Drag anywhere to steer. You cut whoever you run into.", turn: 10, gentle: true);

        readonly Run run;
        readonly SaveData save;
        readonly Action saved;
        readonly HashSet<string> told = new HashSet<string>();

        /// <summary>For one gate. saved: called when the save has learned that you were told something.</summary>
        public Hints(Run run, SaveData save, Action saved)
        {
            this.run = run;
            this.save = save;
            this.saved = saved;
        }

        /// <summary>The one that is up, or nothing.</summary>
        public Hint Now { get; private set; }

        /// <summary>How fast time should go while you read it.</summary>
        public double Pace =>
            Now == null || !Now.Slow ? 1
            : Now.Blow != null ? 0.4
            : 0.55;

        public void TakeDown() => Now = null;

        public void Pass(double dt)
        {
            var blow = run.Fight?.Attack?.Now;
            if (Now != null && ((Now.Time -= dt) <= 0 || Now.Blow != null && Now.Blow != blow))
                Now = null;
            // only a blow on its way is worth taking down something else for
            if (Now != null && (Now.Blow != null || blow == null))
                return;
            if (First() is Advice first)
                Tell(first, first.Gentle ? 2.6 : 1.5, null);
            else if (blow != null && run.Fight.Combo == null && About(blow) is Advice answer)
                Tell(answer, 4, blow);
        }

        // Of all that is new at this moment, the one whose turn it is
        Advice First()
        {
            Advice first = null;
            void Hear(Advice advice)
            {
                if (advice != null && New(advice) && (first == null || advice.Turn < first.Turn))
                    first = advice;
            }
            if (run.Time > 0.3)
                Hear(steer);
            foreach (var pit in run.Course.Pits)
                Hear(pit.AdviceFor(run));
            for (int n = 0; n < run.Course.Items.Count; n++)
            {
                var item = run.Course.Items[n];
                var advice = item.Done ? null : item.AdviceFor(run);
                if (advice != null && advice.CanWait && (run.Fight != null || n < run.Course.First))
                    continue;
                Hear(advice);
            }
            Hear(run.Crowd.Advice);
            Hear(run.Duels.Advice);
            if (run.Fight != null)
                foreach (var advice in run.Fight.Advice)
                    Hear(advice);
            return first;
        }

        Advice About(Blow blow)
        {
            var hints = blow.Kind.Hints;
            for (int n = 0; n < hints.Count; n++)
                if (New(hints[n].Advice) && hints[n].Fits(run.Fight))
                    return hints[n].Advice;
            return null;
        }

        bool New(Advice advice) => save.Known(advice.Name) < 2 && !told.Contains(advice.Name);

        void Tell(Advice advice, double time, Blow about)
        {
            told.Add(advice.Name);
            Now = new Hint
            {
                Words = advice.Words,
                Time = time,
                Blow = about,
                Slow = !advice.Gentle && save.Known(advice.Name) == 0,
            };
            save.Learn(advice.Name);
            saved();
        }
    }
}
