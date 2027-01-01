using System;
using static RealmRun.Tuning;

namespace RealmRun
{
    /// <summary>What the game says: a word for what just happened, and the words on the screens.</summary>
    public sealed partial class Session
    {
        // ---------- A word or two for what just happened ----------
        public string Call => callTime > 0 ? call : null;
        public bool CallBig { get; private set; }
        string call;
        double callTime;

        void Say(string words, double time = 0.7, bool big = false)
        {
            call = words;
            callTime = time;
            CallBig = big;
        }

        static readonly string[] numbers = { "none", "one", "two", "three", "four", "five", "six", "seven", "eight" };

        static string InWords(int n) => n < numbers.Length ? numbers[n] : n.ToString();

        void Announce(GameEvent e, bool flurry)
        {
            switch (e.Kind)
            {
                case EventKind.Parry:
                    Say(e.Flag ? "Perfect parry" : "Parry", 0.5, e.Flag);
                    break;
                case EventKind.Clash:
                    Say("Blocked", 0.6);
                    break;
                case EventKind.Early:
                    Say("Too early", 0.6);
                    break;
                case EventKind.Late:
                    Say("Too late");
                    break;
                case EventKind.Break:
                    if (!flurry)
                        Say("Guard broken. Flick a combo", 1.1, true);
                    break;
                case EventKind.Combo:
                    Say(e.Combo != null ? FightTuning.Of(e.Combo.Value).Name + (e.Flag ? ", on the beat" : "") : "Dropped it", 0.8, e.Flag);
                    break;
                case EventKind.Missed:
                    Say("Too slow");
                    break;
                case EventKind.Stage:
                    Say(e.Foe.StageWords, 1.5, true);
                    break;
                case EventKind.Wind:
                    if (e.IsFlurry)
                        Say($"Parry all {InWords(e.Number)}", 1.1, true);
                    break;
                case EventKind.Flurry:
                    Say("Parried them all", 1.1, true);
                    break;
                case EventKind.Life:
                    Say("Life back", 0.9, true);
                    break;
                case EventKind.Fight:
                    Say(
                        e.Number > 5 ? $"First strike: {e.Number}% off their guard"
                            : e.Flag ? $"The {Run.Fight.Boss.Name.ToLowerInvariant()}"
                            : "Fight",
                        1.2,
                        true
                    );
                    break;
                case EventKind.Dodge:
                    if (e.Flag)
                        Say("He’s open");
                    break;
            }
        }

        // ---------- What the screens say ----------
        public string GateWords // one short line
        {
            get
            {
                if (Shut)
                    return $"Beat the king of {In(locked - 1)} to open it";
                var t = Gates[Save.Gate];
                int best = Save.Paid(Save.Gate),
                    lives = t.Lives + Save.MakeHunter().ExtraLives;
                return $"{(Save.Level < t.For ? $"For level {t.For}. " : "")}{lives} {(lives == 1 ? "life" : "lives")}{(t.NoHeal ? ", none back" : "")}. {(best > 0 ? $"Best pay {best} of {t.Worth}" : $"Pays up to {t.Worth}")}";
            }
        }
        public string FirstStrikeWords =>
            Run.Fight != null ? "" : $"First strike {Math.Floor(Run.Tally.Charge / FullCharge * Run.Gate.First * 100 + 0.5)}%";
        public double NextPayTimes => PayTimes[Math.Min(PayTimes.Length, Run.Depth + 1) - 1];
        public string EndTitle =>
            Run.Mode != Mode.Win ? "You fell"
            : Gain.Rank >= 0 ? RankName(Gain.Rank)
            : $"{Run.Fight.Boss.Name} down";
        public string EndPay
        {
            get
            {
                if (Run.Mode == Mode.Win)
                    return $"{Run.BasePay} of {Run.Gate.Worth} coins";
                var boss = Run.Fight?.Boss;
                return boss != null
                    ? $"{boss.Name} at {Math.Ceiling(boss.Hp / boss.MaxHp * 100)}%"
                    : $"{Math.Min(100, Math.Floor(Run.You.D / Run.Course.End * 100 + 0.5))}% of the way";
            }
        }
        public string EndWords =>
            Run.Mode == Mode.Win
                ? $"{(Run.Pot != Run.BasePay ? $"That makes {Run.Pot} so far. " : "")}{(Gain.Opened >= 0 ? $"{Gates[Gain.Opened].Title} is open. " : "")}Take the coins now, or run {In(Math.Min(Gates.Length - 1, Run.Tier + 1))} for {NextPayTimes}× pay. Fall there and you lose the coins."
                : Run.Health.Why + (Run.Pot > 0 ? $" You lost {Run.Pot} coins." : "");
    }
}
