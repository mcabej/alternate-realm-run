using System.Collections.Generic;
using System.Linq;

namespace RealmRun
{
    /// <summary>One kind of blow, with everything that is particular to it. One that only a single creature throws is with that creature's files.</summary>
    public abstract class BlowKind
    {
        public static readonly BlowKind Cut = new CutBlow(),
            Low = new LowBlow(),
            High = new HighBlow(),
            Slam = new SlamBlow();

        readonly Answer[] answers;

        /// <summary>Each of these answers beats it.</summary>
        internal BlowKind(Answer answer, params Answer[] others)
        {
            answers = others.Prepend(answer).ToArray();
            CanParry = answers.Contains(Answer.Parry);
        }

        public bool CanParry { get; }

        /// <summary>Red is what you cannot parry, whoever throws it.</summary>
        public bool Red => !CanParry;

        /// <summary>He follows you until this many seconds before it lands.</summary>
        public abstract double Commits { get; }

        /// <summary>From far down the hall he leaps in with it. Any other kind he sends ahead of him as a wave.</summary>
        public virtual bool Leaps => false;

        /// <summary>It gets through to you. False if nothing can hurt you just now.</summary>
        internal abstract bool Harm(Health health, Runner you);

        internal abstract BlowLook Look { get; }
        internal abstract BlowSound Sound { get; }

        /// <summary>What to do about it, said the first times. The first one that fits is said.</summary>
        internal abstract IReadOnlyList<BlowAdvice> Hints { get; }

        internal bool Beaten(Attack a, Runner you)
        {
            foreach (var answer in answers)
                if (answer.Beats(a, you))
                    return true;
            return false;
        }

        /// <summary>Least seconds between that one and this, so that you can answer both.</summary>
        internal double LeastAfter(BlowKind before) => answers.Min(answer => before.answers.Contains(answer) ? answer.Again : 0);
    }
}
