using System;
using System.Collections.Generic;
using static RealmRun.Maths;

namespace RealmRun
{
    public enum Role { Hero, Grunt, Shieldman, Lancer, Climber, Blade, Twin, Brute, King }
    public enum Part
    {
        None, Sword, Hammer, Hook, Saber, Lance, Greatsword, TwinBlade, Cleaver, KingSword, Shield, Chain, // held
        Wall, Pillar, Cornice, Skirting, Torch, Flame, Statue, Beast, Banner, Crystals, Archway, Lip, Portal, // the hall
        Barrier, Beam, Post, MonolithFace, Saw, Track, // in the way
        Ground, Dressed, Void, // plain blocks of stone, cut to size. Their pattern follows the hall, so it never stretches
        Slash, Wave, Glint, Burst, Ring, Reticle, Sigil, Strip, Alert, Bar, Puff, Gem, Veil // light: flat pictures the shader draws
    }

    /// <summary>A model in a spot, placed the way a box is. Glow means something else for each: how full a Bar is, how far a Slash has come, how bright a Wave burns.</summary>
    public struct Placed { public Part Part; public Mat Place; public int Color; public double Glow; }

    /// <summary>
    /// How somebody stands this frame: where his feet and hands are and how his body is held, in the hall's own space. Whoever draws
    /// him bends the skeleton to fit. Everything here follows the footwork and the blows in Hero.cs and Foes.cs.
    /// </summary>
    public sealed class Figure
    {
        public object Who; public Role Role; public double Size = 1;
        public Mat Body;                            // his middle, standing on y = 0. It looks down the hall if Away, else towards you
        public bool Away;
        public Vec FootLeft, FootRight, Face;       // soles, and which way the knees go
        public Vec HandLeft, HandRight;             // where he grips
        public Vec AimLeft, AimRight;               // which way the thing in that hand points. Zero is an easy hand
        public Part Left, Right;                    // what is in it
        public double Twist, Bow, Floor = -99;      // turn of the chest, how far it bows, and how high the floor under him is
        public double Long = 1;                     // stretches what he holds
        public Vec EdgeLeft, EdgeRight;             // which way the edge of each blade faces. Zero lets it lead as the blade moves
        public double Grip, Side, Nod;              // Grip: 1 puts his left hand on the hilt of what is in his right. Side: how far the chest tips to his right. Nod: head down
        public Vec Through; public double Aimed;    // 1: his right blade points through this spot, wherever his hand ends up
        public bool TrailLeft, TrailRight; public int Trail; public double Beat; // whether each blade leaves a streak, its colour, and the seconds it ages this frame
        public int Tint; public double Tinted, Heat, Gone; // a colour over all of him, how red his weapon glows, and how far he has crumbled away
    }

    public sealed partial class Look
    {
        /// <summary>Everybody in sight this frame.</summary>
        public readonly List<Figure> Cast = new List<Figure>();
        readonly List<Figure> spare = new List<Figure>(); int used;

        Figure Enter(object who, Role role, Mat body, double size = 1)
        {
            if (used == spare.Count) spare.Add(new Figure());
            var f = spare[used++]; f.Who = who; f.Role = role; f.Body = body; f.Size = size; f.Away = role == Role.Hero; f.Face = new Vec(0, 0, f.Away ? -1 : 1); f.AimLeft = f.AimRight = default; f.Left = f.Right = Part.None;
            f.Twist = f.Bow = f.Tinted = f.Heat = f.Gone = f.Grip = f.Side = f.Nod = f.Aimed = 0; f.EdgeLeft = f.EdgeRight = default; f.TrailLeft = f.TrailRight = false; f.Trail = Palette.Steel; f.Beat = tick; f.Floor = -99; f.Long = 1; Cast.Add(f); return f;
        }

        static Vec Turned(Mat m, Vec v) { var o = m.Apply(0, 0, 0); return (m.Apply(v.X, v.Y, v.Z) - o).Normal; }

        // ---------- Those who fall: thrown back, then they crumble into light ----------
        sealed class Fallen { public Figure Was; public double X, Y, D, Vx, Vy, Vd, R, Vr, T, All; public Vec Middle; }
        readonly List<Fallen> fallen = new List<Fallen>();

        // Whoever stood there a moment ago goes down
        void Fell(double x, double d, double vx, double vy, double vd, double time)
        {
            Figure was = null; double near = 1.6; foreach (var f in Cast) { if (f.Away || f.Gone > 0) continue; var at = f.Body.Apply(0, 0.8, 0); double n = Hypot(at.X - x, at.Z + d); if (n < near) { near = n; was = f; } }
            if (was == null) return;
            var copy = new Figure { Who = new object(), Role = was.Role, Size = was.Size, Body = was.Body, Face = was.Face, FootLeft = was.FootLeft, FootRight = was.FootRight, HandLeft = was.HandLeft, HandRight = was.HandRight, AimLeft = was.AimLeft, AimRight = was.AimRight, Left = was.Left, Right = was.Right, Twist = was.Twist, Bow = was.Bow, Side = was.Side, Nod = was.Nod, Grip = was.Grip, EdgeLeft = was.EdgeLeft, EdgeRight = was.EdgeRight, Long = was.Long, Tint = was.Tint, Tinted = was.Tinted * 0.4 };
            fallen.Add(new Fallen { Was = copy, Vx = vx, Vy = vy, Vd = vd, Vr = 3.4, T = time, All = time, Middle = was.Body.Apply(0, 1, 0) });
        }

