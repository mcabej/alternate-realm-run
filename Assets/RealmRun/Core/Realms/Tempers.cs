using System;
using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>Gives each of the crowd his own way of fighting back.</summary>
    public sealed class Tempers
    {
        readonly Chance chance;
        double lastStriker = -99;

        public Tempers(Chance chance) => this.chance = chance;

        /// <summary>level: how nasty it is where he stands. At 0 he only charges. duel: he stands between real fighters, so he leaves the tricks to them.</summary>
        public void Give(Mob i, double level, bool duel)
        {
            i.Home = i.X;
            i.Nerve = chance.Next();
            double roll = chance.Next();
            if (!(i is Grunt) || i.Mood != Mood.None)
                return;
            double strikers = level <= 0 || duel ? 0 : Clamp(0.1 + (level - 1) * 0.09, 0.1, 0.4);
            i.Mood =
                roll < strikers && Math.Abs(i.D - lastStriker) > 7 ? Mood.Strike
                : roll > 0.68 && level > 0 ? Mood.Dodge
                : Mood.Rush;
            // a real fighter hiding in the crowd
            if (i.Mood == Mood.Rush && i.Y == 0 && level >= 1.5 && !duel)
            {
                double real = chance.Next(),
                    many = 0.05 + level * 0.035;
                if (real < many)
                    i.Mood = real < many * 0.35 ? Mood.Block : Mood.Duel;
            }
            if (i.Mood == Mood.Strike)
                lastStriker = i.D;
        }
    }
}
