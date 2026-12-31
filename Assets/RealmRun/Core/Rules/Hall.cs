using System;
using System.Collections.Generic;
using System.Linq;
using static RealmRun.Tuning;

namespace RealmRun
{
    public enum ItemKind { Enemy, Shield, Lancer, Climber, Low, High, Tall, Saw, Arena, Gate }

    /// <summary>Anything met on the run. Which fields matter depends on the kind.</summary>
    public sealed class Item
    {
        public ItemKind Kind;
        public double D, X, Y;
        public bool Done;
        public double From, To, Len;           // Low, High and Tall: the span across the hall, and how long a Tall one is
        public double X0, Swing, Phase;        // Saw: its middle, how far it swings and where in the swing it starts
        public int Charge;                     // Lancer: 0 waiting, 1 aiming, 2 charging
        public double Aimed, Aim;              // Lancer: seconds spent aiming, and the line he charges down
        public int Side; public Power Power;   // Gate: which half of the hall, and what it gives
        // The crowd: see Mobs.cs
        public Mood Mood; public bool Alert, Sprung; // Alert: he has seen you. Sprung: he has made his one dodge
        public double Nerve;                   // 0 to 1, so no two do the same thing at the same moment
        public double Raise, Swung;            // 0 to 1, how far his weapon is up, and how far through his swing he is
        public double Leap, LeapX;             // seconds left in the air, and how far sideways it takes him
        // The real fighters: see Duels.cs
        public bool Coming, Bounced, Past;     // Coming: his blow is on its way. Bounced: he has caught your first cut. Past: he had his go and is behind you
        public double Due, Span, Close;        // seconds until the blow lands, how long it takes in all, and how fast he closes in
        public double Beaten; public int Early; // seconds until you cut him down after a parry, and taps that came too soon
        public bool Boss; public List<Foe> Foes; public List<FoeKind> More; // Arena: who waits here, and who steps in later

        public bool Cuttable => Kind <= ItemKind.Climber;
    }

    public struct Pit { public double D, From, To, Len; }
    public struct Deck { public double D, From, To, Len, Height, Ramp; }

    /// <summary>
    /// The pieces a hall is made of. The crowded line builds your chain and first strike, the other one is safer.
    /// HalfWidth of them come out mirrored.
    /// </summary>
    public sealed class Piece
    {
        public string Name;
        public double Level, Length;
        public Action<Layer> Make;

        Piece(string name, double level, double length, Action<Layer> make) { Name = name; Level = level; Length = length; Make = make; }

        const double H = HalfWidth;

        /// <summary>Written for 20 metres a second, and stretched to fit the gate's speed.</summary>
        public static readonly Piece[] Fights =
        {
            new Piece("duel", 1, 34, p => { p.Enemy(5, -2.2); p.Enemy(8, -1); p.Fighter(20, 0.8); p.Enemy(27, -1.4); p.Enemy(30, 1.4); }),
            new Piece("guard", 1.4, 44, p => { p.Enemy(5, 2); p.Blocker(12, 0); p.Enemy(17, -2.6); p.Enemy(21, 2.6); p.Enemy(38, 0.8); p.Enemy(41, -0.8); }),
            new Piece("pair", 1.4, 46, p => { p.Enemy(5, 0); p.Fighter(17, -2.2); p.Enemy(22, 2.4); p.Fighter(34, 2.2); p.Enemy(39, -1.6); p.Enemy(42, 0); }),
            new Piece("trio", 2.1, 66, p => { p.Enemy(5, 1.6); p.Enemy(7, -1.6); p.Fighter(16, -2.2); p.Fighter(32, 2.2); p.Blocker(47, 0); p.Enemy(28, -2.4); p.Enemy(40, 2.6); }),
            new Piece("ring", 2.6, 72, p => { p.Fighter(14, 2.2); p.Fighter(28, -2.2); p.Fighter(42, 2.2); p.Blocker(56, -0.6); p.Enemy(22, 2.6); p.Enemy(36, -2.6); p.Enemy(50, 2.6); }),
        };

