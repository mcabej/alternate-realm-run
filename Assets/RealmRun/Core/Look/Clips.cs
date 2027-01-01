using System;

namespace RealmRun
{
    /// <summary>A recorded movement. Each is a take in Resources/Moves/Moves.fbx, made from the file with the same name in Art/Moves.</summary>
    public enum Clip
    {
        None,
        Run, Jog, Back, StrafeLeft, StrafeRight, PoleRun, SlideIn, JumpUp, JumpHang, JumpDown, DodgeLeft, DodgeRight, // getting about
        Ready, AtEase, ReadyTwo, ReadyPole, ReadyShield, Folded, // standing
        Slash, Overhead, Rising, Sweep, Spin, Heavy, HeavyBack, Slam, Leap, Pair, Cross, // cutting. HeavyBack is Heavy in a mirror
        Block, BlockTwo, Recoil, Hurt, Dazed, Kneel, Fall, Crumple, Climb, Cheer,
    }

    /// <summary>What the game has to know about the clips. How they were measured, and what makes a good one, is in docs/ANIMATION.md.</summary>
    public static class Clips
    {
        static readonly (string file, double length)[] all =
        {
            (null, 1),
            ("sprint", 0.792), ("jog", 1.167), ("walk-backwards", 0.958), ("strafe-left", 0.958), ("strafe-right", 0.958), ("polearm-run", 0.792), ("slide-start", 0.792), ("ninjajump-start", 0.958), ("ninjajump-idle", 1.958), ("jump-running", 1.208), ("dodge-left", 1), ("dodge-right", 1),
            ("idle-sword", 2.042), ("one-hand-weapon-idle", 2.583), ("two-handed-overhead-slam", 1.792), ("polearm-idle", 2.583), ("idle-shield", 2.458), ("idle-foldarms", 2.458),
            ("one-hand-slash-combo", 1.75), ("sword-attack", 1.875), ("sword-regular-a", 0.417), ("sword-regular-b", 0.542), ("sword-regular-c", 1.667), ("two-handed-horizontal-swing", 1.625), ("two-handed-horizontal-swing mirrored", 1.625), ("two-handed-overhead-slam", 1.792), ("jump-attack", 2.417), ("dual-wield-combo", 2.208), ("dual-wield-cross-slash", 1.625),
            ("sword-block", 1.208), ("weapon-block", 1.875), ("idle-shield-break", 1.042), ("hit-chest", 0.375), ("dizzy", 2.375), ("tired-kneeling", 0.75), ("death-c", 2.5), ("death-d", 2.167), ("climb-wall", 2.042), ("victory", 1.833),
        };

        public static string FileOf(Clip c) => all[(int)c].file;
        public static double LengthOf(Clip c) => all[(int)c].length;

        /// <summary>
        /// Where in his run somebody is. Phase goes from 0 to 1 while he covers one stride of two steps. A foot on the floor has to go back exactly
        /// as fast as he goes forward or it slides, so that part of the clip is played at the speed of the ground, and the time in the air takes what is left.
        /// </summary>
        public static double RunAt(double phase, double stride)
        {
            const double ground = 7.3; // metres a second the ball of his foot goes back in the clip while it is down
            double p = phase - Math.Floor(phase); bool left = p < 0.5; p = p * 2 % 1; double lands = left ? 0.045 : 0.505, leaves = left ? 0.172 : 0.605, next = left ? 0.505 : 0.792 + 0.045;
            double share = Math.Min(0.84, (leaves - lands) * ground / stride * 2), at = p < share ? Maths.Lerp(lands, leaves, p / share) : Maths.Lerp(leaves, next, (p - share) / (1 - share)); return at % 0.792;
        }
    }

    public sealed partial class Look
    {
        /// <summary>A cut in a clip, in seconds: where it starts, where he is wound up, where it lands and where the blade has stopped.</summary>
        sealed class Swing
        {
            public readonly Clip Clip; public readonly double Starts, Wound, Lands, Ends; public readonly int From; // From: 1 his right, -1 his left
            public bool Two; public Vec Point; // both hands on it, and where the point of it is when he is wound up: to his right, up and ahead
            public Swing(Clip clip, int from, double starts, double wound, double lands, double ends) { Clip = clip; From = from; Starts = starts; Wound = wound; Lands = lands; Ends = ends; }

            /// <summary>at: 0 at the start, 1 wound up, 2 when it lands, 3 when the blade has stopped, and after that seconds.</summary>
            public double Time(double at) => at < 1 ? Maths.Lerp(Starts, Wound, Math.Max(0, at)) : at < 2 ? Maths.Lerp(Wound, Lands, at - 1) : at < 3 ? Maths.Lerp(Lands, Ends, at - 2) : Math.Min(Clips.LengthOf(Clip), Ends + at - 3);
        }

        static readonly Swing
            slashRight = new Swing(Clip.Slash, 1, 0, 0.29, 0.42, 0.54) { Point = new Vec(0.91, 2.11, 0.1) }, slashLeft = new Swing(Clip.Slash, -1, 0.62, 0.86, 1.04, 1.12) { Point = new Vec(-0.25, 1.86, -0.43) },
            overhead = new Swing(Clip.Overhead, 1, 0, 0.42, 0.54, 0.65) { Point = new Vec(0.12, 2.39, -0.23) }, rising = new Swing(Clip.Rising, 1, 0, 0.17, 0.25, 0.33) { Point = new Vec(0.58, 0.85, -1.03) },
            sweep = new Swing(Clip.Sweep, -1, 0, 0.17, 0.25, 0.33) { Point = new Vec(0.44, 1.04, -0.35) }, spin = new Swing(Clip.Spin, 1, 0.1, 0.52, 0.67, 0.79) { Point = new Vec(-0.8, 1.48, 0.4) },
            heavy = new Swing(Clip.Heavy, 1, 0, 0.38, 0.60, 0.71) { Two = true, Point = new Vec(0.58, 1.87, -0.8) }, heavyBack = new Swing(Clip.HeavyBack, -1, 0, 0.38, 0.60, 0.71) { Two = true, Point = new Vec(-0.58, 1.87, -0.8) },
            slam = new Swing(Clip.Slam, 1, 0, 0.50, 0.74, 0.83) { Two = true, Point = new Vec(0.06, 2.56, -0.6) }, leap = new Swing(Clip.Leap, 1, 0.3, 0.96, 1.25, 1.33) { Point = new Vec(-0.32, 2.3, -1.04) }, pounce = new Swing(Clip.Leap, 1, 0.1, 0.46, 1.25, 1.33) { Point = new Vec(-0.32, 2.3, -1.04) }, // leap starts in the air, pounce on his feet
            pairRight = new Swing(Clip.Pair, 1, 0, 0.23, 0.38, 0.46) { Point = new Vec(0.1, 2.25, -0.1) }, pairLeft = new Swing(Clip.Pair, -1, 0.42, 0.50, 0.67, 0.75) { Point = new Vec(0.13, 1.9, -0.19) }, pairThrust = new Swing(Clip.Pair, 1, 0.8, 1.10, 1.23, 1.30) { Point = new Vec(0.3, 1.05, 0.81) },
            cross = new Swing(Clip.Cross, 1, 0, 0.33, 0.47, 0.58) { Point = new Vec(0.16, 1.8, -1.05) };
        static readonly Swing[] cutLeftward = { slashRight, overhead }, cutRightward = { sweep, slashLeft }; // his cuts to either side, taking turns. They have to stand below the swings, or they are filled before those are
    }
}
