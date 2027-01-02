using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>The ladder: every hit weighs more than the one below it, from a cut on the road up to the death of a king.</summary>
    static class Weights
    {
        const int Ice = 0xbfe4ff,
            Ember = 0xffb46a,
            Gilt = 0xffcf5a,
            Blood = 0xff3a22,
            Wrath = 0xff6a2c;

        static readonly Weight guarded = new Weight
            {
                Kick = 0.03,
                Sparks = 5,
                Fast = 6,
                Light = 0.35,
                Reach = 4,
                Color = Ember,
            },
            pressed = new Weight
            {
                Kick = 0.06,
                Roll = 0.006,
                Sparks = 9,
                Fast = 8,
                Line = 1.3,
                Light = 0.6,
                Reach = 5,
                Color = Ember,
            },
            open = new Weight
            {
                Kick = 0.1,
                Roll = 0.012,
                Sparks = 9,
                Fast = 9,
                Line = 1.9,
                Light = 0.6,
                Color = Gilt,
            },
            flick = new Weight
            {
                Kick = 0.13,
                Roll = 0.018,
                Sparks = 10,
                Fast = 10,
                Line = 2.4,
                Light = 0.7,
                Color = Ice,
            },
            sharpFlick = new Weight
            {
                Kick = 0.16,
                Roll = 0.022,
                Sparks = 14,
                Fast = 11,
                Line = 2.8,
                Light = 0.9,
                Color = Gilt,
            },
            finisher = new Weight
            {
                Kick = 0.26,
                Roll = 0.034,
                Zoom = 4,
                Sparks = 20,
                Fast = 13,
                Line = 3.6,
                Light = 1.2,
                Reach = 8,
                Color = Gilt,
            },
            parry = new Weight
            {
                Kick = 0.1,
                Roll = 0.012,
                Sparks = 14,
                Fast = 8,
                Wide = 0.8,
                Light = 0.8,
                Reach = 7,
                Color = Ember,
            },
            perfect = new Weight
            {
                Kick = 0.24,
                Roll = 0.032,
                Zoom = 4,
                Sparks = 30,
                Fast = 13,
                Wide = 0.9,
                Line = 3,
                Light = 1.4,
                Reach = 10,
                Color = Gilt,
            },
            breaks = new Weight
            {
                Freeze = 0.2,
                Kick = 0.16,
                Roll = 0.02,
                Zoom = 6,
                Sparks = 24,
                Shards = 12,
                Fast = 11,
                Wide = 1,
                Light = 1.5,
                Reach = 9,
                Color = Gilt,
                Chips = Palette.Gold,
            },
            kill = new Weight
            {
                Kick = 0.2,
                Roll = 0.025,
                Sparks = 16,
                Shards = 8,
                Fast = 12,
                Line = 3,
                Light = 0.9,
                Reach = 7,
                Color = Ice,
            },
            last = new Weight
            {
                Freeze = 0.24,
                Kick = 0.42,
                Roll = 0.055,
                Zoom = 7,
                Sparks = 34,
                Shards = 16,
                Fast = 16,
                Line = 4.4,
                Light = 1.7,
                Reach = 13,
                Color = Ice,
            },
            stage = new Weight
            {
                Freeze = 0.16,
                Slow = 0.5,
                Pace = 0.3,
                Kick = 0.3,
                Roll = 0.03,
                Zoom = -5,
                Shake = 0.3,
                Sparks = 40,
                Shards = 16,
                Fast = 13,
                Wide = 1,
                Light = 1.9,
                Reach = 15,
                Color = Wrath,
            },
            king = new Weight
            {
                Freeze = 0.24,
                Slow = 1.2,
                Pace = 0.3,
                Kick = 0.45,
                Roll = 0.06,
                Zoom = 9,
                Shake = 0.15,
                Sparks = 56,
                Shards = 22,
                Fast = 17,
                Wide = 0.7,
                Line = 6,
                Light = 1.8,
                Reach = 17,
                Color = 0xffdcaa,
            },
            hurt = new Weight
            {
                Freeze = 0.12,
                Kick = 0.36,
                Roll = 0.05,
                Shake = 0.1,
                Sparks = 12,
                Fast = 9,
                Line = 3,
                Light = 0.8,
                Reach = 4.5,
                Color = Blood,
            };

        /// <summary>What this one weighs, or nothing if it is no hit. Two blades that meet only count once they ring: see OfSteel.</summary>
        public static Weight Of(Run s, GameEvent e)
        {
            switch (e.Kind)
            {
                case EventKind.Cut:
                    return Cut(s.Tally.Chain);
                case EventKind.Hit:
                    return e.Flag ? open
                        : e.Pressed ? pressed
                        : guarded;
                case EventKind.Slash:
                    return e.Flag ? sharpFlick : flick;
                case EventKind.Combo:
                    return e.Combo == null ? null : finisher;
                case EventKind.Break:
                    return breaks;
                case EventKind.Stage:
                    return stage;
                case EventKind.Kill:
                    return e.Foe == s.Fight?.Boss ? king
                        : s.Fight?.Done != 0 ? last
                        : kill;
                case EventKind.Hurt:
                    return hurt;
                default:
                    return null;
            }
        }

        /// <summary>Two blades that meet.</summary>
        public static Weight OfSteel(bool clean) => clean ? perfect : parry;

        /// <summary>Everything holds still for as long as what has just happened deserves.</summary>
        public static void Hold(Run s)
        {
            foreach (var e in s.Moment.Events)
                if (Of(s, e) is Weight weight)
                    s.Moment.FreezeAtLeast(weight.Freeze);
        }

        // The longer your chain, the harder each one bites
        static Weight Cut(int chain)
        {
            double heat = Clamp((chain - 3) / 27.0, 0, 1);
            return new Weight
            {
                Freeze = Lerp(0.028, 0.04, heat),
                Kick = Lerp(0.07, 0.16, heat),
                Roll = Lerp(0.005, 0.02, heat),
                Sparks = (int)Lerp(14, 24, heat),
                Shards = (int)Lerp(4, 8, heat),
                Fast = Lerp(9, 14, heat),
                Line = Lerp(3, 4.4, heat),
                Light = Lerp(0.75, 1.4, heat),
                Reach = Lerp(4.5, 7, heat),
                Color = Ice,
            };
        }
    }
}
