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
    /// What somebody is doing this frame, in the hall's own space: where he is, which clip he plays and how far he is in it. The rules decide
    /// that, so a blow always lands on the frame they say it does. Puppet does the rest: it bends the skeleton, eases from one clip to the next,
    /// keeps his feet on the floor and puts his hands where they have to be.
    /// </summary>
    public sealed class Figure
    {
        public object Who; public Role Role; public double Size = 1;
        public Mat Body;                            // the spot he stands on. It looks down the hall if Away, else towards you
        public bool Away;
        public Clip Move, Arms; public double At, ArmsAt; // what all of him does and, if there is any, what his upper half does instead. Seconds into the clip
        public int Cue; public double Ease = 0.15;  // a new Cue, or another clip, starts from however he stood and takes this many seconds to get there
        public bool Planted, Aloft; public double Floor = -99, Rise, Sink; // Planted: a foot on the floor stays where it is. Aloft: he is in the air or on a wall, so his feet have nothing to do with the floor. Floor: how high it is under him, and Rise: how much higher it gets with every metre down the hall. Sink: how far his hips drop
        public double Twist, Bow, Side, Nod, Gaze;  // on top of the clip: the chest turned to his left, forward and to his right, the head down, and how much he keeps looking ahead
        public Part Left, Right; public bool Lefty; // what is in each hand. Lefty: the clip is a mirror, so his left hand leads on a weapon for two
        public double Grip;                         // 1: both hands are on it
        public Vec HandLeft, HandRight, AimLeft, AimRight, EdgeRight; public double HoldLeft, HoldRight; // EdgeRight: which way the knuckles of his right hand face, and with them the edge of what it holds. Nothing: however the clip has it. Hold: 1 takes a hand out of the clip and puts it in this spot, with what it holds pointing that way
        public bool Near;                           // that spot for his right hand is measured from his chest instead of from the floor he stands on, so it dips and leans along with him
        public bool Stuck;                          // that spot stays where it is while he goes past, so his hand follows it at once
        public double Rest;                         // 1: what is in his right hand lies on that shoulder, and goes wherever the shoulder goes
        public Vec Through; public double Aimed; public bool Other; // 1: his blade passes through this spot, wherever the clip has it. Other: the one in his left hand
        public double Long = 1;                     // stretches what he holds
        public bool TrailLeft, TrailRight; public int Trail; public double Beat; // whether each blade leaves a streak, its colour, and the seconds that pass for him this frame
        public int Tint; public double Tinted, Heat, Gone; // a colour over all of him, how red his weapon glows, and how far he has crumbled away
        public bool Hidden;                         // he is there, but not to be seen this frame
    }

    public sealed partial class Look
    {
        /// <summary>Everybody in sight this frame.</summary>
        public readonly List<Figure> Cast = new List<Figure>();
        readonly List<Figure> spare = new List<Figure>(); int used;

        Figure Enter(object who, Role role, Mat body, double size = 1)
        {
            if (used == spare.Count) spare.Add(new Figure());
            var f = spare[used++]; f.Who = who; f.Role = role; f.Body = body; f.Size = size; f.Away = role == Role.Hero; f.AimLeft = f.AimRight = default; f.Left = f.Right = Part.None; f.Move = f.Arms = Clip.None; f.At = f.ArmsAt = 0; f.Cue = 0; f.Ease = 0.15;
            f.Twist = f.Bow = f.Tinted = f.Heat = f.Gone = f.Grip = f.Side = f.Nod = f.Gaze = f.Sink = f.Rise = f.Aimed = f.HoldLeft = f.HoldRight = f.Rest = 0; f.EdgeRight = default; f.Near = f.Stuck = false; f.Lefty = f.Planted = f.Aloft = f.Hidden = f.Other = f.TrailLeft = f.TrailRight = false; f.Trail = Palette.Steel; f.Beat = tick; f.Floor = -99; f.Long = 1; Cast.Add(f); return f;
        }

        static void Play(Figure f, Clip clip, double at, double ease) { f.Move = clip; f.At = Clamp(at, 0, Clips.LengthOf(clip)); f.Ease = ease; }
        static void Loop(Figure f, Clip clip, double time, double ease) => Play(f, clip, time % Clips.LengthOf(clip), ease);

        static Vec Turned(Mat m, Vec v) { var o = m.Apply(0, 0, 0); return (m.Apply(v.X, v.Y, v.Z) - o).Normal; }

        // ---------- Those who fall: thrown on their backs, then they crumble into light ----------
        sealed class Fallen { public Figure Was; public double X, Y, D, Vx, Vy, Vd, T, All; }
        readonly List<Fallen> fallen = new List<Fallen>();

        // Whoever stood there a moment ago goes down
        void Fell(double x, double d, double vx, double vy, double vd, double time)
        {
            Figure was = null; double near = 1.6; foreach (var f in Cast) { if (f.Away || f.Gone > 0) continue; var at = f.Body.Apply(0, 0.8, 0); double n = Hypot(at.X - x, at.Z + d); if (n < near) { near = n; was = f; } }
            if (was == null) return;
            var copy = new Figure { Who = was.Who, Role = was.Role, Size = was.Size, Body = was.Body, Left = was.Left, Right = was.Right, Long = was.Long, Floor = was.Floor, Tint = was.Tint, Tinted = was.Tinted * 0.4 }; // the same Who, so he falls from however he stood
            fallen.Add(new Fallen { Was = copy, Vx = vx, Vy = vy, Vd = vd, T = time, All = time });
        }

        void DrawCrumbling(double dt)
        {
            fallen.RemoveAll(f => (f.T -= dt) <= 0);
            foreach (var f in fallen)
            {
                f.Vy -= 16 * dt; f.X += f.Vx * dt; f.Y = Math.Max(0, f.Y + f.Vy * dt); f.D += f.Vd * dt; double gone = Clamp(1.25 - f.T / f.All * 1.25, 0, 1); var w = f.Was;
                var p = Enter(w.Who, w.Role, Mat.Of(f.X, f.Y, -f.D, 0, 0, 0, 1, 1, 1) * w.Body, w.Size); Play(p, Clip.Fall, 0.12 + (f.All - f.T) * 1.3, 0.1); p.Left = w.Left; p.Right = w.Right; p.Long = w.Long; p.Tint = w.Tint; p.Tinted = w.Tinted; p.Gone = gone; p.Floor = w.Floor; p.Aloft = true;
            }
        }

        // ---------- How those met on the run hold themselves. The base is where they stand ----------
        Figure Stand(object who, Role role, double floor) { var f = Enter(who, role, Pen.Base); f.Floor = floor; f.Planted = true; return f; }

        static void Hold(Figure f, Vec hand, Vec aim, Vec edge, double weight = 1) { Hold(f, false, hand, aim, weight); f.EdgeRight = Turned(f.Body, edge); }
        static void Hold(Figure f, bool left, Vec hand, Vec aim, double weight = 1) // takes one hand out of the clip. All in his own space: +X is his left
        {
            var m = f.Body; hand = m.Apply(hand.X, hand.Y, hand.Z); if (aim.X != 0 || aim.Y != 0 || aim.Z != 0) aim = Turned(m, aim);
            if (left) { f.HandLeft = hand; f.AimLeft = aim; f.HoldLeft = weight; } else { f.HandRight = hand; f.AimRight = aim; f.HoldRight = weight; }
        }

        void Crawler(Run s, Item i) // climbs the wall and turns to look at you, and scrambles once he has seen you
        {
            int side = Math.Sign(i.X); Pen.At(ToWall(i.X) - side * 0.5, i.Y - 0.75, i.D, 0, side * 1.25); var f = Enter(i, Role.Climber, Pen.Base); Loop(f, Clip.Climb, s.Time * (Tuning.Lively && i.Alert ? 2 : 1.2) + i.Nerve * 9, 0.2); f.Bow = -0.7; f.Nod = -0.5; // he is made with a hunch, and the clip bends him once more
        }

        void Lancer(Run s, Item i) // the lance points where he will run, whatever the rest of him does
        {
            bool runs = i.Charge == 2; double beat = s.Time * 2; var f = Stand(i, Role.Lancer, i.Y); f.Planted = !runs; f.Right = Part.Lance; f.Gaze = 0.6; f.Bow = i.Charge == 1 ? 0.2 : 0; if (i.Charge > 0) f.Heat = runs ? 1 : 0.6;
            if (runs) Loop(f, Clip.PoleRun, beat * 0.792, 0.12); else Loop(f, Clip.ReadyPole, s.Time + i.D, 0.2);
            double b = runs ? Math.Cos(beat * Math.PI * 4) * 0.03 : 0; Hold(f, false, new Vec(-0.36, 1.0 + b, -0.1), new Vec(0, 0, 1)); Hold(f, true, new Vec(-0.2, 1.02 + b, 0.42), default);
        }
    }
}
