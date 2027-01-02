using static RealmRun.Tuning;

namespace RealmRun
{
    /// <summary>Which gate the menu stands in front of. You can look at a closed one, but not run it.</summary>
    public sealed class GateChoice
    {
        readonly SaveData save;

        internal GateChoice(SaveData save) => this.save = save;

        /// <summary>The closed gate you are looking at, or -1.</summary>
        public int Locked { get; private set; } = -1;
        public bool Shut => Locked >= 0;

        /// <summary>The gate you are looking at, closed or not.</summary>
        public int Shown => Shut ? Locked : save.Gate;

        /// <summary>One gate up or down the ranks. An open one is yours to run from then on. False if there is none that way.</summary>
        internal bool Turn(int way)
        {
            int to = Shown + way;
            if (to < 0 || to >= Gates.Length)
                return false;
            Locked = save.Open(to) ? -1 : to;
            if (!Shut)
                save.Gate = to;
            return true;
        }

        /// <summary>Back to the one you can run.</summary>
        internal void LookAway() => Locked = -1;

        /// <summary>One short line about it.</summary>
        public string Words
        {
            get
            {
                if (Shut)
                    return $"Beat the king of {Ranks.Gate(Locked - 1)} to open it";
                var t = GateAt(save.Gate);
                int best = save.Paid(save.Gate),
                    lives = t.Lives + save.MakeHunter().ExtraLives;
                return $"{(save.Level < t.For ? $"For level {t.For}. " : "")}{lives} {(lives == 1 ? "life" : "lives")}{(t.NoHeal ? ", none back" : "")}. {(best > 0 ? $"Best pay {best} of {t.Worth}" : $"Pays up to {t.Worth}")}";
            }
        }
    }
}
