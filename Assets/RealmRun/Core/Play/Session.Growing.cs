using System;
using static RealmRun.Tuning;

namespace RealmRun
{
    /// <summary>What a gate left you with, for the end screen.</summary>
    // Rank: the one you just reached. Opened: a gate that just opened
    public sealed class Gain
    {
        public int Xp,
            Levels,
            Rank = -1,
            Opened = -1;
    }

    // Between runs: levels, points and ranks. The rooms of the base are in Core/Home
    public sealed partial class Session
    {
        public Gain Gain { get; private set; } = new Gain();

        // Called once for every gate, won or lost. What you learn is yours at once, only the coins can still be lost
        void Learn()
        {
            int level = Save.Level,
                rank = Save.Rank,
                t = Run.Tier;
            var r = new Report(Run, felled, !Save.Beaten(t));
            var g = Gain = new Gain { Xp = r.Xp };
            Save.xp += r.Xp;
            g.Levels = Save.Level - level;
            if (r.Won)
            {
                Save.Pays(t, r.Pay);
                if (Save.Rank > rank)
                    g.Rank = Save.Rank;
                // the menu moves on with you
                if (r.First && t + 1 < Gates.Length)
                {
                    g.Opened = t + 1;
                    Save.Gate = t + 1;
                }
            }
            foreach (var room in Rooms)
                room.Hear(r);
            Saved?.Invoke();
        }

        // ---------- The hunter's points ----------
        public void ShowHunter()
        {
            Room = null;
            Page = Page.Hunter;
            PageChanged?.Invoke();
        }

        public void Raise(Stat s)
        {
            if (!Save.CanRaise(s))
                return;
            if (s == Stat.Strength)
                Save.strength++;
            else if (s == Stat.Vitality)
                Save.vitality++;
            else
                Save.senses++;
            Saved?.Invoke();
            PageChanged?.Invoke();
        }

        public void TakeBack()
        {
            Save.strength = Save.vitality = Save.senses = 0;
            Saved?.Invoke();
            PageChanged?.Invoke();
        }

        // ---------- What those screens say ----------
        public static string RankName(int gate) =>
            gate < 0 ? "E-rank hunter"
            : gate > 4 ? Gates[gate].Title.Replace(" gate", " hunter")
            : Gates[gate].Name + "-rank hunter";

        public string HunterTitle => $"{RankName(Save.Rank)}, level {Save.Level}";
        public string NextGoal =>
            Save.Rank + 1 < Gates.Length
                ? $"Next rank: beat the king of {In(Save.Rank + 1)}."
                : "Every king has fallen. How deep can you go?";
        public double LevelPart =>
            Save.Level >= Growth.MostLevel
                ? 1
                : (double)(Save.xp - Growth.XpFor(Save.Level)) / (Growth.XpFor(Save.Level + 1) - Growth.XpFor(Save.Level));
        public string XpWords =>
            Save.Level >= Growth.MostLevel ? "Highest level" : $"{Growth.XpFor(Save.Level + 1) - Save.xp} XP to level {Save.Level + 1}";
        public string PointWords =>
            Save.Points > 0 ? $"{Points(Save.Points)} to spend"
            : Save.Level < Growth.MostLevel ? "Each level gives you a point to spend."
            : "Every point is spent.";

        static string Points(int n) => n == 1 ? "1 point" : n + " points";

        static string In(int gate) => gate > 4 ? "the " + Gates[gate].Title : "gate " + Gates[gate].Name; // in the middle of a sentence

        public string StatWords(Stat s)
        {
            var h = Save.MakeHunter();
            int left = 4 - Save.vitality % 4;
            switch (s)
            {
                case Stat.Strength:
                    return $"Hits and combos do {Math.Round(h.Might * 100 - 100)}% more";
                case Stat.Vitality:
                    return (h.ExtraLives > 0 ? $"{h.ExtraLives} more {(h.ExtraLives == 1 ? "life" : "lives")}" : "No extra lives yet")
                        + (Save.vitality < Hunter.MostPoints ? $", next in {Points(left)}" : "");
                default:
                    return $"{Math.Round(h.Eye * 100 - 100)}% longer to parry and to stay on the beat";
            }
        }

        public string GainWords
        {
            get
            {
                string s = $"+{Gain.Xp} XP";
                if (Gain.Levels > 0)
                    s += $", now level {Save.Level}";
                if (Save.Points > 0)
                    s += $". {Points(Save.Points)} to spend";
                return s;
            }
        }
    }
}
