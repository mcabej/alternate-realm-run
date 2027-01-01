using static RealmRun.FightTuning;

namespace RealmRun
{
    // Sharp: every flick on the beat so far
    public sealed class Combo
    {
        public Foe Foe;
        public string Keys = "";
        public double Time,
            Left = BrokenTime;
        public bool Sharp = true;
    }
}
