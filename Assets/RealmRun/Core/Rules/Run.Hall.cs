using System;
using System.Collections.Generic;
using System.Linq;
using static RealmRun.Tuning;

namespace RealmRun
{
    /// <summary>Builds a hall out of pieces.</summary>
    public sealed partial class Run
    {
        // Which pieces of a stretch are fights: two, the first of them early on the easiest gate, and three on the hardest
        bool FightHere(int stretch, int piece) => Gate.Level >= 3 ? piece % 2 == 1 : piece == 4 || piece == (stretch == 0 ? 1 : 2);

        string lastFight = "";
        bool duelling;

        Piece PickFight(double level)
        {
            var fit = Piece.Fights.Where(p => p.Level <= level && p.Name != lastFight && (level < 2.6 || p.Level > 1)).ToList();
            if (fit.Count == 0)
                fit.Add(Piece.Fights[0]);
            var piece = fit[(int)(Roll() * fit.Count)];
            lastFight = piece.Name;
            return piece;
        }

        void Build()
        {
            var gate = Gate;
            double at = 34;
            string last = "";
            var used = new List<string>();
            for (int k = 0; k < Sections; k++)
            {
                double level = Math.Min(Lively ? Nastiest : 3, gate.Level + k * 0.5 + (Depth - 1) * 0.3);
                var fit = Piece.All.Where(p => p.Level <= level && p.Level > level - 3).ToList(); // the gentle ones drop out of the hard halls
                for (int i = 0; i < Pieces; i++)
                {
                    var piece = Choose(fit);
                    for (
                        int j = 0;
                        j < 8
                            && (
                                piece.Name == last
                                || used.Skip(used.Count - 4).Contains(piece.Name)
                                || level > 2 && piece.Level < 1.5 && Rand() < 0.5
                            );
                        j++
                    )
                        piece = Choose(fit);
                    // the easiest gate always opens gently
                    if (Tier == 0 && Depth == 1 && k == 0 && i < 3)
                        piece = Piece.Named(
                            i == 0 ? "pack"
                            : i == 1 ? "hurdles"
                            : "leap"
                        );
                    last = piece.Name;
                    used.Add(last);
                    mobLevel = Tier == 0 && Depth == 1 && k == 0 && i < 1 ? 0 : level; // only the first few just stand there
                    double stretch = 1;
                    duelling = Lively && FightHere(k, i);
                    if (duelling)
                    {
                        piece = PickFight(level);
                        stretch = Math.Max(0.8, gate.Speed * 1.12 / 20);
                    }
                    piece.Make(new Layer(this, Rand() < 0.5, at, stretch));
                    at += piece.Length * stretch + Gap * gate.Room * (gate.Speed / 16);
                }
                at += 12;
                Items.Add(MakeArena(at, k, gate.Level + (Depth - 1) * 0.3));
                End = at; // every stretch ends in a fight
                if (k == Sections - 1)
                    break;
                at += 12;
                var left = new List<Power>();
                for (var p = (Power)0; (int)p < PowerCount; p++)
                    if (!Has(p) && !(p == Power.Smash && Hand.Smash) && !Items.Any(i => i.Kind == ItemKind.Gate && i.Power == p))
                        left.Add(p);
                if (left.Count < 2)
                {
                    Rand();
                    Rand();
                    continue;
                }
                var a = Choose(left);
                left.Remove(a);
                var b = Choose(left);
                Items.Add(
                    new Item
                    {
                        Kind = ItemKind.Gate,
                        D = at + 14,
                        Side = -1,
                        Power = a,
                    }
                );
                Items.Add(
                    new Item
                    {
                        Kind = ItemKind.Gate,
                        D = at + 14,
                        Side = 1,
                        Power = b,
                    }
                );
                at += 30;
            }
            Total = Items.Count(i => i.Cuttable);
            Items = Items.OrderBy(i => i.D).ToList();
            First = 0;
        }
    }
}
