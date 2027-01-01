namespace RealmRun
{
    public enum ComboKind
    {
        Flurry,
        Launcher,
        Sweep,
        Shove,
        Sunder,
        Drain,
    }

    public sealed class ComboTuning
    {
        // Price: coins, in the forge
        public string Name,
            Text;
        public int Price;
        public string Keys; // l, r, u and d. l and r may be swapped
        public double Damage,
            Sharp; // off the beat and on it
    }

    /// <summary>Every combo.</summary>
    public static partial class FightTuning
    {
        public static readonly ComboTuning[] Combos =
        {
            new ComboTuning
            {
                Name = "Flurry",
                Keys = "lrl",
                Damage = 3,
                Sharp = 4,
                Text = "fast cuts",
            },
            new ComboTuning
            {
                Name = "Launcher",
                Keys = "ddu",
                Damage = 4,
                Sharp = 6,
                Text = "hits hardest",
            },
            new ComboTuning
            {
                Name = "Sweep",
                Price = 600,
                Keys = "llr",
                Damage = 2,
                Sharp = 3,
                Text = "hits them all",
            },
            new ComboTuning
            {
                Name = "Shove",
                Price = 1000,
                Keys = "ud",
                Damage = 1,
                Sharp = 2,
                Text = "breaks the next one",
            },
            new ComboTuning
            {
                Name = "Sunder",
                Price = 3000,
                Keys = "dlr",
                Damage = 2,
                Sharp = 3,
                Text = "his guard stays cracked",
            },
            new ComboTuning
            {
                Name = "Drain",
                Price = 6000,
                Keys = "uud",
                Damage = 1,
                Sharp = 2,
                Text = "on the beat, a life back",
            },
        };
    }
}
