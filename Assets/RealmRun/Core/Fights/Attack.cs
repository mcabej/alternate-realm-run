using System.Collections.Generic;

namespace RealmRun
{
    public sealed class Attack
    {
        // the blow on its way
        public Foe Foe;
        public List<Blow> Blows;
        public int Index;
        public double Time; // seconds since the last one landed
        public double Aim; // where across the hall it will land
        public int Early; // taps that came too soon
        public bool Parried;
        public bool Far; // he throws it from away down the hall
        public int Flurry,
            Caught; // cuts in the king's flurry, and how many you have parried
        public Blow Now => Blows[Index];
        public double Left => Now.After - Time;
    }
}
