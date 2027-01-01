using System;
using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>The way down for somebody who is beaten: he falls until there is a floor under him, or on into a gap.</summary>
    sealed class Drop
    {
        const double Pull = 16,
            Lost = -1, // this far down a gap nobody gets to lie on anything any more
            Rise = 0.1; // a floor that goes up more than this from one spot to the next is the side of something

        /// <summary>Metres from one spot to the next. On the steepest ramp that is far less than Rise.</summary>
        public const double Apart = 0.1;

        readonly double from;
        double speed;

        /// <summary>from: how high he was. speed: how fast he is thrown up.</summary>
        public Drop(double from, double speed = 0)
        {
            this.from = from;
            this.speed = speed;
        }

        /// <summary>How far he has come since, and less than 0 is down.</summary>
        public double Moved { get; private set; }
        public double Height => from + Moved;

        /// <summary>The floor he will land on.</summary>
        public double Floor { get; private set; }

        /// <summary>He lies on a floor, or is lost in a gap. Whoever slides off the floor again is on his way down once more.</summary>
        public bool Over { get; private set; }

        /// <summary>floors: how high it is at every spot he comes over in this time, no more than Apart from each other. He goes up a ramp, and falls past the side of anything.</summary>
        public void Step(IEnumerable<double> floors, double dt)
        {
            foreach (double floor in floors)
                if (floor < Math.Max(Height, Floor) + Rise)
                    Floor = floor;
            speed -= Pull * dt;
            double low = Floor - from,
                next = Moved + speed * dt;
            bool lies = speed <= 0 && next <= low;
            Moved = Math.Max(low, next);
            if (lies)
                speed = 0;
            Over = lies || Height < Lost;
        }
    }
}
