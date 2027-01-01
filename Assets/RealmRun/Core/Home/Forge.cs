using System;

namespace RealmRun
{
    /// <summary>Where coins buy weapons and combos, and where you choose what to take along.</summary>
    public sealed class Forge : Room
    {
        internal Forge(SaveData save, Action changed)
            : base(save, changed) { }

        /// <summary>Tap a weapon: buy it, or take it in hand if it is yours.</summary>
        public void Tap(Weapon w)
        {
            Refused = null;
            if (Save.Owns(w))
                Save.Weapon = w;
            else if (Pay(Tuning.Of(w).Price, Tuning.Of(w).Name))
            {
                Save.weapons.Add(Names<Weapon>.Of(w));
                Save.Weapon = w;
            }
            Changed();
        }

        /// <summary>Tap a combo: buy it, or carry it, or leave it at home.</summary>
        public void Tap(ComboKind k)
        {
            string n = Names<ComboKind>.Of(k);
            var t = FightTuning.Of(k);
            Refused = null;
            bool room = Save.carried.Count < Hunter.MostMoves;
            if (!Save.Owns(k))
            {
                if (Pay(t.Price, t.Name))
                {
                    Save.moves.Add(n);
                    if (room)
                        Save.carried.Add(n);
                    else
                        Refused = $"{t.Name} is yours, but you can only carry {Hunter.MostMoves}. Leave one here first.";
                }
            }
            else if (Save.Carries(k))
            {
                if (Save.carried.Count > 1)
                    Save.carried.Remove(n);
                else
                    Refused = "Carry at least one combo.";
            }
            else if (room)
                Save.carried.Add(n);
            else
                Refused = $"You can only carry {Hunter.MostMoves}. Leave one here first.";
            Changed();
        }
    }
}
