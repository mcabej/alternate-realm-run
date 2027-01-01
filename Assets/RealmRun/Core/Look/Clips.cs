using System;

namespace RealmRun
{
    /// <summary>A recorded movement. Each is a take in Resources/Moves/Moves.fbx, made from the file with the same name in Art/Moves.</summary>
    public enum Clip
    {
        None,
        Run,
        Jog,
        Back,
        StrafeLeft,
        StrafeRight,
        PoleRun,
        SlideIn,
        SlideOut,
        JumpUp,
        JumpHang,
        JumpDown,
        DodgeLeft,
        DodgeRight, // getting about
        Ready,
        AtEase,
        ReadyTwo,
        ReadyPole,
        ReadyShield,
        Folded, // standing
        Slash,
        Overhead,
        Rising,
        Sweep,
        Spin,
        Slam,
        Leap,
        Pair,
        Cross, // cutting.
        Block,
        BlockTwo,
        Recoil,
        Hurt,
        Dazed,
        Kneel,
        Fall,
        Crumple,
        Climb,
        Cheer,
        Chudan,
        Hasso,
        SwordRun,
        KesaLeft,
        KesaRight,
        LowLeft,
        LevelRight,
        Kiri,
        Kiriage, // a swordsman with both hands on the hilt, recorded: see Art/capture.py. Chudan: the point at their throat. Hasso: the blade up by his right shoulder
    }

    /// <summary>What the game has to know about the clips. How they were measured, and what makes a good one, is in docs/ANIMATION.md.</summary>
    public static class Clips
    {
        static readonly (string file, double length)[] all =
        {
            (null, 1),
            ("sprint", 0.792),
            ("jog", 1.167),
            ("walk-backwards", 0.958),
            ("strafe-left", 0.958),
            ("strafe-right", 0.958),
            ("polearm-run", 0.792),
            ("slide-start", 0.792),
            ("slide-exit", 0.5),
            ("ninjajump-start", 0.958),
            ("ninjajump-idle", 1.958),
            ("jump-running", 1.208),
            ("dodge-left", 1),
            ("dodge-right", 1),
            ("idle-sword", 2.042),
            ("one-hand-weapon-idle", 2.583),
            ("two-handed-overhead-slam", 1.792),
            ("polearm-idle", 2.583),
            ("idle-shield", 2.458),
            ("idle-foldarms", 2.458),
            ("one-hand-slash-combo", 1.75),
            ("sword-attack", 1.875),
            ("sword-regular-a", 0.375),
            (
                "sword-regular-b",
                0.5
            ) /* each without its last frame, which snaps to another pose */
            ,
            ("sword-regular-c", 1.667),
            ("two-handed-overhead-slam", 1.792),
            ("jump-attack", 2.417),
            ("dual-wield-combo", 2.208),
            ("dual-wield-cross-slash", 1.625),
            ("sword-block", 1.208),
            ("weapon-block", 1.875),
            ("idle-shield-break", 1.042),
            ("hit-chest", 0.375),
            ("dizzy", 2.375),
            ("tired-kneeling", 0.75),
            ("death-c", 2.5),
            ("death-d", 2.167),
            ("climb-wall", 2.042),
            ("victory", 1.833),
            ("katana-chudan", 2.5),
            ("katana-hasso", 2.5),
            ("katana-run", 0.792),
            ("katana-kesa-left", 1.208),
            ("katana-kesa-right", 1.042),
            ("katana-low-left", 1.333),
            ("katana-level-right", 1.208),
            ("katana-down", 1.333),
            ("katana-rising", 1.208),
        };

        public static string FileOf(Clip c) => all[(int)c].file;

        public static double LengthOf(Clip c) => all[(int)c].length;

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
