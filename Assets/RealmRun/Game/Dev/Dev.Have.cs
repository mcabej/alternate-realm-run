#if UNITY_EDITOR || REALMRUN_STAGING
using System;
using UnityEngine;

namespace RealmRun
{
    // What is in the save: level, points, coins, weapons and gates
    sealed partial class Dev
    {
        void HavePart()
        {
            Head("What you have");
            Number("Level", () => Save.Level.ToString(), by => SetLevel(Save.Level + by));
            foreach (Stat s in Enum.GetValues(typeof(Stat)))
            {
                var stat = s;
                Number(stat.ToString(), () => $"{Save.Of(stat)} of {Hunter.MostPoints}", by => SetStat(stat, Save.Of(stat) + by));
            }
            var coins = Ui.Words("Coins", list, 16, Ui.Gold, true);
            rows.Add(() => coins.text = $"{Save.Coins:N0} coins");
            var money = Row(46);
            Chip(money, "+1,000", () => Coins(1000));
            Chip(money, "+10,000", () => Coins(10000));
            Chip(money, "None", () => Coins(-Save.Coins));
            Chip(Row(46), "Own every weapon and combo", OwnAll, OwnsAll);
            Chip(Row(46), "Open every gate", OpenAll, () => Save.Open(Tuning.Gates.Length - 1));
        }

        void SetLevel(int level)
        {
            Save.xp = Growth.XpFor(Mathf.Clamp(level, 1, Growth.MostLevel));
            if (Save.Points < 0)
                Save.strength = Save.vitality = Save.senses = 0;
            SetHunter();
        }

        void SetStat(Stat s, int to) // raises the level if there are not enough points
        {
            to = Mathf.Clamp(to, 0, Hunter.MostPoints);
            if (s == Stat.Strength)
                Save.strength = to;
            else if (s == Stat.Vitality)
                Save.vitality = to;
            else
                Save.senses = to;
            if (Save.Points < 0)
                Save.xp = Growth.XpFor(1 + Save.strength + Save.vitality + Save.senses);
            SetHunter();
        }

        void SetHunter() // the one in the run as well
        {
            if (Run == null)
                return;
            var from = Save.MakeHunter();
            var h = Run.Gear.Hunter;
            h.Strength = from.Strength;
            h.Vitality = from.Vitality;
            h.Senses = from.Senses;
            h.Moves = from.Moves;
            if (!Run.Active)
                return;
            if (lives > 0)
            {
                h.Vitality = Math.Max(h.Vitality, (lives - Run.Gate.Lives + (Run.Gear.Has(Power.Greed) ? 1 : 0)) * 4);
                Run.Health.Lives = lives;
            }
            else
                Run.Health.Lives = Math.Min(Run.Health.Lives, Run.Health.Max);
        }

        void Coins(int more) => Save.wallet.Set(Goods.Coins, (int)Math.Min(9999999L, (long)Save.Coins + more));

        bool OwnsAll()
        {
            foreach (Weapon w in Enum.GetValues(typeof(Weapon)))
                if (!Save.Owns(w))
                    return false;
            foreach (ComboKind k in Enum.GetValues(typeof(ComboKind)))
                if (!Save.Owns(k))
                    return false;
            return true;
        }

        void OwnAll()
        {
            foreach (Weapon w in Enum.GetValues(typeof(Weapon)))
                if (!Save.Owns(w))
                    Save.weapons.Add(Names<Weapon>.Of(w));
            foreach (ComboKind k in Enum.GetValues(typeof(ComboKind)))
            {
                var name = Names<ComboKind>.Of(k);
                if (!Save.Owns(k))
                    Save.moves.Add(name);
                if (!Save.Carries(k) && Save.carried.Count < Hunter.MostMoves)
                    Save.carried.Add(name);
            }
            SetHunter();
        }

        // the least a king pays
        void OpenAll()
        {
            for (int i = 0; i < Tuning.Gates.Length - 1; i++)
                Save.Pays(i, Tuning.Gates[i].Worth / 5);
        }
    }
}
#endif
