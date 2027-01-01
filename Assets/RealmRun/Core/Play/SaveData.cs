using System;
using System.Collections.Generic;

namespace RealmRun
{
    public enum Stat { Strength, Vitality, Senses }

    /// <summary>What is kept between plays.</summary>
    [Serializable]
    public sealed class SaveData
    {
        [Serializable] public sealed class Lesson { public string name; public int times; }

        public int coins, gate, weapon;
        public int[] paid = new int[Tuning.Gates.Length]; // best pay for each gate. Anything at all means its king has fallen
        public List<Lesson> known = new List<Lesson>();   // hints already shown
        public bool musicOff, soundOff;
        // The hunter
        public int xp, strength, vitality, senses;
        public List<int> weapons = new List<int> { 0 }, moves = new List<int> { 0, 1 }, carried = new List<int> { 0, 1 }; // what you own, and the combos you take along

        public int Known(string name) { var l = known.Find(k => k.name == name); return l != null ? l.times : 0; }
        public void Learn(string name) { var l = known.Find(k => k.name == name); if (l == null) known.Add(new Lesson { name = name, times = 1 }); else l.times++; }

        // ---------- How far you have come ----------
        public bool Beaten(int gate) => paid[gate] > 0;
        public bool Open(int gate) => gate == 0 || Beaten(gate - 1) || Beaten(gate);
        /// <summary>The highest gate whose king you have beaten, or -1.</summary>
        public int Rank { get { for (int i = paid.Length - 1; i >= 0; i--) if (Beaten(i)) return i; return -1; } }
        public int Level => Growth.LevelAt(xp);
        public int Points => Level - 1 - strength - vitality - senses; // still to spend
        public int Of(Stat s) => s == Stat.Strength ? strength : s == Stat.Vitality ? vitality : senses;
        public bool CanRaise(Stat s) => Points > 0 && Of(s) < Hunter.MostPoints;

        public Hunter MakeHunter() => new Hunter { Strength = strength, Vitality = vitality, Senses = senses, Moves = carried.ConvertAll(m => (ComboKind)m).ToArray() };

        /// <summary>Puts anything out of range right, in case the file is old or damaged.</summary>
        public void Repair()
        {
            if (paid == null || paid.Length != Tuning.Gates.Length) Array.Resize(ref paid, Tuning.Gates.Length); if (known == null) known = new List<Lesson>();
            coins = Math.Max(0, coins); xp = Math.Max(0, xp); Tidy(ref weapons, Tuning.WeaponCount, 0); Tidy(ref moves, FightTuning.Combos.Length, 0, 1); Tidy(ref carried, FightTuning.Combos.Length);
            carried.RemoveAll(m => !moves.Contains(m)); if (carried.Count == 0) carried.Add(0); if (carried.Count > Hunter.MostMoves) carried.RemoveRange(Hunter.MostMoves, carried.Count - Hunter.MostMoves);
            strength = Fit(strength); vitality = Fit(vitality); senses = Fit(senses); if (Points < 0) strength = vitality = senses = 0;
            if (gate < 0 || gate >= Tuning.Gates.Length || !Open(gate)) gate = 0; if (!weapons.Contains(weapon)) weapon = 0;
        }

        static int Fit(int points) => Math.Max(0, Math.Min(Hunter.MostPoints, points));
        static void Tidy(ref List<int> list, int count, params int[] always)
        {
            if (list == null) list = new List<int>(); var clean = new List<int>(always); foreach (int n in list) if (n >= 0 && n < count && !clean.Contains(n)) clean.Add(n); list = clean;
        }
    }
}
