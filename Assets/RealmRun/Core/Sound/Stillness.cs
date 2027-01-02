using System;

namespace RealmRun
{
    /// <summary>The music holds its breath before a blow you have to get out of the way of, and is back the moment it has come down.</summary>
    sealed class Stillness
    {
        const double Before = 0.95, // seconds. Before a blow that comes sooner than that it only gets part of the way down
            Deepest = -14,
            Sinks = 28,
            Returns = 200; // decibels, and how many of them a second

        /// <summary>In decibels: 0, or less than that.</summary>
        public double Now { get; private set; }

        /// <summary>attack: what is on its way, or null. pace: how fast the rules run against the clock.</summary>
        public void Frame(Attack attack, double pace, double dt)
        {
            bool near = attack != null && attack.Now.Kind.Sound.Warning != null && attack.Left / pace < Before;
            Now = near ? Math.Max(Deepest, Now - dt * Sinks) : Math.Min(0, Now + dt * Returns);
        }
    }
}
