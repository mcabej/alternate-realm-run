namespace RealmRun
{
    /// <summary>Every cut: its clip, and when it winds up, lands and stops.</summary>
    static class Swings
    {
        public static readonly Swing SlashRight = new Swing(Clips.Slash, 1, 0, 0.29, 0.42, 0.54) { Point = new Vec(0.91, 2.11, 0.1) },
            SlashLeft = new Swing(Clips.Slash, -1, 0.62, 0.86, 1.04, 1.12) { Point = new Vec(-0.25, 1.86, -0.43) },
            Overhead = new Swing(Clips.Overhead, 1, 0, 0.42, 0.54, 0.65) { Point = new Vec(0.12, 2.39, -0.23) },
            Rising = new Swing(Clips.Rising, 1, 0, 0.17, 0.25, 0.33) { Point = new Vec(0.58, 0.85, -1.03) },
            Sweep = new Swing(Clips.Sweep, -1, 0, 0.17, 0.25, 0.33) { Point = new Vec(0.44, 1.04, -0.35) },
            Spin = new Swing(Clips.Spin, 1, 0.1, 0.52, 0.67, 0.79) { Point = new Vec(-0.8, 1.48, 0.4) },
            Slam = new Swing(Clips.Slam, 1, 0, 0.50, 0.74, 0.83) { Two = true, Point = new Vec(0.06, 2.56, -0.6) },
            Leap = new Swing(Clips.Leap, 1, 0.3, 0.96, 1.25, 1.33) { Point = new Vec(-0.32, 2.3, -1.04) },
            Pounce = new Swing(Clips.Leap, 1, 0.1, 0.46, 1.25, 1.33) { Springs = true, Point = new Vec(-0.32, 2.3, -1.04) }, // Leap starts in the air, Pounce on his feet
            PairRight = new Swing(Clips.Pair, 1, 0, 0.23, 0.38, 0.46) { Point = new Vec(0.1, 2.25, -0.1) },
            PairLeft = new Swing(Clips.Pair, -1, 0.42, 0.50, 0.67, 0.75) { Point = new Vec(0.13, 1.9, -0.19) },
            PairThrust = new Swing(Clips.Pair, 1, 0.8, 1.10, 1.23, 1.30) { Point = new Vec(0.3, 1.05, 0.81) },
            KesaLeft = new Swing(Clips.KesaLeft, 1, 0, 0.19, 0.56, 0.75) { Two = true, Point = new Vec(0.80, 2.23, -0.43) },
            KesaRight = new Swing(Clips.KesaRight, -1, 0, 0.02, 0.23, 0.45) { Two = true, Point = new Vec(-0.34, 2.05, -0.74) }, // down through the shoulder, to his left and to his right
            LowLeft = new Swing(Clips.LowLeft, 1, 0, 0.30, 0.66, 0.80) { Two = true, Point = new Vec(1.43, 1.11, -0.24) },
            LevelRight = new Swing(Clips.LevelRight, -1, 0, 0.15, 0.45, 0.62) { Two = true, Point = new Vec(-1.32, 0.89, 0.02) },
            Kiri = new Swing(Clips.Kiri, 1, 0, 0.25, 0.62, 0.79) { Two = true, Point = new Vec(0.06, 2.47, -0.32) },
            Kiriage = new Swing(Clips.Kiriage, 1, 0.1, 0.45, 0.76, 0.92) { Two = true, Point = new Vec(0.84, 0.10, 0.30) },
            Cross = new Swing(Clips.Cross, 1, 0, 0.33, 0.47, 0.58) { Point = new Vec(0.16, 1.8, -1.05) };
    }
}
