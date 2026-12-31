using System;
using System.Globalization;
using System.IO;
using System.Text.Json;
using RealmRun;

/// <summary>
/// Plays a recording from record.js through the C# game and stops at the first frame that differs. It holds the rules and the words
/// against each other. The drawing has moved on from the prototype, so it runs here but is not compared.
/// </summary>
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
                    game.Frame(N(a[1])); frame++; var s = game.Run ?? game.Demo;
                    // The brute and the king no longer fight the way they did in the prototype, so nothing can match from there on
                    if (s.Fight != null && s.Fight.Foes.Exists(e => e.Kind == FoeKind.Brute || e.Kind == FoeKind.King)) { Console.WriteLine($"{Path.GetFileName(file)}: {frame} frames match up to the first {(s.Fight.Boss ? "king" : "brute")}, largest difference {worst:0.0e0}"); return true; }
                    var mine = new double[] { (int)s.Mode, s.D, s.X, s.Y, s.TargetX, s.Speed, s.UpSpeed, s.Charge, s.ChainLeft, s.Freeze, s.Safe, s.Lives, s.Chain, s.Cuts, s.Hits, s.Blows, s.Answered, s.Combos, s.Pot, game.RedFlash * 0.35 };
                    int last = mine.Length - 1; // the prototype's shapes and camera sit between the pot and the flash
                    for (int i = 0; i < mine.Length; i++)
                    {
                        double want = N(i < last ? a[i + 2] : a[a.Length - 1]), off = Math.Abs(mine[i] - want) / Math.Max(1, Math.Abs(want)); worst = Math.Max(worst, off);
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
}
