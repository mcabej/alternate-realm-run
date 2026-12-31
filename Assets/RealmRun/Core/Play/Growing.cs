using System;
using static RealmRun.Tuning;

namespace RealmRun
{
    /// <summary>What a gate left you with, for the end screen.</summary>
    public sealed class Gain { public int Xp, Levels, Rank = -1, Opened = -1; } // Rank: the one you just reached. Opened: a gate that just opened

    // Between runs: levels, points, ranks and the forge
    public sealed partial class Session
    {
        public Gain Gain { get; private set; } = new Gain();

        // Called once for every gate, won or lost. What you learn is yours at once, only the coins can still be lost
        void Learn()
        {
            var g = Gain = new Gain { Xp = Run.Xp }; int level = Save.Level, rank = Save.Rank, t = Run.Tier; Save.xp += g.Xp; g.Levels = Save.Level - level;
            if (Run.Mode == Mode.Win)
            {
                bool first = !Save.Beaten(t); Save.paid[t] = Math.Max(Save.paid[t], Run.BasePay); if (Save.Rank > rank) g.Rank = Save.Rank;
                if (first && t + 1 < Gates.Length) { g.Opened = t + 1; Save.gate = t + 1; } // the menu moves on with you
            }
            Saved?.Invoke();
        }

        // ---------- The hunter's points ----------
        public void ShowHunter() { Page = Page.Hunter; PageChanged?.Invoke(); }
        public void Raise(Stat s)
        {
            if (!Save.CanRaise(s)) return;
            if (s == Stat.Strength) Save.strength++; else if (s == Stat.Vitality) Save.vitality++; else Save.senses++;
            Saved?.Invoke(); PageChanged?.Invoke();
        }
        public void TakeBack() { Save.strength = Save.vitality = Save.senses = 0; Saved?.Invoke(); PageChanged?.Invoke(); }

        // ---------- The forge ----------
        public string Refused { get; private set; } // why the last thing you tapped did not work
        public void ShowForge() { Refused = null; Page = Page.Forge; PageChanged?.Invoke(); }

        /// <summary>Tap a weapon: buy it, or take it in hand if it is yours.</summary>
        public void Forge(Weapon w)
        {
            Refused = null; if (Save.weapons.Contains((int)w)) Save.weapon = (int)w; else if (Pay(Of(w).Price, Of(w).Name)) { Save.weapons.Add((int)w); Save.weapon = (int)w; }
            Saved?.Invoke(); PageChanged?.Invoke();
        }

        /// <summary>Tap a combo: buy it, or carry it, or leave it at home.</summary>
        public void Forge(ComboKind k)
        {
            int n = (int)k; var t = FightTuning.Of(k); Refused = null; bool room = Save.carried.Count < Hunter.MostMoves;
            if (!Save.moves.Contains(n)) { if (Pay(t.Price, t.Name)) { Save.moves.Add(n); if (room) Save.carried.Add(n); else Refused = $"{t.Name} is yours, but you can only carry {Hunter.MostMoves}. Leave one here first."; } }
            else if (Save.carried.Contains(n)) { if (Save.carried.Count > 1) Save.carried.Remove(n); else Refused = "Carry at least one combo."; }
            else if (room) Save.carried.Add(n); else Refused = $"You can only carry {Hunter.MostMoves}. Leave one here first.";
            Saved?.Invoke(); PageChanged?.Invoke();
        }

        bool Pay(int price, string name)
        {
            if (Save.coins < price) { Refused = $"{name} costs {price} coins. You need {price - Save.coins} more."; return false; }
            Save.coins -= price; return true;
        }

        // ---------- What those screens say ----------
        public static string RankName(int gate) => gate < 0 ? "E-rank hunter" : gate > 4 ? Gates[gate].Title.Replace(" gate", " hunter") : Gates[gate].Name + "-rank hunter";
        public string HunterTitle => $"{RankName(Save.Rank)}, level {Save.Level}";
        public string NextGoal => Save.Rank + 1 < Gates.Length ? $"Beat the king of {In(Save.Rank + 1)} to become {(Gates[Save.Rank + 1].Name is "A" or "S" ? "an" : "a")} {RankName(Save.Rank + 1)}." : "Every king has fallen. How deep can you go?";
        public double LevelPart => Save.Level >= Growth.MostLevel ? 1 : (double)(Save.xp - Growth.XpFor(Save.Level)) / (Growth.XpFor(Save.Level + 1) - Growth.XpFor(Save.Level));
        public string XpWords => Save.Level >= Growth.MostLevel ? "Highest level" : $"{Growth.XpFor(Save.Level + 1) - Save.xp} XP to level {Save.Level + 1}";
        public string PointWords => Save.Points > 0 ? $"{Points(Save.Points)} to spend" : Save.Level < Growth.MostLevel ? "Each level gives you a point to spend." : "Every point is spent.";
        static string Points(int n) => n == 1 ? "1 point" : n + " points";
        static string In(int gate) => gate > 4 ? "the " + Gates[gate].Title : "gate " + Gates[gate].Name; // in the middle of a sentence

        public string StatWords(Stat s)
        {
            var h = Save.MakeHunter(); int left = 4 - Save.vitality % 4;
            switch (s)
            {
                case Stat.Strength: return $"Hits and combos do {Math.Round(h.Might * 100 - 100)}% more";
                case Stat.Vitality: return (h.ExtraLives > 0 ? $"{h.ExtraLives} more {(h.ExtraLives == 1 ? "life" : "lives")}" : "No extra lives yet") + (Save.vitality < Hunter.MostPoints ? $", next in {Points(left)}" : "");
                default: return $"{Math.Round(h.Eye * 100 - 100)}% longer to parry and to stay on the beat";
            }
        }

        public string GainWords
        {
            get
            {
                string s = $"+{Gain.Xp} XP"; if (Gain.Levels > 0) s += $", now level {Save.Level}"; if (Save.Points > 0) s += $". {Points(Save.Points)} to spend"; return s;
            }
        }
    }
}
