using System;
using System.Collections.Generic;
using static RealmRun.Maths;

namespace RealmRun
{
    // How anyone with a weapon holds himself. A pose says where his hands and his blade go, and Puppet bends the arms to reach them.
    // He faces +Z in here, so his right hand is on the -X side. The hips are at 0.8 and the shoulders at 1.38.
    public sealed partial class Look
    {
        struct Pose
        {
            public Vec Hand, Blade, Edge;   // the right hand, which way the weapon points from it, and which way its edge faces
            public Vec Off, OffBlade;       // the left hand when it is not on the hilt, and the second blade if he has one
            public double Grip;             // 1: the left hand is on the hilt too
            public double Twist, Lean, Side, Sink, Nod; // the chest: turned to his left, forward, to his right. How far he sinks at the knees. The head: down
            public double Aimed;            // 1: the weapon points through a given spot instead

            public static Pose Mix(Pose a, Pose b, double k) => new Pose
            {
                Hand = Between(a.Hand, b.Hand, k), Blade = Turn(a.Blade, b.Blade, k), Edge = Between(a.Edge, b.Edge, k), Off = Between(a.Off, b.Off, k), OffBlade = Turn(a.OffBlade, b.OffBlade, k), Grip = Lerp(a.Grip, b.Grip, k),
                Twist = Lerp(a.Twist, b.Twist, k), Lean = Lerp(a.Lean, b.Lean, k), Side = Lerp(a.Side, b.Side, k), Sink = Lerp(a.Sink, b.Sink, k), Nod = Lerp(a.Nod, b.Nod, k), Aimed = Lerp(a.Aimed, b.Aimed, k),
            };
            static Vec Between(Vec a, Vec b, double k) => a + (b - a) * k;
            static Vec Turn(Vec a, Vec b, double k) // two that point away from each other pass over the top instead of through the hand
            {
                var v = Between(a, b, k); double apart = Vec.Dot(a, b); if (apart < 0) v += new Vec(0, 1, 0.3) * (-apart * k * (1 - k) * 2); return v;
            }

            public Pose Free(double x, double y, double z) { var p = this; p.Grip = 0; p.Off = new Vec(x, y, z); return p; } // left hand off the hilt
            public Pose Flip() // the same with left and right swapped, for whoever has a blade in each hand
            {
                var p = this; p.Hand = Across(Off); p.Off = Across(Hand); p.Blade = Across(OffBlade); p.OffBlade = Across(Blade); p.Edge = Across(Edge); p.Twist = -Twist; p.Side = -Side; return p;
            }
            static Vec Across(Vec v) => new Vec(-v.X, v.Y, v.Z);
        }

        static Pose Hold(double x, double y, double z, double bx, double by, double bz, double twist = 0, double lean = 0, double side = 0, double sink = 0, double nod = 0) => new Pose
        {
            Hand = new Vec(x, y, z), Blade = new Vec(bx, by, bz).Normal, Edge = new Vec(0, -0.5, 1), Off = new Vec(0.42, 1, 0.12), OffBlade = new Vec(-0.15, 0.75, 0.6).Normal, Grip = 1, Twist = twist, Lean = lean, Side = side, Sink = sink, Nod = nod,
        };

        // ---------- Swings: wound up, half way, where it lands, and where it ends up ----------
        static Pose[] Swing(double ex, double ey, double ez, params Pose[] keys) { for (int i = 0; i < keys.Length; i++) keys[i].Edge = new Vec(ex, ey, ez); return keys; }

