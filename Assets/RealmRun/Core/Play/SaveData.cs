using System;
using System.Collections.Generic;
using System.Linq;

namespace RealmRun
{
    public enum Stat
    {
        Strength,
        Vitality,
        Senses,
    }

    /// <summary>
    /// What is kept between plays. Everything you can own is kept by its name, never by its place in a list, so things can be added and
    /// moved about in the game without mixing up what anybody has. That makes those names permanent: change what a thing is called on
    /// screen, not what it is called here. A field that is new starts at its default in an older save. If one has to change its meaning,
    /// raise Latest and put the step in Repair.
    /// </summary>
    [Serializable]
    public sealed class SaveData
    {
        public const int Latest = 2; // 1 is OldSave
        static readonly string[] firstWeapons =  { "Sword" },
            firstMoves =  { "Flurry", "Launcher" };

        [Serializable]
        public sealed class Lesson
        {
            public string name;
            public int times;
        }

        public int version = Latest;
        public long seen; // when time was last counted, in seconds since 1970. Zero: never
        public Pile wallet = new Pile(); // everything you can spend, by the names in Goods
        public Pile best = new Pile(); // best pay for each gate. Anything at all means its king has fallen
        public Pile reached = new Pile(); // how far you got at each gate whose king still stands, as Reach counts it
        public string gate = "D",
            weapon = "Sword"; // the gate the menu stands at, and what is in hand
        public List<Lesson> known = new List<Lesson>(); // hints already shown
        public bool musicOff,
            soundOff;

        // The hunter. There is only ever one
        public int xp,
            strength,
            vitality,
            senses;
        public List<string> weapons = new List<string>(firstWeapons),
            moves = new List<string>(firstMoves),
            carried = new List<string>(firstMoves); // what you own, and the combos you take along
        public List<string> clothes = new List<string>(),
            worn = new List<string>(); // what hangs in the wardrobe, and what he has on. Looks only: nothing here may change a fight

        public Looks looks = new Looks();
        public bool made; // you have made your own hero, or said that the one there is will do
        public Looks waiting = new Looks(); // until then: the man you were making before you turned to a woman, or the other way round

        /// <summary>How you look.</summary>
        public Looks Looks => looks.Untouched ? Starts.Hunter.Looks : looks;

        // The base
        public List<Recruit> recruits = new List<Recruit>();

        public int Known(string name)
        {
            var l = known.Find(k => k.name == name);
            return l != null ? l.times : 0;
        }

        public void Learn(string name)
        {
            var l = known.Find(k => k.name == name);
            if (l == null)
                known.Add(new Lesson { name = name, times = 1 });
            else
                l.times++;
        }

        // ---------- What you have ----------
        public int Coins => wallet.Of(Goods.Coins);
        public Weapon Weapon
        {
            get => Names<Weapon>.Find(weapon, out var w) ? w : Weapon.Sword;
            set => weapon = Names<Weapon>.Of(value);
        }

        public bool Owns(Weapon w) => weapons.Contains(Names<Weapon>.Of(w));

        public bool Owns(ComboKind k) => moves.Contains(Names<ComboKind>.Of(k));

        public bool Carries(ComboKind k) => carried.Contains(Names<ComboKind>.Of(k));

        // ---------- How far you have come ----------
        public int Gate
        {
            get => Math.Max(0, Array.FindIndex(Tuning.Gates, g => g.Name == gate));
            set => gate = Tuning.Gates[value].Name;
        }

        public int Paid(int gate) => best.Of(Tuning.Gates[gate].Name);

        public void Pays(int gate, int pay)
        {
            if (pay > Paid(gate))
                best.Set(Tuning.Gates[gate].Name, pay);
        }

        /// <summary>How far you ever got at this gate, as Reach counts it.</summary>
        public int Reached(int gate) => Beaten(gate) ? Reach.All : reached.Of(Tuning.Gates[gate].Name);

        public void Reaches(int gate, int far)
        {
            if (far > Reached(gate))
                reached.Set(Tuning.Gates[gate].Name, far);
        }

