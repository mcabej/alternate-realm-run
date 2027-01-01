using System;

namespace RealmRun
{
    /// <summary>A blow that is on its way, or nothing.</summary>
    readonly struct Coming
    {
        public readonly Blow Blow;

        /// <summary>Seconds until he lets it go or it lands. Less than 0 once it has.</summary>
        public readonly double Left;

        /// <summary>How many blows of his attack came before it.</summary>
        public readonly int Nth;

        /// <summary>From 0, when it sets off, to 1, when it lands: faster and faster.</summary>
        public readonly double Go;

        /// <summary>lead: seconds it is under way.</summary>
        public Coming(Blow blow, double left, int nth, double lead)
        {
            Blow = blow;
            Left = left;
            Nth = nth;
            Go = blow != null && left < lead ? Math.Pow(1 - Math.Max(0, left) / lead, 2.2) : 0;
        }
    }
}
