using System;

namespace RealmRun
{
    /// <summary>
    /// Every movement of a person, each a take in Resources/Moves/Moves.fbx made from the file with the same name in Art/Moves. How they were
    /// measured, and what makes a good one, is in docs/ANIMATION.md.
    /// </summary>
    public static class Clips
    {
        public static readonly Clip Run = new Clip("sprint", 0.792),
            Jog = new Clip("jog", 1.167),
            Back = new Clip("walk-backwards", 0.958),
            StrafeLeft = new Clip("strafe-left", 0.958),
            StrafeRight = new Clip("strafe-right", 0.958),
            PoleRun = new Clip("polearm-run", 0.792),
            SlideIn = new Clip("slide-start", 0.792),
            SlideOut = new Clip("slide-exit", 0.5),
            JumpUp = new Clip("ninjajump-start", 0.958),
            JumpHang = new Clip("ninjajump-idle", 1.958),
            JumpDown = new Clip("jump-running", 1.208),
            DodgeLeft = new Clip("dodge-left", 1),
            DodgeRight = new Clip("dodge-right", 1),
            Ready = new Clip("idle-shield", 2.458),
            ReadyTwo = new Clip("two-handed-overhead-slam", 1.792),
            ReadyPole = new Clip("polearm-idle", 2.583),
            HandOnHip = new Clip("idle-listening", 1.625),
            Slash = new Clip("one-hand-slash-combo", 1.75),
            Overhead = new Clip("sword-attack", 1.875),
            Spin = new Clip("sword-regular-c", 1.667),
            Slam = new Clip("two-handed-overhead-slam", 1.792),
            Leap = new Clip("jump-attack", 2.417),
            Pair = new Clip("dual-wield-combo", 2.208),
            Cross = new Clip("dual-wield-cross-slash", 1.625),
            Block = new Clip("sword-block", 1.208),
            Recoil = new Clip("idle-shield-break", 1.042),
            Hurt = new Clip("hit-chest", 0.375),
            Dazed = new Clip("dizzy", 2.375),
            Kneel = new Clip("tired-kneeling", 0.75),
            Fall = new Clip("death-c", 2.5),
            Crumple = new Clip("death-d", 2.167),
            Climb = new Clip("climb-wall", 2.042),
            Cheer = new Clip("victory", 1.833);

        // These two without their last frame, which snaps to another pose
        public static readonly Clip Rising = new Clip("sword-regular-a", 0.375, spare: 0.042),
            Sweep = new Clip("sword-regular-b", 0.5, spare: 0.042);

        // A swordsman with both hands on the hilt, recorded: see Art/capture.py. Chudan: the point at their throat. Hasso: the blade up by his right shoulder
        public static readonly Clip Chudan = new Clip("katana-chudan", 2.5),
            Hasso = new Clip("katana-hasso", 2.5),
            SwordRun = new Clip("katana-run", 0.792),
            KesaLeft = new Clip("katana-kesa-left", 1.208),
            KesaRight = new Clip("katana-kesa-right", 1.042),
            LowLeft = new Clip("katana-low-left", 1.333),
            LevelRight = new Clip("katana-level-right", 1.208),
            Kiri = new Clip("katana-down", 1.333),
            Kiriage = new Clip("katana-rising", 1.208);

        // People who were recorded while they waited, with their weight on one leg: see Art/waits.py. AtEase: a hand on his hip. Shouldered: a fist in front of his chest, for what lies over his shoulder
        public static readonly Clip AtEase = new Clip("at-ease", 4),
            Shouldered = new Clip("shouldered", 3.5);

        static readonly (double lands, double leaves) leftDown = (0.045, 0.172),
            rightDown = (0.505, 0.605); // when the ball of each foot is on the floor in the run

        /// <summary>Whether a foot can be down at this moment of the run. Near the floor is not enough: with his hips low after a landing, the other foot brushes past it on its way to the front.</summary>
        public static bool RunsOn(bool left, double at)
        {
            var (lands, leaves) = left ? leftDown : rightDown;
            return at > lands - 0.02 && at < leaves + 0.03;
        }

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
            var (lands, leaves) = left ? leftDown : rightDown;
            double next = left ? rightDown.lands : 0.792 + leftDown.lands;
            double share = Math.Min(0.84, (leaves - lands) * ground / stride * 2),
                at = p < share ? Maths.Lerp(lands, leaves, p / share) : Maths.Lerp(leaves, next, (p - share) / (1 - share));
            return at % 0.792;
        }
    }
}