        static readonly Pose[]
            fromRight = Swing(0.5, -0.8, 0.3, Hold(-0.36, 1.6, -0.04, -0.3, 0.72, -0.62, -0.7, -0.1, 0.1, 0.05), Hold(-0.2, 1.56, 0.4, -0.3, 0.8, 0.5, -0.25, 0.08, 0.04, 0.03), Hold(-0.02, 1.26, 0.56, 0.12, 0.08, 1, 0.2, 0.28, -0.04, 0.12), Hold(0.26, 0.94, 0.4, 0.78, -0.42, 0.46, 0.6, 0.36, -0.1, 0.16)),
            fromLeft = Swing(-1, -0.15, 0.3, Hold(0.24, 1.36, 0.2, 0.72, 0.5, -0.42, 0.75, -0.06, -0.1, 0.06), Hold(0.16, 1.34, 0.45, 0.72, 0.36, 0.55, 0.35, 0.08, -0.04, 0.05), Hold(-0.06, 1.26, 0.56, -0.12, 0.06, 1, -0.1, 0.24, 0, 0.1), Hold(-0.42, 1.18, 0.34, -0.84, 0.1, 0.5, -0.6, 0.22, 0.08, 0.1)),
            low = Swing(1, -0.1, 0.2, Hold(-0.5, 1, -0.06, -0.8, 0.1, -0.6, -0.85, 0.12, 0.12, 0.2), Hold(-0.3, 0.8, 0.4, -0.75, -0.25, 0.55, -0.4, 0.4, 0.06, 0.3), Hold(0, 0.74, 0.54, 0.05, -0.32, 0.94, 0.15, 0.5, 0, 0.32), Hold(0.36, 0.82, 0.34, 0.9, -0.15, 0.3, 0.7, 0.36, -0.1, 0.24)),
            high = Swing(1, 0, 0.2, Hold(-0.46, 1.46, -0.02, -0.76, 0.14, -0.6, -0.9, -0.06, 0.06, 0.06), Hold(-0.3, 1.5, 0.4, -0.78, 0.08, 0.6, -0.45, 0.06, 0, 0.04), Hold(0, 1.48, 0.56, 0.08, 0.03, 1, 0.15, 0.14, 0, 0.04), Hold(0.34, 1.42, 0.34, 0.94, 0, 0.25, 0.75, 0.12, -0.08, 0.06)),
            slam = Swing(0, -0.8, 0.5, Hold(-0.04, 1.86, 0.02, 0, 0.3, -0.95, 0, -0.26, 0, 0, -0.1), Hold(-0.04, 1.8, 0.36, 0, 0.9, 0.42, 0, 0, 0, 0), Hold(-0.03, 1.02, 0.56, 0, -0.3, 0.95, 0, 0.55, 0, 0.26, 0.1), Hold(-0.03, 0.96, 0.54, 0, -0.36, 0.93, 0, 0.58, 0, 0.3, 0.1)),
            rising = Swing(0, 0.8, 0.5, Hold(-0.3, 0.8, 0.12, -0.3, -0.62, -0.5, -0.5, 0.3, 0.05, 0.25), Hold(-0.12, 0.95, 0.5, -0.1, -0.3, 0.95, -0.1, 0.25, 0, 0.12), Hold(-0.02, 1.4, 0.52, 0, 0.6, 0.8, 0.1, -0.05), Hold(0, 1.84, 0.2, 0.1, 0.96, -0.2, 0.2, -0.25, 0, -0.06, -0.2));

        // One hand on the weapon: the other reaches out as he winds up and swings back as he cuts
        static Pose[] OneHand(Pose[] keys) => new[] { keys[0].Free(0.3, 1.32, 0.46), keys[1].Free(0.4, 1.2, 0.36), keys[2].Free(0.46, 1.04, 0.06), keys[3].Free(0.42, 1, -0.2) };
        // A blade in each hand: one cuts while the other stays up in front of him
        static Pose[] Pair(Pose[] keys) => Array.ConvertAll(keys, p => p.Free(0.32, 1.18, 0.34));
        static Pose[] Flip(Pose[] keys) => Array.ConvertAll(keys, p => p.Flip());

        static readonly Pose[] oneRight = OneHand(fromRight), oneLeft = OneHand(fromLeft), oneLow = OneHand(low), oneHigh = OneHand(high), oneSlam = OneHand(slam), oneRising = OneHand(rising),
            pairRight = Pair(fromRight), pairLeft = Flip(Pair(fromRight)), pairLow = Pair(low), pairHigh = Pair(high), pairSlam = Pair(slam);

