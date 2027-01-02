using System;
using System.Collections.Generic;
using System.Linq;

namespace RealmRun
{
    /// <summary>Builds a course out of a kit: stretches of pieces that each end in a fight, with two powers to choose from between them, and a king at the end.</summary>
    public sealed class CourseBuilder
    {
        const int Stretches = 3,
            PiecesEach = 6;
        const double Gap = 7; // room between pieces at 16 metres a second

        readonly Kit kit;
        readonly IReadOnlyList<Piece> pieces,
            opening,
            duels;
        readonly Rhythm rhythm; // null: chance alone picks the pieces
        readonly Visit visit;
        readonly GateTuning gate;
        readonly Chance chance,
            crowd; // crowd: a chance of its own, so what the crowd does never changes the course you get
        readonly Tempers tempers;
        readonly List<Power> offer;
        readonly List<string> used = new List<string>();
        readonly Course course = new Course();
        string lastDuel = "";
        double at = 34;

        /// <summary>walled: there are walls along the course. Without them, whatever needs one is left out.</summary>
        public CourseBuilder(Kit kit, bool walled, Visit visit, Chance chance)
        {
            this.kit = kit;
            this.visit = visit;
            this.chance = chance;
            gate = visit.Gate;
            IReadOnlyList<Piece> Passable(IReadOnlyList<Piece> all) => all.Where(p => CanPass(p, walled, gate)).ToList();
            pieces = Passable(kit.Pieces);
            opening = Passable(kit.Opening);
            duels = Passable(kit.Duels);
            rhythm = visit.Easiest && Trials.Rhythm.On ? kit.Rhythm : null;
            crowd = chance.Copy();
            tempers = new Tempers(crowd);
            offer = visit.Offer.ToList();
        }

        public Course Build()
        {
            var road = rhythm?.Write(chance, visit.Told);
            for (int stretch = 0; stretch < Stretches; stretch++)
            {
                double level = Math.Min(kit.Nastiest, LevelOf(gate, stretch) + Deeper);
                if (road != null)
                    foreach (var piece in road[stretch])
                        Lay(piece, 1, level, true, rhythm.Notice);
                else
                    AddPieces(stretch, level);
                at += 12;
                course.Items.Add(stretch < Stretches - 1 ? Group(stretch) : King());
                course.End = at;
                at += 12;
                if (stretch < Stretches - 1)
                    AddPowers();
            }
            return course;
        }

        double Deeper => (visit.Depth - 1) * 0.3;

        static double LevelOf(GateTuning gate, int stretch) => gate.Level + stretch * 0.5;

        /// <summary>The gentle ones drop out as it gets harder.</summary>
        static bool Fits(Piece piece, double level) => piece.Level <= level && piece.Level > level - 3;

        static bool CanPass(Piece piece, bool walled, GateTuning gate) => walled || !piece.NeedsWall(gate.Speed);

        /// <summary>Whether a trip that starts at this gate could ever meet the piece in it.</summary>
        public static bool Meets(Kit kit, bool walled, Piece piece, GateTuning gate) =>
            CanPass(piece, walled, gate)
            && (kit.Rhythm?.Pieces.Contains(piece) == true ? gate == Tuning.Gates[0] : ByChance(kit, piece, gate));

        static bool ByChance(Kit kit, Piece piece, GateTuning gate) =>
            Enumerable
                .Range(0, Stretches)
                .Select(stretch => Math.Min(kit.Nastiest, LevelOf(gate, stretch)))
                .Any(level => kit.Duels.Contains(piece) ? piece.Level <= level : Fits(piece, level));

        // ---------- Pieces ----------
        void AddPieces(int stretch, double level)
        {
            var fit = pieces.Where(p => Fits(p, level)).ToList();
            for (int n = 0; n < PiecesEach; n++)
                AddPiece(stretch, n, level, fit);
        }

        void AddPiece(int stretch, int n, double level, List<Piece> fit)
        {
            var piece = Choose(fit, level);
            if (visit.Easiest && stretch == 0 && n < opening.Count)
                piece = opening[n];
            used.Add(piece.Name);
            bool duel = duels.Count > 0 && IsDuel(stretch, n);
            if (duel)
                piece = ChooseDuel(level);
            Lay(piece, duel ? DuelSize(gate) : 1, visit.Easiest && stretch == 0 && n == 0 ? 0 : level, duel);
        }

        // plain: nobody in the crowd has tricks of his own. notice: seconds more than usual that its traps show themselves
        void Lay(Piece piece, double size, double level, bool plain, double notice = 0)
        {
            int before = course.Items.Count;
            piece.Make(new Layer(course, chance, chance.Next() < 0.5, at, size) { Notice = notice });
            foreach (var mob in course.Items.Skip(before).OfType<Mob>())
                tempers.Give(mob, level, plain);
            at += piece.Length * size + Gap * gate.Room * (gate.Speed / 16);
        }

        Piece Choose(List<Piece> fit, double level)
        {
            var piece = chance.Pick(fit);
            for (int tries = 0; tries < 8 && (UsedLately(piece) || level > 2 && piece.Level < 1.5 && chance.Next() < 0.5); tries++)
                piece = chance.Pick(fit);
            return piece;
        }

        bool UsedLately(Piece piece) => used.Skip(used.Count - 4).Contains(piece.Name);

        // two in a stretch, the first of them early on the first, and three on the hardest gates
        bool IsDuel(int stretch, int n) => gate.Level >= 3 ? n % 2 == 1 : n == 4 || n == (stretch == 0 ? 1 : 2);

        Piece ChooseDuel(double level)
        {
            var fit = duels.Where(p => p.Level <= level && p.Name != lastDuel && (level < 2.6 || p.Level > 1)).ToList();
            var piece = fit.Count > 0 ? crowd.Pick(fit) : crowd.Pick(new[] { duels[0] });
            lastDuel = piece.Name;
            return piece;
        }

        /// <summary>Duels are written for 20 metres a second, and stretched to fit the speed of the gate.</summary>
        public static double DuelSize(GateTuning gate) => Math.Max(0.8, gate.Speed * 1.12 / 20);

        // ---------- Fights ----------
        Arena Group(int stretch)
        {
            double level = gate.Level + Deeper;
            var post = kit.Garrisons.First(g => level < g.Below).Posts[stretch];
            return new Arena
            {
                D = at,
                Foes = chance.Pick(post.Groups).Select((make, n) => make((n - 1) * 1.95, n == 1 ? 3.3 : 2.9, gate.Tough)).ToList(),
                More = post.Last.Count > 0 ? post.Later.Append(chance.Pick(post.Last)).ToList() : post.Later.ToList(),
                Crowded = post.Crowded,
            };
        }

        Arena King() =>
            new Arena
            {
                D = at,
                Boss = true,
                Foes = new List<Foe>
                {
                    (visit.Easiest ? kit.FirstKing : kit.King)(0, 3.3, gate.Tough, gate.KingHp * (1 + (visit.Depth - 1) * 0.12)),
                },
                More = new List<FoeMaker>(),
            };

        // ---------- Powers ----------
        void AddPowers()
        {
            if (offer.Count < 2)
            {
                chance.Next(); // so what comes after is the same, whatever you own
                chance.Next();
                return;
            }
            AddPower(-1);
            AddPower(1);
            at += 30;
        }

        void AddPower(int side)
        {
            var power = chance.Pick(offer);
            offer.Remove(power);
            course.Items.Add(
                new PowerGate
                {
                    D = at + 14,
                    Side = side,
                    Power = power,
                }
            );
        }
    }
}
