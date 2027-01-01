using System.Collections.Generic;

namespace RealmRun
{
    public enum ItemKind
    {
        Enemy,
        Shield,
        Lancer,
        Climber,
        Low,
        High,
        Tall,
        Saw,
        Arena,
        Gate,
    }

    /// <summary>Anything met on the run. Which fields matter depends on the kind.</summary>
    public sealed class Item
    {
        public ItemKind Kind;
        public double D,
            X,
            Y;
        public bool Done;
        public double From,
            To,
            Len; // Low, High and Tall: the span across the hall, and how long a Tall one is
        public double X0,
            Swing,
            Phase; // Saw: its middle, how far it swings and where in the swing it starts
        public int Charge; // Lancer: 0 waiting, 1 aiming, 2 charging
        public double Aimed,
            Aim; // Lancer: seconds spent aiming, and the line he charges down

        // Gate: which half of the hall, and what it gives
        public int Side;
        public Power Power;

        // The crowd: see Run.Mobs.cs
        // Alert: he has seen you. Sprung: he has made his one dodge
        public Mood Mood;
        public bool Alert,
            Sprung;
        public double Nerve; // 0 to 1, so no two do the same thing at the same moment
        public double Raise,
            Swung; // 0 to 1, how far his weapon is up, and how far through his swing he is
        public double Leap,
            LeapX; // seconds left in the air, and how far sideways it takes him

        // The real fighters: see Run.Duels.cs
        public bool Coming,
            Bounced,
            Past; // Coming: his blow is on its way. Bounced: he has caught your first cut. Past: he had his go and is behind you
        public double Due,
            Span,
            Close; // seconds until the blow lands, how long it takes in all, and how fast he closes in

        // seconds until you cut him down after a parry, and taps that came too soon
        public double Beaten;
        public int Early;

        // Arena: who waits here, and who steps in later
        public bool Boss;
        public List<Foe> Foes;
        public List<FoeKind> More;

        public bool Cuttable => Kind <= ItemKind.Climber;
    }

    public struct Pit
    {
        public double D,
            From,
            To,
            Len;
    }

    public struct Deck
    {
        public double D,
            From,
            To,
            Len,
            Height,
            Ramp;
    }
}