        public bool Beaten(int gate) => Paid(gate) > 0;

        public bool Open(int gate) => gate == 0 || Beaten(gate - 1) || Beaten(gate);

        /// <summary>The highest gate whose king you have beaten, or -1.</summary>
        public int Rank
        {
            get
            {
                for (int i = Tuning.Gates.Length - 1; i >= 0; i--)
                    if (Beaten(i))
                        return i;
                return -1;
            }
        }
        public int Level => Growth.LevelAt(xp);

        // still to spend
        public int Points => Level - 1 - strength - vitality - senses;

        public int Of(Stat s) =>
            s == Stat.Strength ? strength
            : s == Stat.Vitality ? vitality
            : senses;

        public bool CanRaise(Stat s) => Points > 0 && Of(s) < Hunter.MostPoints;

        public Hunter MakeHunter()
        {
            var take = new List<ComboKind>();
            foreach (var name in carried)
                if (Names<ComboKind>.Find(name, out var k))
                    take.Add(k);
            return new Hunter
            {
                Strength = strength,
                Vitality = vitality,
                Senses = senses,
                Moves = take.ToArray(),
                Told = new HashSet<string>(known.Select(l => l.name)),
            };
        }

        /// <summary>Puts anything out of range right, in case the file is old or damaged. What you own is never thrown away, even if this version of the game does not know it.</summary>
        public void Repair()
        {
            if (version < Latest)
                version = Latest;
            if (wallet == null)
                wallet = new Pile();
            if (best == null)
                best = new Pile();
            if (reached == null)
                reached = new Pile();
            wallet.Repair();
            best.Repair();
            reached.Repair();
            if (known == null)
                known = new List<Lesson>();
            known.RemoveAll(l => l == null);
            xp = Math.Max(0, xp);
            seen = Math.Max(0, seen);
            Tidy(ref weapons, firstWeapons);
            Tidy(ref moves, firstMoves);
            Tidy(ref carried);
            Tidy(ref clothes);
            Tidy(ref worn);
            worn.RemoveAll(c => !clothes.Contains(c));
            carried.RemoveAll(m => !moves.Contains(m) || !Names<ComboKind>.Find(m, out _));
            if (carried.Count == 0)
                carried.Add(firstMoves[0]);
            if (carried.Count > Hunter.MostMoves)
                carried.RemoveRange(Hunter.MostMoves, carried.Count - Hunter.MostMoves);
            strength = Fit(strength);
            vitality = Fit(vitality);
            senses = Fit(senses);
            if (Points < 0)
                strength = vitality = senses = 0;
            Gate = Open(Gate) ? Gate : 0;
            Weapon = Owns(Weapon) ? Weapon : Weapon.Sword;
            looks = looks ?? new Looks();
            looks.Repair();
            waiting = waiting ?? new Looks();
            waiting.Repair();
            if (recruits == null)
                recruits = new List<Recruit>();
            recruits.RemoveAll(r => r == null || string.IsNullOrEmpty(r.who));
            foreach (var r in recruits)
                r.Repair();
        }

        static int Fit(int points) => Math.Max(0, Math.Min(Hunter.MostPoints, points));

        static void Tidy(ref List<string> list, params string[] always)
        {
            var clean = new List<string>(always);
            if (list != null)
                foreach (var n in list)
                    if (!string.IsNullOrEmpty(n) && !clean.Contains(n))
                        clean.Add(n);
            list = clean;
        }
    }

    /// <summary>The names an enum is kept by in the save.</summary>
    public static class Names<T>
        where T : struct, Enum
    {
        static readonly T[] all = (T[])Enum.GetValues(typeof(T));
        static readonly string[] names = Array.ConvertAll(all, t => t.ToString());

        public static string Of(T thing) => names[Array.IndexOf(all, thing)];

        public static bool Find(string name, out T thing)
        {
            int i = Array.IndexOf(names, name);
            thing = i < 0 ? default : all[i];
            return i >= 0;
        }
    }
}