        public static readonly Piece[] All =
        {
            new Piece("pack", 1, 24, p => { p.Enemy(4, -2.4); p.Enemy(7, -1.2); p.Enemy(10, 0); p.Enemy(13, 1.2); p.Enemy(16, 2.4); p.Shield(19, 2.6); p.Enemy(21, -1); }),
            new Piece("shieldWall", 1, 22, p => { p.Shield(9, -2); p.Shield(9, 0); p.Shield(9, 2); p.Enemy(12.5, -2); p.Enemy(12.5, 0); p.Enemy(12.5, 2); p.Enemy(17, 0); }),
            new Piece("leap", 1, 26, p => { p.Enemy(3, -1.6); p.Pit(6, -H, H, 6.5); p.Enemy(16, 1.8); p.Enemy(18, 0.6); p.Enemy(20, -0.6); }),
            new Piece("chasm", 1, 30, p => { p.Pit(6, -H, H, 19); p.Climber(11, 1); p.Climber(16, 1); p.Climber(21, 1); }),
            new Piece("fork", 1, 28, p => { p.Tall(7, -0.7, 0.7, 12); p.Lancer(22, -2); p.Enemy(10, -2); p.Enemy(14, -2.4); p.Enemy(17, -2); p.High(12, 0.7, H); }),
            new Piece("deck", 1, 32, p => { p.Deck(5, -H, -0.5, 20, 1.9); p.Enemy(12, -2, 1.9); p.Enemy(15, -2, 1.9); p.Enemy(18, -2, 1.9); p.Enemy(21, -2, 1.9); p.Low(12, -0.5, H); p.High(20, -0.5, H); p.Enemy(16, 1.6); }),
            new Piece("hurdles", 1, 32, p => { p.Low(7, -H, H); p.Enemy(13, -1.5); p.Enemy(15, 1.5); p.High(21, -H, H); p.Enemy(26, 1); p.Enemy(28, -1); }),
            new Piece("lancers", 1.5, 32, p => { p.Lancer(18, -1.5); p.Enemy(9, 2.2); p.Enemy(12, -2.2); p.Lancer(27, 1.5); p.Enemy(20, 0); }),
            new Piece("ledge", 1.5, 30, p => { p.Pit(6, -H, 0.9, 18); p.Shield(15, 2.2); p.Climber(11, -1); p.Climber(15, -1); p.Climber(19, -1); }),
            new Piece("saws", 1.5, 32, p => { p.Saw(8, 0, 2.4); p.Saw(16, 0, 2.4); p.Saw(24, 0, 2.4); p.Enemy(12, -2.6); p.Enemy(12, 0); p.Enemy(20, 2.6); p.Enemy(20, 0); }),
            new Piece("islands", 1.5, 34, p => { p.Pit(5, -H, H, 6.5); p.Enemy(14.5, -1.8); p.Enemy(14.5, 1.8); p.Pit(18, -H, H, 6.5); p.Shield(30, 0); p.Enemy(32, 0); }),
            new Piece("crowd", 1.5, 28, p => { p.Tall(8, -0.6, 0.6, 14); p.Enemy(9, -1.5); p.Enemy(12, -2.7); p.Enemy(15, -1.5); p.Enemy(18, -2.7); p.Shield(20.5, -2.1); p.Low(15, 0.6, H); }),
            new Piece("corridor", 2, 34, p => { p.Tall(9, -H, -1.3, 9); p.Tall(9, 1.3, H, 9); p.Lancer(24, 0); p.Enemy(14, 0); p.Enemy(28, -2); p.Enemy(28, 2); }),
            new Piece("highRoad", 2, 42, p => { p.Deck(4, -H, -0.8, 13, 1.9); p.Deck(18, 0.8, H, 16, 1.9, true); p.Pit(12, -0.8, H, 5); p.Enemy(11, -2, 1.9); p.Enemy(25, 2, 1.9); p.Enemy(28, 2, 1.9); p.Enemy(31, 2, 1.9); p.Shield(24, -1.6); p.Saw(31, -1.7, 1.2); }),
            new Piece("gauntlet", 2, 40, p => { p.Shield(7, -2.2); p.Shield(7, 0); p.Enemy(10, -2.2); p.Enemy(10, 0); p.High(16, -H, 0.8); p.Low(16, 0.8, H); p.Lancer(30, 0); p.Enemy(22, -2.6); p.Enemy(25, 2.6); }),
            new Piece("bigChasm", 2.5, 46, p => { p.Pit(6, -H, H, 34); p.Climber(11, -1); p.Climber(15, -1); p.Climber(27, 1); p.Climber(31, 1); p.Deck(20.5, -1.2, 1.2, 5, 0.2, true); }),
            new Piece("sawDeck", 2.5, 38, p => { p.Deck(5, 0.4, H, 24, 1.9); p.Saw(17, 1.9, 1, 1.9); p.Enemy(13, 1.9, 1.9); p.Enemy(21, 1.9, 1.9); p.Enemy(25, 1.9, 1.9); p.Lancer(27, -1.5); p.Low(12, -H, 0.4); p.Enemy(19, -2.4); }),
            new Piece("zigzag", 3.1, 42, p => { p.Tall(7, -H, 0.4, 6); p.Enemy(10, 2); p.Tall(29, -0.4, H, 6); p.Enemy(21, 0); p.Enemy(32, -2); p.High(40, -H, H); }),
            new Piece("twinSaws", 3.5, 42, p => { p.Saw(8, -1.9, 1.3); p.Saw(8, 1.9, 1.3); p.Enemy(13, 0); p.Low(22, -H, H); p.Enemy(29, -2); p.Enemy(29, 2); p.Saw(37, -1.9, 1.3); p.Saw(37, 1.9, 1.3); }),
            new Piece("rhythm", 4, 60, p => { p.Low(8, -H, H); p.Enemy(17, 0); p.High(26, -H, H); p.Shield(35, -1.6); p.Low(44, -H, H); p.Enemy(50, 1.6); p.High(59, -H, H); }),
            new Piece("volley", 4, 44, p => { p.Shield(9, 0); p.Lancer(20, -2.2); p.Lancer(26, 0); p.Lancer(32, 2.2); p.Enemy(14, 2.4); p.Low(41, -H, H); }),
            new Piece("stepping", 4.5, 50, p => { p.Pit(6, -H, 0.3, 14); p.Shield(15, 1.9); p.Pit(30, -0.3, H, 14); p.Enemy(25, 0); p.Shield(39, -1.9); p.Climber(12, -1); p.Climber(36, 1); }),
            new Piece("grinder", 5, 54, p => { p.Saw(8, 0, 2.4); p.Saw(15, 0, 2.4); p.Saw(22, 0, 2.4); p.Enemy(18, -2); p.Low(33, -H, 0.5); p.High(33, 0.5, H); p.Lancer(46, 0); p.Saw(50, 0, 2.4); }),
            new Piece("longDrop", 5, 62, p => { p.Pit(6, -H, H, 19); p.Climber(11, 1); p.Climber(16, 1); p.Climber(21, 1); p.High(40, -H, H); p.Pit(50, -H, H, 6.5); }),
            new Piece("storm", 3, 42, p => { p.Lancer(20, -2); p.Lancer(24, 2); p.Saw(12, 0, 2.4); p.Low(28, -H, H); p.Lancer(38, 0); p.Enemy(16, 0); p.Enemy(33, -2.2); p.Enemy(33, 2.2); }),
        };

