namespace RealmRun
{
    /// <summary>A run that ended in a fall: how close you were, what beat you, and the one thing to do better.</summary>
    public sealed class Defeat
    {
        /// <summary>How far you got, as Reach counts it.</summary>
        public readonly int Far;

        /// <summary>You have been here before, and never got this far.</summary>
        public readonly bool Record;
        public readonly string Close,
            Cause,
            Better;

        /// <summary>furthest: how far you had ever got at this gate before, or 0. early: you tapped too soon for the last blow.</summary>
        internal Defeat(Run run, int furthest, bool early)
        {
            Far = Reach.Of(run);
            Record = furthest > 0 && Far > furthest;
            Close = Far < Reach.King ? $"{Far}% of the way" : $"{Reach.All - Far}% left";
            string why = run.Health.Why; // what it was, and mostly what to do about it
            int end = why.IndexOf('.');
            string advice = why.Substring(end + 1).Trim();
            Cause = why.Substring(0, end);
            Better =
                run.Fight != null && early ? "You tapped too early. Wait until the blow lands."
                : advice != "" ? advice
                : "Look further ahead.";
            if (run.Pot > 0)
                Better += $" You lost {run.Pot} coins.";
        }
    }
}
