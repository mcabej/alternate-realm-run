using System;
using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>What is kept between plays.</summary>
    [Serializable]
    public sealed class SaveData
    {
        [Serializable] public sealed class Lesson { public string name; public int times; }

        public int coins, gate, weapon;
        public int[] paid = new int[5];                  // best pay for each gate
        public List<Lesson> known = new List<Lesson>();  // hints already shown

        public int Known(string name) { var l = known.Find(k => k.name == name); return l != null ? l.times : 0; }
        public void Learn(string name) { var l = known.Find(k => k.name == name); if (l == null) known.Add(new Lesson { name = name, times = 1 }); else l.times++; }

        /// <summary>Puts anything out of range right, in case the file is old or damaged.</summary>
        public void Repair()
        {
            if (gate < 0 || gate >= Tuning.Gates.Length) gate = 0; if (weapon < 0 || weapon >= Tuning.WeaponCount) weapon = 0;
            if (paid == null || paid.Length != Tuning.Gates.Length) Array.Resize(ref paid, Tuning.Gates.Length); if (known == null) known = new List<Lesson>();
        }
    }
}