        void DrawCrumbling(double dt)
        {
            fallen.RemoveAll(f => (f.T -= dt) <= 0);
            foreach (var f in fallen)
            {
                f.Vy -= 16 * dt; f.X += f.Vx * dt; f.Y = Math.Max(0.35 - f.Middle.Y, f.Y + f.Vy * dt); f.D += f.Vd * dt; f.R = Math.Min(1.45, f.R + f.Vr * dt); double gone = Clamp(1.25 - f.T / f.All * 1.25, 0, 1);
                var turn = Mat.Of(f.Middle.X + f.X, f.Middle.Y + f.Y, f.Middle.Z - f.D, -f.R, 0, 0, 1, 1, 1) * Mat.Of(-f.Middle.X, -f.Middle.Y, -f.Middle.Z, 0, 0, 0, 1, 1, 1);
                Vec At(Vec v) => turn.Apply(v.X, v.Y, v.Z); var w = f.Was; var p = Enter(w.Who, w.Role, turn * w.Body, w.Size);
                p.FootLeft = At(w.FootLeft); p.FootRight = At(w.FootRight); p.HandLeft = At(w.HandLeft); p.HandRight = At(w.HandRight); p.Face = Turned(turn, w.Face); if (w.Left != Part.None) p.AimLeft = Turned(turn, w.AimLeft); if (w.Right != Part.None) p.AimRight = Turned(turn, w.AimRight);
                p.EdgeLeft = Turned(turn, w.EdgeLeft); p.EdgeRight = Turned(turn, w.EdgeRight); p.Grip = w.Grip; p.Side = w.Side; p.Nod = w.Nod; p.Left = w.Left; p.Right = w.Right; p.Twist = w.Twist; p.Long = w.Long; p.Bow = w.Bow - f.R * 0.25; p.Tint = w.Tint; p.Tinted = w.Tinted; p.Gone = gone;
            }
        }

        // ---------- How those met on the run hold themselves. The base is where they stand ----------
        Figure Stand(object who, Role role, double legs, double lift = 0)
        {
            var m = Pen.Base; var f = Enter(who, role, m); f.Face = Turned(m, new Vec(0, 0, 1));
            f.FootLeft = m.Apply(0.18, Math.Max(0, lift), 0.12 + legs * 0.4); f.FootRight = m.Apply(-0.18, Math.Max(0, -lift), -0.12 - legs * 0.4); return f;
        }

        void Hold(Figure f, bool left, Vec hand, Vec aim, Part part) // all in his own space: +X is his left
        {
            var m = f.Body; hand = m.Apply(hand.X, hand.Y, hand.Z); aim = part == Part.None ? default : Turned(m, aim);
            if (left) { f.HandLeft = hand; f.AimLeft = aim; f.Left = part; } else { f.HandRight = hand; f.AimRight = aim; f.Right = part; }
        }

        void Guard(Run s, Item i) // an ordinary one. He raises his blade as you come
        {
            var p = Pose.Mix(readyOne, oneRight[0], Smooth(1.6 - (i.D - s.D) / 9)); p.Hand.Y += Math.Sin(s.Time * 3 + i.D) * 0.02; Pen.Base *= Mat.Of(0, -p.Sink, 0, 0, 0, 0, 1, 1, 1); var f = Stand(i, Role.Grunt, 0); f.Floor = i.Y;
            f.FootLeft.Y = f.FootRight.Y = i.Y; Strike(f, arms[0], p);
        }

        void Crawler(Run s, Item i) // clings to the wall on all fours
        {
            double b = Tuning.Lively && i.Alert ? Math.Sin(s.Time * 13 + i.Nerve * 9) * 0.2 : Math.Sin(s.Time * 5 + i.D) * 0.05; var f = Stand(i, Role.Climber, b); // he scrambles once he has seen you
            f.Bow = 0.5;
            Hold(f, false, new Vec(-0.62, 0.12, 0.50 + b), default, Part.None); Hold(f, true, new Vec(0.62, 0.12, 0.62 - b), default, Part.None);
        }

        void Warden(Item i) // behind his shield
        {
            var f = Stand(i, Role.Shieldman, 0.1); f.Floor = i.Y; f.Bow = 0.12;
            Hold(f, true, new Vec(0.18, 1.05, 0.34), default, Part.None); Hold(f, false, new Vec(-0.50, 1.34, -0.02), new Vec(-0.10, 0.95, 0.25), Part.Cleaver);
            Pen.Put(Part.Shield, 0, 0.92, 0.46);
        }

        void Lancer(Run s, Item i)
        {
            double run = i.Charge == 2 ? s.Time * 26 : 0, b = i.Charge == 2 ? Math.Cos(run) * 0.04 : Math.Sin(s.Time * 3) * 0.015; var f = Stand(i, Role.Lancer, i.Charge == 2 ? Math.Sin(run) : 0.15, i.Charge == 2 ? Math.Cos(run) * 0.25 : 0);
            f.Floor = i.Y; f.Twist = -0.5; f.Bow = i.Charge > 0 ? 0.28 : 0.1; if (i.Charge > 0) f.Heat = i.Charge == 2 ? 1 : 0.6;
            Hold(f, true, new Vec(0.41, 1.05 + b, 0), new Vec(0, 0, 1), Part.Lance); Hold(f, false, new Vec(0.16, 1.04 + b, 0.36), default, Part.None);
        }
    }
}
