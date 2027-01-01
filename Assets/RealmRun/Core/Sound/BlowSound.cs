namespace RealmRun
{
    /// <summary>What you hear of one kind of blow.</summary>
    sealed class BlowSound
    {
        /// <summary>It tells you to get out of the way. Null for a blow you can parry: his swing is what you parry by.</summary>
        public readonly Cue Warning;
        readonly Cue swing,
            lands;

        /// <summary>lands: what it hits the floor with, or null. swing: it through the air, if that is not his weapon or a wave.</summary>
        public BlowSound(Cue warning, Cue lands, Cue swing = null)
        {
            Warning = warning;
            this.lands = lands;
            this.swing = swing;
        }

        public Cue Swing(Blow b) => swing ?? (b.IsWave ? Cues.Wave : b.Foe.Voice.Swing);

        /// <summary>In decibels: under a warning it steps back, so you hear what to do.</summary>
        public double SwingLouder(Blow b) => Warning != null && !b.Far ? -3 : 0;

        public Cue Landing(Blow b) => b.Leaps ? b.Foe.Voice.Landing : lands;
    }
}
