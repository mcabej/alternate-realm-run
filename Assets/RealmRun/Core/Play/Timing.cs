namespace RealmRun
{
    /// <summary>Whether you tapped for the blow that hurt you, and too early.</summary>
    sealed class Timing
    {
        bool early;

        /// <summary>Of the last blow that got through.</summary>
        public bool TooEarly { get; private set; }

        public void Hear(GameEvent e)
        {
            switch (e.Kind)
            {
                case EventKind.Early:
                    early = true;
                    break;
                case EventKind.Fight:
                case EventKind.Wind:
                case EventKind.Parry:
                case EventKind.Swing:
                    early = false;
                    break;
                case EventKind.Hurt:
                    TooEarly = early;
                    early = false;
                    break;
            }
        }
    }
}
