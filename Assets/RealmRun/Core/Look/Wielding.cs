using System;
using static RealmRun.Swings;

namespace RealmRun
{
    /// <summary>How you hold each of your weapons, and cut with it.</summary>
    public static class Wielding
    {
        internal static HeldModel InHand(Weapon w) =>
            w == Weapon.Sword ? Parts.Sword
            : w == Weapon.Hammer ? Parts.Hammer
            : Parts.Hook;

        /// <summary>In a fight he has it ready: the sword and the hook between him and them, the hammer up by his shoulder in both hands, and all of it breathes along with him.</summary>
        internal static void OnGuard(Person f, Weapon w, double time)
        {
            double breath = Math.Sin(time * 2.6) * 0.012;
            f.Near = true; // all of it from his chest
            if (w == Weapon.Hammer)
            {
                f.Hold(new Vec(0.22, breath, -0.43), new Vec(0.40, 0.88, 0.16), new Vec(0, 0.1, -1));
                f.Grip = 1;
            }
            else if (w == Weapon.Hook)
                f.Hold(new Vec(0.46, 0.03 + breath, -0.39), new Vec(0.34, 0.90, -0.10), new Vec(-0.5, 0, -0.85));
            else
                f.Hold(new Vec(0.44, -0.09 + breath, -0.41), new Vec(0.02, 0.60, -0.80), new Vec(0.71, -0.57, -0.42));
        }

        /// <summary>On the run a blade trails behind him instead of pumping up and down with his fist, but his arm still moves with his shoulders. phase: strides taken.</summary>
        public static void Carry(Person f, Weapon w, double phase, bool air = false)
        {
            double pump = air ? 0 : Math.Sin((phase + 0.08) * Math.PI * 2),
                hop = air ? 0.08 : Math.Cos(phase * Math.PI * 4) * 0.02;
            if (w == Weapon.Hammer)
                f.Rest = 1;
            else if (w == Weapon.Hook)
                f.Hold(
                    new Vec(0.52, 1.0 + hop + pump * 0.03, 0.02 - pump * 0.10),
                    new Vec(0.66, 0.42 + pump * 0.06, 0.60),
                    new Vec(0.2, -0.8, -0.5),
                    0.9
                );
            else
                f.Hold(
                    new Vec(0.50, 0.96 + hop + pump * 0.03, 0.10 - pump * 0.12),
                    new Vec(0.34, -0.16 + pump * 0.06, 0.92),
                    new Vec(-0.87, 0.5, 0),
                    0.9
                ); // the edge is where his wrist has to turn least
        }

        // His cuts to either side, taking turns
        static readonly Swing[] leftward =  { SlashRight, Overhead },
            rightward =  { Sweep, SlashLeft };

        /// <summary>way: l, r, u or d. nth: how many he made before. two: with both hands.</summary>
        internal static Swing CutOf(char way, int nth, bool two) =>
            two
                ? way == 'l'
                    ? Heavy
                    : way == 'r'
                        ? HeavyBack
                        : way == 'u'
                            ? Rising
                            : Slam
                : way == 'l'
                    ? leftward[nth / 2 % 2]
                    : way == 'r'
                        ? rightward[nth / 2 % 2]
                        : way == 'u'
                            ? Rising
                            : Leap;

        /// <summary>He meets a blow with one from the same side, and throws it out wide. fromRight: it comes from there, as he who strikes sees it.</summary>
        internal static Swing ParryOf(bool fromRight, bool two) =>
            fromRight
                ? two
                    ? Heavy
                    : SlashRight
                : two
                    ? HeavyBack
                    : SlashLeft;
    }
}
