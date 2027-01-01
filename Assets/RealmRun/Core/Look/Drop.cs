using System;

namespace RealmRun
{
    /// <summary>The way down for somebody who is beaten: he falls until there is a floor under him, or on into a gap.</summary>
    sealed class Drop
    {
        const double Pull = 16,
            Lost = -1; // this far down a gap nobody gets to lie on anything any more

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

        /// <summary>He has come down, or is lost in a gap.</summary>
        public bool Over { get; private set; }

        /// <summary>floor: how high it is where he is now. One that is above him is the side of something, and he falls past it.</summary>
        public void Step(double floor, double dt)
        {
            if (floor < Height + 0.1)
                Floor = floor;
            speed -= Pull * dt;
            Moved = Math.Max(Floor - from, Moved + speed * dt);
            bool lies = speed <= 0 && Height <= Floor;
            if (lies)
                speed = 0;
            Over |= lies || Height < Lost;
        }
    }
}
