using System;
using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>
    /// The first kind of save, which kept things by their place in a list. This is how those lists stood then, so never change it: it is
    /// here for people who come back after a long time.
    /// </summary>
    [Serializable]
    public sealed class OldSave
    {
        static readonly string[] gateNames =  { "D", "C", "B", "A", "S", "L", "M" },
            weaponNames =  { "Sword", "Hammer", "Hook" },
            moveNames =  { "Flurry", "Launcher", "Sweep", "Shove", "Sunder", "Drain" };

        public int coins,
            gate,
            weapon;
        public int[] paid = new int[0];
        public List<SaveData.Lesson> known = new List<SaveData.Lesson>();
        public bool musicOff,
            soundOff;
        public int xp,
            strength,
            vitality,
            senses;
        public List<int> weapons = new List<int> { 0 },
            moves = new List<int> { 0, 1 },
            carried = new List<int> { 0, 1 };

        public SaveData Bring()
        {
            var s = new SaveData
            {
                known = known,
                musicOff = musicOff,
                soundOff = soundOff,
                xp = xp,
                strength = strength,
                vitality = vitality,
                senses = senses,
                weapons = Name(weapons, weaponNames),
                moves = Name(moves, moveNames),
                carried = Name(carried, moveNames),
            };
            s.wallet.Add(Goods.Coins, Math.Max(0, coins));
            for (int i = 0; paid != null && i < paid.Length && i < gateNames.Length; i++)
                if (paid[i] > 0)
                    s.best.Set(gateNames[i], paid[i]);
            if (gate >= 0 && gate < gateNames.Length)
                s.gate = gateNames[gate];
            if (weapon >= 0 && weapon < weaponNames.Length)
                s.weapon = weaponNames[weapon];
            s.Repair();
            return s;
        }

        static List<string> Name(List<int> places, string[] names)
        {
            var list = new List<string>();
            if (places != null)
                foreach (int n in places)
                    if (n >= 0 && n < names.Length)
                        list.Add(names[n]);
            return list;
        }
    }
}
