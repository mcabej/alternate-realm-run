namespace RealmRun
{
    /// <summary>One gate, from D up to Mythical. Each opens once you beat the king of the one before.</summary>
    public sealed class GateTuning
    {
        public string Name,
            Title;
        public int For; // the hunter level it is meant for
        public int Worth; // the most it pays
        public double Xp; // what a perfect clear teaches you

        // The run
        public double Speed; // metres a second
        public double Level; // how nasty the pieces of hall, the crowd and the groups get
        public double Room; // scales the gaps between pieces
        public double Hold; // seconds a chain lasts without a cut
        public int Lives;
        public double Mercy; // seconds nothing can hurt you after a hit

        // The fights
        public double Pace; // how slowly they swing
        public double Lead; // when the swing itself starts, in seconds before it lands
        public double Window; // how early a parry counts
        public double Beat; // how far off the beat a combo flick still counts
        public bool Glint; // a flash when the swing starts
        public double First; // the most a first strike takes off a guard
        public double Tough; // scales guards
        public double KingHp; // scales the king's health
        public double Rest; // scales the breaks between attacks
        public double Twist; // how much they vary their timing
        public double Joint; // how often others follow straight on. Above 1, a second one always does and a third may
        public bool NoHeal; // combos on the beat give no life back

        // The duels on the run
        public double Every; // least seconds between two blows
        public double Rebound; // seconds until one you clashed with strikes back
    }

    /// <summary>Every gate: how fast, how hard and what it pays.</summary>
    public static partial class Tuning
    {
        public static readonly GateTuning[] Gates =
        {
            new GateTuning
            {
                Name = "D",
                Title = "Gate D",
                For = 1,
                Worth = 500,
                Xp = 100,
                Speed = 17.5,
                Level = 1.2,
                Room = 0.95,
                Hold = 3.1,
                Lives = 5,
                Mercy = 1,
                Pace = 0.95,
                Lead = 0.37,
                Window = 0.195,
                Beat = 0.14,
                Glint = true,
                First = 0.42,
                Tough = 1.15,
                KingHp = 0.8,
                Rest = 0.85,
                Twist = 0.05,
                Joint = 0.15,
                Every = 0.95,
                Rebound = 1.05,
            },
            new GateTuning
            {
                Name = "C",
                Title = "Gate C",
                For = 4,
                Worth = 750,
                Xp = 180,
                Speed = 19,
                Level = 2.1,
                Room = 0.92,
                Hold = 2.8,
                Lives = 3,
                Mercy = 0.97,
                Pace = 0.87,
                Lead = 0.34,
                Window = 0.175,
                Beat = 0.128,
                Glint = true,
                First = 0.38,
                Tough = 1.28,
                KingHp = 1.15,
                Rest = 0.75,
                Twist = 0.2,
                Joint = 0.55,
                Every = 0.8,
                Rebound = 0.95,
            },
            new GateTuning
            {
                Name = "B",
                Title = "Gate B",
                For = 8,
                Worth = 1000,
                Xp = 300,
                Speed = 21,
                Level = 2.6,
                Room = 0.88,
                Hold = 2.6,
                Lives = 3,
                Mercy = 0.93,
                Pace = 0.79,
                Lead = 0.305,
                Window = 0.153,
                Beat = 0.116,
                First = 0.33,
                Tough = 1.42,
                KingHp = 1.25,
                Rest = 0.6,
                Twist = 0.32,
                Joint = 0.85,
                Every = 0.7,
                Rebound = 0.88,
            },
            new GateTuning
            {
                Name = "A",
                Title = "Gate A",
                For = 12,
                Worth = 1500,
                Xp = 500,
                Speed = 23,
                Level = 3.1,
                Room = 0.85,
                Hold = 2.4,
                Lives = 2,
                Mercy = 0.9,
                Pace = 0.73,
                Lead = 0.29,
                Window = 0.135,
                Beat = 0.11,
                First = 0.3,
                Tough = 1.5,
                KingHp = 1.3,
                Rest = 0.5,
                Twist = 0.4,
                Joint = 1,
                Every = 0.6,
                Rebound = 0.8,
            },
            new GateTuning
            {
                Name = "S",
                Title = "Gate S",
                For = 17,
                Worth = 2500,
                Xp = 800,
                Speed = 26,
                Level = 4.3,
                Room = 0.8,
                Hold = 2.1,
                Lives = 2,
                Mercy = 0.75,
                Pace = 0.63,
                Lead = 0.265,
                Window = 0.105,
                Beat = 0.1,
                First = 0.22,
                Tough = 1.75,
                KingHp = 1.45,
                Rest = 0.3,
                Twist = 0.6,
                Joint = 1.4,
                Every = 0.52,
                Rebound = 0.72,
                NoHeal = true,
            },
            new GateTuning
            {
                Name = "L",
                Title = "Legendary gate",
                For = 21,
                Worth = 4000,
                Xp = 1200,
                Speed = 28,
                Level = 5,
                Room = 0.78,
                Hold = 1.9,
                Lives = 2,
                Mercy = 0.7,
                Pace = 0.57,
                Lead = 0.25,
                Window = 0.092,
                Beat = 0.09,
                First = 0.18,
                Tough = 1.85,
                KingHp = 1.6,
                Rest = 0.2,
                Twist = 0.7,
                Joint = 1.7,
                Every = 0.48,
                Rebound = 0.68,
                NoHeal = true,
            },
            new GateTuning
            {
                Name = "M",
                Title = "Mythical gate",
                For = 25,
                Worth = 6000,
                Xp = 1800,
                Speed = 30,
                Level = 6,
                Room = 0.75,
                Hold = 1.8,
                Lives = 1,
                Mercy = 0.65,
                Pace = 0.52,
                Lead = 0.235,
                Window = 0.083,
                Beat = 0.08,
                First = 0.15,
                Tough = 2,
                KingHp = 1.8,
                Rest = 0.15,
                Twist = 0.8,
                Joint = 2,
                Every = 0.44,
                Rebound = 0.64,
                NoHeal = true,
            },
        };

        // Gate D without the trial
        static readonly GateTuning harderD = new GateTuning
        {
            Name = "D",
            Title = "Gate D",
            For = 1,
            Worth = 500,
            Xp = 100,
            Speed = 17.5,
            Level = 1.5,
            Room = 0.95,
            Hold = 3.1,
            Lives = 3,
            Mercy = 1,
            Pace = 0.95,
            Lead = 0.37,
            Window = 0.195,
            Beat = 0.14,
            Glint = true,
            First = 0.42,
            Tough = 1.15,
            KingHp = 1.1,
            Rest = 0.85,
            Twist = 0.12,
            Joint = 0.35,
            Every = 0.95,
            Rebound = 1.05,
        };

        /// <summary>The gate as you run it now.</summary>
        public static GateTuning GateAt(int tier) => tier == 0 && !Trials.GentlerD.On ? harderD : Gates[tier];

        /// <summary>How many times the pay each gate in a row is worth.</summary>
        public static readonly double[] PayTimes = { 1, 1.5, 2, 2.5, 3 };
    }
}
