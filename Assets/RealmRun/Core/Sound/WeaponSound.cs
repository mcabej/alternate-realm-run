using System;

namespace RealmRun
{
    /// <summary>What you hear of a weapon of yours.</summary>
    sealed class WeaponSound
    {
        static readonly WeaponSound sword = new WeaponSound(Cues.SwingSword, Cues.TakeSword, 0),
            hammer = new WeaponSound(Cues.SwingHammer, Cues.TakeHammer, -2.5),
            hook = new WeaponSound(Cues.SwingHook, Cues.TakeHook, 1);

        /// <summary>It through the air, and as you take it in hand.</summary>
        public readonly Cue Swing,
            Take;

        /// <summary>How much higher it hits than a sword, in semitones. A heavy one hits lower.</summary>
        public readonly double Heft;

        WeaponSound(Cue swing, Cue take, double heft)
        {
            Swing = swing;
            Take = take;
            Heft = heft;
        }

        public static WeaponSound Of(Weapon weapon) =>
            weapon switch
            {
                Weapon.Sword => sword,
                Weapon.Hammer => hammer,
                Weapon.Hook => hook,
                _ => throw new ArgumentOutOfRangeException(nameof(weapon), weapon, "It makes no sound"),
            };
    }
}
