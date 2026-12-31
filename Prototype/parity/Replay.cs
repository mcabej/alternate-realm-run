using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using RealmRun;

/// <summary>Plays a recording from record.js through the C# game and stops at the first frame that differs.</summary>
static class Replay
{
    static uint seed = 1;
    static double Chance() { seed = unchecked(seed * 1664525u + 1013904223u); return seed / 4294967296.0; }
    static double N(string s) => double.Parse(s, CultureInfo.InvariantCulture);

    static int Main(string[] files)
    {
        Tuning.Lively = false; // the prototype's crowd stands still, so everything else is compared with that
        int bad = 0; foreach (var f in files) if (!Check(f)) bad++;
        Console.WriteLine(bad == 0 ? $"All {files.Length} recordings match" : $"{bad} of {files.Length} recordings differ"); return bad;
    }

    static bool Check(string file)
    {
        Session game = null; uint next = 0; int frame = 0; double worst = 0; bool ended = false;
        foreach (var line in File.ReadLines(file))
        {
            var a = line.Split(' '); string rest = line.Length > 2 ? line.Substring(2) : "";
            switch (a[0])
            {
                case "M": game = new Session(new SaveData { gate = int.Parse(a[1]), weapon = int.Parse(a[2]) }, new Look(Chance) { Aspect = 390.0 / 844 }, () => next) { Width = 390 }; game.PageChanged += () => ended = game.Page == Page.End; seed = 5; break;
                case "B": next = seed = uint.Parse(a[1]); game.StartRun(); break;
                case "G": game.GoDeeper(); break;
                case "S": game.Bank(); break;
                case "L": game.Run.Lives = int.Parse(a[1]); break;
                case "P": game.Press(int.Parse(a[1]), N(a[2]), N(a[3]), N(a[4])); break;
                case "D": game.Drag(int.Parse(a[1]), N(a[2]), N(a[3]), N(a[4])); break;
                case "R": game.Release(int.Parse(a[1])); break;
                case "K": game.Key(a[1][0]); break;
                case "H": game.HoldLeft = a[1] == "1"; game.HoldRight = a[2] == "1"; break;
                case "F":
                    game.Frame(N(a[1])); frame++; var s = game.Run ?? game.Demo; var look = game.Look;
                    // The brute and the king no longer fight the way they did in the prototype, so nothing can match from there on
                    if (s.Fight != null && s.Fight.Foes.Any(e => e.Kind == FoeKind.Brute || e.Kind == FoeKind.King)) { Console.WriteLine($"{Path.GetFileName(file)}: {frame} frames match up to the first {(s.Fight.Boss ? "king" : "brute")}, largest difference {worst:0.0e0}"); return true; }
                    var mine = new double[] { (int)s.Mode, s.D, s.X, s.Y, s.TargetX, s.Speed, s.UpSpeed, s.Charge, s.ChainLeft, s.Freeze, s.Safe, s.Lives, s.Chain, s.Cuts, s.Hits, s.Blows, s.Answered, s.Combos, s.Pot, look.Pen.Boxes.Count, look.Pen.Discs.Count }
                        .Concat(Sum(look.Pen.Boxes)).Concat(Sum(look.Pen.Discs)).Concat(Camera(look.Shot)).Append(game.RedFlash * 0.35).ToArray();
                    if (mine.Length != a.Length - 2) { Console.WriteLine($"{file}: {mine.Length} values against {a.Length - 2}"); return false; }
                    for (int i = 0; i < mine.Length; i++)
                    {
                        double want = N(a[i + 2]), off = Math.Abs(mine[i] - want) / Math.Max(1, Math.Abs(want)); worst = Math.Max(worst, off);
                        if (off > 1e-6) { Console.WriteLine($"{file}: frame {frame} (at {s.D:0.0} m, {s.Mode}), value {i} is {mine[i]}, the prototype has {want}"); return false; }
                    }
                    break;
                case "T":
                    var said = JsonSerializer.Deserialize<string[]>(rest); string hint = game.Hint?.Words ?? "", call = game.Run != null ? game.Call ?? "" : "", first = game.Run != null ? game.FirstStrikeWords : "";
                    if (hint != said[0] || call != said[1] || game.Run != null && game.Run.Active && game.Run.Fight == null && first != said[2]) { Console.WriteLine($"{file}: frame {frame} says [{hint}|{call}|{first}], the prototype says [{string.Join("|", said)}]"); return false; }
                    break;
                case "E":
                    var end = JsonSerializer.Deserialize<string[]>(rest); if (!ended || game.EndTitle != end[0] || game.EndPay != end[1] || game.EndWords != end[2]) { Console.WriteLine($"{file}: ends with [{game.EndTitle}|{game.EndPay}|{game.EndWords}], the prototype with [{string.Join("|", end)}]"); return false; }
                    ended = false; break;
            }
        }
        Console.WriteLine($"{Path.GetFileName(file)}: {frame} frames match, largest difference {worst:0.0e0}"); return true;
    }

    // Must weigh things the same way record.js does
    static double[] Sum(System.Collections.Generic.List<Shape> shapes)
    {
        var s = new double[4];
        for (int n = 0; n < shapes.Count; n++)
        {
            var m = shapes[n].Place; double w = 1 + n % 97 * 0.01;
            s[0] += w * (m.M00 + 2 * m.M01 + 3 * m.M02) + w * 1.5 * (m.M10 + 2 * m.M11 + 3 * m.M12) + w * 1.7 * (m.M20 + 2 * m.M21 + 3 * m.M22); s[1] += w * m.M03; s[2] += w * (m.M13 + 0.5 * m.M23); s[3] += (double)shapes[n].Color * (1 + n % 7);
        }
        return s;
    }
    static double[] Camera(Shot c) => new[] { c.Right.X, c.Right.Y, c.Right.Z, c.Up.X, c.Up.Y, c.Up.Z, c.Position.X, c.Position.Y, c.Position.Z, c.Fov };
}