        public static Piece Named(string name) => All.First(p => p.Name == name);
    }

    /// <summary>Lays one piece into a run, mirrored if asked.</summary>
    public sealed class Layer
    {
        readonly Run run; readonly int m; readonly double start, k;
        public Layer(Run run, bool mirrored, double start, double stretch = 1) { this.run = run; m = mirrored ? -1 : 1; this.start = start; k = stretch; }

        void Add(ItemKind kind, double d, double x, double y, Mood mood = Mood.None) { var i = new Item { Kind = kind, D = start + d * k, X = x, Y = y, Mood = mood }; run.Rouse(i); run.Items.Add(i); }
        void Span(ItemKind kind, double d, double a, double b, double len = 0) => run.Items.Add(new Item { Kind = kind, D = start + d, From = m > 0 ? a : -b, To = m > 0 ? b : -a, Len = len });

        public void Enemy(double d, double x, double y = 0) => Add(ItemKind.Enemy, d, x * m, y);
        public void Fighter(double d, double x) => Add(ItemKind.Enemy, d, x * m, 0, Mood.Duel);
        public void Blocker(double d, double x) => Add(ItemKind.Enemy, d, x * m, 0, Mood.Block);
        public void Shield(double d, double x, double y = 0) => Add(ItemKind.Shield, d, x * m, y);
        public void Lancer(double d, double x) => Add(ItemKind.Lancer, d, x * m, 0);
        public void Climber(double d, int side) => Add(ItemKind.Climber, d, HalfWidth * side * m, 1.5);
        public void Low(double d, double a, double b) => Span(ItemKind.Low, d, a, b);
        public void High(double d, double a, double b) => Span(ItemKind.High, d, a, b);
        public void Tall(double d, double a, double b, double len) => Span(ItemKind.Tall, d, a, b, len);
        public void Saw(double d, double x, double swing, double y = 0) => run.Items.Add(new Item { Kind = ItemKind.Saw, D = start + d, X0 = x * m, X = x * m, Y = y, Swing = swing, Phase = run.Rand() * 6.28 });
        public void Pit(double d, double a, double b, double len) => run.Pits.Add(new Pit { D = start + d, From = m > 0 ? a : -b, To = m > 0 ? b : -a, Len = len });
        public void Deck(double d, double a, double b, double len, double height, bool flat = false) => run.Decks.Add(new Deck { D = start + d, From = m > 0 ? a : -b, To = m > 0 ? b : -a, Len = len, Height = height, Ramp = flat ? 0 : 4.5 });
    }

