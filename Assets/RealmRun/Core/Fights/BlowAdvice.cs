using System;

namespace RealmRun
{
    /// <summary>What to do about a blow, and when to say so.</summary>
    sealed class BlowAdvice
    {
        public readonly Advice Advice;
        readonly double within;
        readonly Func<Fight, bool> when;

        /// <summary>within: seconds before it lands. when: in this case only.</summary>
        public BlowAdvice(double within, Advice advice, Func<Fight, bool> when = null)
        {
            Advice = advice;
            this.within = within;
            this.when = when;
        }

        /// <summary>Now is the moment to say it, about the blow on its way.</summary>
        public bool Fits(Fight fight) => fight.Attack.Left < within && (when == null || when(fight));
    }
}
