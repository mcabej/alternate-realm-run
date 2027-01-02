using System;

namespace RealmRun
{
    /// <summary>How loud everything is played, as a factor: the mix, the ducking, the two switches and the pause.</summary>
    public sealed class Levels
    {
        public readonly double[] Buses = new double[Mixer.Mix.Length],
            Loops = new double[Surroundings.Many];

        /// <summary>The same for all the music.</summary>
        public double Music { get; private set; } = 1;

        readonly SaveData save;
        readonly Duck duck;
        readonly Stillness still;
        readonly Surroundings surroundings;
        double lull; // how far the music steps back while the game is paused, in decibels

        internal Levels(SaveData save, Duck duck, Stillness still, Surroundings surroundings)
        {
            this.save = save;
            this.duck = duck;
            this.still = still;
            this.surroundings = surroundings;
        }

        internal void Frame(bool paused, double dt)
        {
            double sound = save.soundOff ? 0 : 1;
            for (int b = 0; b < Buses.Length; b++)
                Buses[b] = sound * Mixer.Gain(Mixer.Master + Mixer.Mix[b] + duck.Now * Mixer.Gives[b]);
            for (int l = 0; l < Loops.Length; l++)
                Loops[l] = sound * surroundings.Loudness((Loop)l) * Mixer.Gain(Mixer.Master + Mixer.LoopMix + duck.Now * Mixer.LoopsGive);
            lull = paused ? Math.Max(-10, lull - dt * 50) : Math.Min(0, lull + dt * 25);
            Music = save.musicOff ? 0 : Mixer.Gain(Mixer.Master + duck.Now * Mixer.MusicGives + still.Now + lull);
        }
    }
}