    public sealed partial class Run
    {
        // Which pieces of a stretch are fights: two, the first of them early on the easiest gate, and three on the hardest
        bool FightHere(int stretch, int piece) => Gate.Level >= 3 ? piece % 2 == 1 : piece == 4 || piece == (stretch == 0 ? 1 : 2);

        string lastFight = ""; bool duelling;
        Piece PickFight(double level)
        {
            var fit = Piece.Fights.Where(p => p.Level <= level && p.Name != lastFight && (level < 2.6 || p.Level > 1)).ToList(); if (fit.Count == 0) fit.Add(Piece.Fights[0]);
            var piece = fit[(int)(Roll() * fit.Count)]; lastFight = piece.Name; return piece;
        }

        void Build()
        {
            var gate = Gate; double at = 34; string last = ""; var used = new List<string>();
            for (int k = 0; k < Sections; k++)
            {
                double level = Math.Min(Lively ? Nastiest : 3, gate.Level + k * 0.5 + (Depth - 1) * 0.3);
                var fit = Piece.All.Where(p => p.Level <= level && p.Level > level - 3).ToList(); // the gentle ones drop out of the hard halls
                for (int i = 0; i < Pieces; i++)
                {
                    var piece = Choose(fit);
                    for (int j = 0; j < 8 && (piece.Name == last || used.Skip(used.Count - 4).Contains(piece.Name) || level > 2 && piece.Level < 1.5 && Rand() < 0.5); j++) piece = Choose(fit);
                    if (Tier == 0 && Depth == 1 && k == 0 && i < 3) piece = Piece.Named(i == 0 ? "pack" : i == 1 ? "hurdles" : "leap"); // the easiest gate always opens gently
                    last = piece.Name; used.Add(last); mobLevel = Tier == 0 && Depth == 1 && k == 0 && i < 1 ? 0 : level; // only the first few just stand there
                    double stretch = 1; duelling = Lively && FightHere(k, i); if (duelling) { piece = PickFight(level); stretch = Math.Max(0.8, gate.Speed * 1.12 / 20); }
                    piece.Make(new Layer(this, Rand() < 0.5, at, stretch));
                    at += piece.Length * stretch + Gap * gate.Room * (gate.Speed / 16);
                }
                at += 12;
                Items.Add(MakeArena(at, k, gate.Level + (Depth - 1) * 0.3)); End = at; // every stretch ends in a fight
                if (k == Sections - 1) break;
                at += 12;
                var left = new List<Power>();
                for (var p = (Power)0; (int)p < PowerCount; p++) if (!Has(p) && !(p == Power.Smash && Hand.Smash) && !Items.Any(i => i.Kind == ItemKind.Gate && i.Power == p)) left.Add(p);
                if (left.Count < 2) { Rand(); Rand(); continue; }
                var a = Choose(left); left.Remove(a); var b = Choose(left);
                Items.Add(new Item { Kind = ItemKind.Gate, D = at + 14, Side = -1, Power = a });
                Items.Add(new Item { Kind = ItemKind.Gate, D = at + 14, Side = 1, Power = b });
                at += 30;
            }
            Total = Items.Count(i => i.Cuttable);
            Items = Items.OrderBy(i => i.D).ToList();
            First = 0;
        }
    }
}
