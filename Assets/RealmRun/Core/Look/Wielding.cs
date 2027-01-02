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

        static bool TakesBoth(Weapon w) => w != Weapon.Hook;

        static Clip GuardOf(Weapon w) => w == Weapon.Hammer ? Clips.Hasso : Clips.Chudan;

        /// <summary>In a fight he has it ready, each in a guard of its own: the sword in both hands with its point at them, the hammer in both hands up by his shoulder, the hook in one hand low beside him and the other hand up in front.</summary>
        internal static void Stand(Person f, Weapon w, double time)
        {
            if (TakesBoth(w))
                f.Loop(GuardOf(w), time, 0.24);
            else
                f.OnGuard(time * 1.2, 0.24);
        }

        /// <summary>The same guard, over whatever clip his legs play.</summary>
        internal static void OnGuard(Person f, Weapon w, double time)
        {
            if (!TakesBoth(w))
                return;
            var guard = GuardOf(w);
            f.Grip = 1;
            if (f.Move != guard)
                f.Above(guard, time % guard.Length);
        }

        const double recover = 0.28; // seconds from the end of a cut until it is back up. In half of that the blade whips round faster than in the cut itself

        /// <summary>On the run he has a sword or a hammer in both hands up by his right shoulder, as a swordsman charges, so every cut starts from where a cut starts. A hook he holds ready beside him, as in a fight.</summary>
        public static void Carry(Person f, Weapon w, double time)
        {
            bool runs = f.Move == Clips.Run;
            if (runs)
                f.ArmsEase = Math.Max(f.Ease, recover);
            if (!TakesBoth(w))
            {
                f.Above(Clips.Ready, time * 1.2 % Clips.Ready.Length);
                return;
            }
            f.Above(runs ? Clips.SwordRun : Clips.Hasso, runs ? f.At : 0.6);
            f.Grip = 1;
        }

        // His cuts to either side, taking turns
        static readonly Swing[] leftward =  { SlashRight, Overhead },
            rightward =  { Sweep, SlashLeft },
            bothLeftward =  { KesaLeft, LowLeft },
            bothRightward =  { LevelRight, KesaRight };

        /// <summary>way: l, r, u or d. nth: how many he made before.</summary>
        internal static Swing CutOf(char way, int nth, Weapon w) =>
            TakesBoth(w)
                ? way == 'l'
                    ? bothLeftward[nth / 2 % 2]
                    : way == 'r'
                        ? bothRightward[nth / 2 % 2]
                        : way == 'u'
                            ? Kiriage
                            : w == Weapon.Hammer
                                ? Slam
                                : Kiri
                : way == 'l'
                    ? leftward[nth / 2 % 2]
                    : way == 'r'
                        ? rightward[nth / 2 % 2]
                        : way == 'u'
                            ? Rising
                            : Leap;

        /// <summary>He meets a blow with one from the same side, and throws it out wide. fromRight: it comes from there, as he who strikes sees it.</summary>
        internal static Swing ParryOf(bool fromRight, Weapon w) =>
            fromRight
                ? TakesBoth(w)
                    ? KesaLeft
                    : SlashRight
                : TakesBoth(w)
                    ? KesaRight
                    : SlashLeft;
    }
}
