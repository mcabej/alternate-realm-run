using System;

namespace RealmRun
{
    /// <summary>
    /// Every movement of a person, each a take in Resources/Moves/Moves.fbx made from the file with the same name in Art/Moves. How they were
    /// measured, and what makes a good one, is in docs/ANIMATION.md.
    /// </summary>
    public static class Clips
    {
        /// <summary>The take that Unity makes a second time, from the other side, and what that one is called.</summary>
        public const string BothWays = "two-handed-horizontal-swing",
            Mirrored = BothWays + " mirrored";

        public static readonly Clip Run = new Clip("sprint", 0.792),
            Jog = new Clip("jog", 1.167),
            Back = new Clip("walk-backwards", 0.958),
            StrafeLeft = new Clip("strafe-left", 0.958),
            StrafeRight = new Clip("strafe-right", 0.958),
            PoleRun = new Clip("polearm-run", 0.792),
            SlideIn = new Clip("slide-start", 0.792),
            JumpUp = new Clip("ninjajump-start", 0.958),
            JumpHang = new Clip("ninjajump-idle", 1.958),
            JumpDown = new Clip("jump-running", 1.208),
            DodgeLeft = new Clip("dodge-left", 1),
            DodgeRight = new Clip("dodge-right", 1),
            Ready = new Clip("idle-sword", 2.042),
            AtEase = new Clip("one-hand-weapon-idle", 2.583),
            ReadyTwo = new Clip("two-handed-overhead-slam", 1.792),
            ReadyPole = new Clip("polearm-idle", 2.583),
            ReadyShield = new Clip("idle-shield", 2.458),
            Folded = new Clip("idle-foldarms", 2.458),
            Slash = new Clip("one-hand-slash-combo", 1.75),
            Overhead = new Clip("sword-attack", 1.875),
            Rising = new Clip("sword-regular-a", 0.417),
            Sweep = new Clip("sword-regular-b", 0.542),
            Spin = new Clip("sword-regular-c", 1.667),
            Heavy = new Clip(BothWays, 1.625),
            HeavyBack = new Clip(Mirrored, 1.625),
            Slam = new Clip("two-handed-overhead-slam", 1.792),
            Leap = new Clip("jump-attack", 2.417),
            Pair = new Clip("dual-wield-combo", 2.208),
            Cross = new Clip("dual-wield-cross-slash", 1.625),
            Block = new Clip("sword-block", 1.208),
            BlockTwo = new Clip("weapon-block", 1.875),
            Recoil = new Clip("idle-shield-break", 1.042),
            Hurt = new Clip("hit-chest", 0.375),
            Dazed = new Clip("dizzy", 2.375),
            Kneel = new Clip("tired-kneeling", 0.75),
            Fall = new Clip("death-c", 2.5),
            Crumple = new Clip("death-d", 2.167),
            Climb = new Clip("climb-wall", 2.042),
            Cheer = new Clip("victory", 1.833);

        /// <summary>
        /// Where in his run somebody is. Phase goes from 0 to 1 while he covers one stride of two steps. A foot on the floor has to go back exactly
        /// as fast as he goes forward or it slides, so that part of the clip is played at the speed of the ground, and the time in the air takes what is left.
        /// </summary>
        public static double RunAt(double phase, double stride)
        {
            const double ground = 7.3; // metres a second the ball of his foot goes back in the clip while it is down
            double p = phase - Math.Floor(phase);
            bool left = p < 0.5;
            p = p * 2 % 1;
            double lands = left ? 0.045 : 0.505,
                leaves = left ? 0.172 : 0.605,
                next = left ? 0.505 : 0.792 + 0.045;
            double share = Math.Min(0.84, (leaves - lands) * ground / stride * 2),
                at = p < share ? Maths.Lerp(lands, leaves, p / share) : Maths.Lerp(leaves, next, (p - share) / (1 - share));
            return at % 0.792;
        }
    }
}
