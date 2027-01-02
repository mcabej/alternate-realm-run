using System;

namespace RealmRun
{
    /// <summary>A word or two for what has just happened.</summary>
    sealed class Callouts
    {
        string words;
        double left; // seconds

        /// <summary>What is being said at this moment, or nothing.</summary>
        public string Words => left > 0 ? words : null;
        public bool Big { get; private set; }

        public void Pass(double dt) => left -= dt;

        public void Hush() => left = 0;

        void Say(string words, double time = 0.7, bool big = false)
        {
            this.words = words;
            left = time;
            Big = big;
        }

        static readonly string[] numbers = { "none", "one", "two", "three", "four", "five", "six", "seven", "eight" };

        static string InWords(int n) => n < numbers.Length ? numbers[n] : n.ToString();

        /// <summary>This has just happened in this run.</summary>
        public void Hear(Run run, GameEvent e)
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
                    if (!run.Moment.Events.Exists(other => other.Kind == EventKind.Flurry))
                        Say("Guard broken. Flick a combo", 1.1, true);
                    break;
                case EventKind.Combo:
                    Say(e.Combo != null ? FightTuning.Of(e.Combo.Value).Name + (e.Flag ? ", on the beat" : "") : "Dropped it", 0.8, e.Flag);
                    break;
                case EventKind.Missed:
                    Say("Too slow");
                    break;
                case EventKind.Front when e.Foe.Name != "":
                    Say($"The {e.Foe.Name.ToLowerInvariant()}", 1.2, true);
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
                            : e.Flag ? $"The {run.Fight.Boss.Name.ToLowerInvariant()}"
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
    }
}