        // Goes through the four keys in one smooth curve. at: 0 to 3
        static Pose Along(Pose[] k, double at)
        {
            at = Clamp(at, 0, 3); int i = Math.Min(2, (int)at); double t = at - i; Pose a = k[Math.Max(0, i - 1)], b = k[i], c = k[i + 1], d = k[Math.Min(3, i + 2)], p = Pose.Mix(b, c, t);
            p.Hand = Curve(a.Hand, b.Hand, c.Hand, d.Hand, t); p.Blade = Curve(a.Blade, b.Blade, c.Blade, d.Blade, t); p.Off = Curve(a.Off, b.Off, c.Off, d.Off, t); return p;
        }
        static Vec Curve(Vec a, Vec b, Vec c, Vec d, double t) => (b * 2 + (c - a) * t + (a * 2 - b * 5 + c * 4 - d) * (t * t) + (b * 3 - a - c * 3 + d) * (t * t * t)) * 0.5;
        static double Smooth(double k) { k = Clamp(k, 0, 1); return k * k * (3 - 2 * k); }

        // ---------- From a pose to a figure ----------
        struct Arm { public Part Part; public double Length; public bool Two, Pair; public Arm(Part part, double length, bool two = false, bool pair = false) { Part = part; Length = length; Two = two; Pair = pair; } } // Two: both hands on it. Pair: one in each

        Vec tipAt, pointed; // the point of the weapon of whoever was posed last, in the hall, and which way it points from his own side

        void Strike(Figure f, Arm w, Pose p, Vec through = default) // through: the spot in the hall it has to pass, if the pose is aimed
        {
            var m = f.Away ? f.Body * Mat.Of(0, 0, 0, 0, Math.PI, 0, 1, 1, 1) : f.Body; Vec At(Vec v) => m.Apply(v.X, v.Y, v.Z); // poses face +Z and the hero looks down the hall
            f.Twist = f.Away ? p.Twist : -p.Twist; f.Bow = p.Lean * 0.75; f.Side = p.Side; f.Nod = p.Nod; pointed = p.Blade.Normal; if (p.Aimed > 0.01) pointed = (pointed * (1 - p.Aimed) + (m.Undo(through) - p.Hand).Normal * p.Aimed).Normal;
            f.HandRight = At(p.Hand); f.HandLeft = At(p.Off); f.AimRight = Turned(m, pointed); f.EdgeRight = Turned(m, p.Edge.Normal); f.Right = w.Part; f.Left = Part.None; f.AimLeft = default; f.Grip = w.Two ? p.Grip : 0; f.Through = through; f.Aimed = p.Aimed;
            if (w.Pair) { f.Left = w.Part; f.AimLeft = Turned(m, p.OffBlade.Normal); f.EdgeLeft = Turned(m, new Vec(-p.Edge.X, p.Edge.Y, p.Edge.Z).Normal); }
            var tip = p.Hand + pointed * w.Length; tipAt = At(tip);
        }

        // What someone's arms are doing. Every change starts from wherever the hands are now, so nothing snaps
        enum Act { None, Guard, Wait, Wind, Strike, Follow, Clash, Stagger, Open, Block, Hurt, Broken, Carry, Air, Duck }

        class Moves
        {
            public Act Act; public Pose Now, From; public double Since; readonly Pose[] keys = new Pose[4]; public Pose[] Swing; public double At; // At: how far along the swing, 0 to 3
            public void Start(Act act) { if (Act == Act.None) Since = 99; else Since = 0; Act = act; From = Now; }
            public void Become(Pose to, double time, double dt) { Since += dt; Now = Since >= time ? to : Pose.Mix(From, to, Smooth(Since / time)); }
            public void Cut(Pose[] swing) { Swing = swing; At = 0; Array.Copy(swing, keys, 4); keys[0] = Now; } // from here, wherever here is
            public void Settle(Vec blade) { Now.Blade = blade; Now.Aimed = 0; } // carry on from where it was aimed
            public void GoTo(double at) { At = at; Now = Along(keys, at); }
        }
    }
}
