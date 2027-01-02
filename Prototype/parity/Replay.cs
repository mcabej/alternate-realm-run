using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using RealmRun;

/// <summary>
/// Plays a recording from record.js through the C# game and stops at the first frame that differs. It holds the rules and the words
/// against each other. The drawing has moved on from the prototype, so it runs here but is not compared.
/// </summary>
static class Replay
{
    static uint seed = 1;

    static double Chance()
    {
        seed = unchecked(seed * 1664525u + 1013904223u);
        return seed / 4294967296.0;
    }

    static double N(string s) => double.Parse(s, CultureInfo.InvariantCulture);

    // The gates as the prototype has them. The game has since made them harder and added two
    static readonly GateTuning[] oldGates =
    {
        new GateTuning
        {
            Title = "Gate D",
            Worth = 500,
            Room = 1,
            Mercy = 1.1,
            KingHp = 1,
            Name = "D",
            Speed = 14,
            Level = 1,
            Hold = 3.6,
            Lives = 5,
            Pace = 1.15,
            Lead = 0.42,
            Window = 0.26,
            Beat = 0.17,
            Glint = true,
            First = 0.6,
            Tough = 1,
            Rest = 1.2,
            Twist = 0,
            Joint = 0,
        },
        new GateTuning
        {
            Title = "Gate C",
            Worth = 500,
            Room = 1,
            Mercy = 1.1,
            KingHp = 1,
            Name = "C",
            Speed = 16,
            Level = 1.6,
            Hold = 3.2,
            Lives = 4,
            Pace = 1,
            Lead = 0.38,
            Window = 0.22,
            Beat = 0.15,
            Glint = true,
            First = 0.5,
            Tough = 1.1,
            Rest = 1,
            Twist = 0.1,
            Joint = 0.15,
        },
        new GateTuning
        {
            Title = "Gate B",
            Worth = 500,
            Room = 1,
            Mercy = 1.1,
            KingHp = 1,
            Name = "B",
            Speed = 18,
            Level = 2.2,
            Hold = 2.8,
            Lives = 4,
            Pace = 0.9,
            Lead = 0.34,
            Window = 0.19,
            Beat = 0.13,
            Glint = true,
            First = 0.42,
            Tough = 1.25,
            Rest = 0.8,
            Twist = 0.2,
            Joint = 0.35,
        },
        new GateTuning
        {
            Title = "Gate A",
            Worth = 500,
            Room = 1,
            Mercy = 1.1,
            KingHp = 1,
            Name = "A",
            Speed = 21,
            Level = 3,
            Hold = 2.5,
            Lives = 3,
            Pace = 0.77,
            Lead = 0.3,
            Window = 0.155,
            Beat = 0.12,
            Glint = false,
            First = 0.34,
            Tough = 1.45,
            Rest = 0.6,
            Twist = 0.35,
            Joint = 0.5,
        },
        new GateTuning
        {
            Title = "Gate S",
            Worth = 500,
            Room = 1,
            Mercy = 1.1,
            KingHp = 1,
            Name = "S",
            Speed = 25,
            Level = 3,
            Hold = 2.2,
            Lives = 3,
            Pace = 0.64,
            Lead = 0.265,
            Window = 0.13,
            Beat = 0.1,
            Glint = false,
            First = 0.25,
            Tough = 1.55,
            Rest = 0.3,
            Twist = 0.6,
            Joint = 0.8,
            NoHeal = true,
        },
    };
    static readonly double[] oldPay = { 1, 2, 3, 5, 8 };

    /// <summary>A hunter with nothing gained but everything owned, because the prototype has no levels, no forge and no closed gates.</summary>
    static SaveData Everything(int gate, int weapon)
    {
        var s = new SaveData
        {
            Gate = gate,
            Weapon = (Weapon)weapon,
            weapons = { "Hammer", "Hook" },
            moves = { "Sweep", "Shove" },
            carried = { "Sweep", "Shove" },
        };
        for (int i = 0; i < Tuning.Gates.Length; i++)
            s.Pays(i, 1);
        return s;
    }

    static int Main(string[] files)
    {
        Array.Copy(oldGates, Tuning.Gates, oldGates.Length);
        Array.Copy(oldPay, Tuning.PayTimes, oldPay.Length);
        Trials.HeavyHits.On = false; // the prototype never had it
        int bad = 0;
        foreach (var f in files)
            if (!Check(f))
                bad++;
        Console.WriteLine(bad == 0 ? $"All {files.Length} recordings match" : $"{bad} of {files.Length} recordings differ");
        return bad;
    }

    static bool Check(string file)
    {
        Session game = null;
        uint next = 0;
        int frame = 0;
        double worst = 0;
        bool ended = false;
        foreach (var line in File.ReadLines(file))
        {
            var a = line.Split(' ');
            string rest = line.Length > 2 ? line.Substring(2) : "";
            switch (a[0])
            {
                case "M":
                    game = new Session(Everything(int.Parse(a[1]), int.Parse(a[2])), new Look(Chance) { Aspect = 390.0 / 844 }, () => next)
                    {
                        Controls = { Width = 390 },
                        OnlyRealm = new PrototypeHall(),
                    };
                    game.PageChanged += () => ended = game.Page == Page.End;
                    seed = 5;
                    break;
                case "B":
                    next = seed = uint.Parse(a[1]);
                    game.StartRun();
                    break;
                case "G":
                    game.GoDeeper();
                    break;
                case "S":
                    game.Bank();
                    break;
                case "L":
                    game.Run.Health.Lives = int.Parse(a[1]);
                    break;
                case "P":
                    game.Controls.Press(int.Parse(a[1]), N(a[2]), N(a[3]), N(a[4]));
                    break;
                case "D":
                    game.Controls.Drag(int.Parse(a[1]), N(a[2]), N(a[3]), N(a[4]));
                    break;
                case "R":
                    game.Controls.Release(int.Parse(a[1]));
                    break;
                case "K":
                    game.Key(a[1][0]);
                    break;
                case "H":
                    game.Controls.HoldLeft = a[1] == "1";
                    game.Controls.HoldRight = a[2] == "1";
                    break;
                case "F":
                    game.Frame(N(a[1]));
                    frame++;
                    var s = game.Run ?? game.Demo;
                    // The brute and the king no longer fight the way they did in the prototype, so nothing can match from there on
                    if (s.Fight != null && s.Fight.Foes.Any(e => e.Presses))
                    {
                        Console.WriteLine(
                            $"{Path.GetFileName(file)}: {frame} frames match up to the first {(s.Fight.Boss != null ? "king" : "brute")}, largest difference {worst:0.0e0}"
                        );
                        return true;
                    }
                    var mine = new double[]
                    {
                        (int)s.Mode,
                        s.You.D,
                        s.You.X,
                        s.You.Y,
                        s.You.TargetX,
                        s.You.Speed,
                        s.You.UpSpeed,
                        s.Tally.Charge,
                        s.Tally.ChainLeft,
                        s.Moment.Freeze,
                        s.Health.Safe,
                        s.Health.Lives,
                        s.Tally.Chain,
                        s.Tally.Cuts,
                        s.Tally.Hits,
                        s.Tally.Blows,
                        s.Tally.Answered,
                        s.Tally.Combos,
                        s.Pot,
                        game.RedFlash * 0.35,
                    };
                    int last = mine.Length - 1; // the prototype's shapes and camera sit between the pot and the flash
                    for (int i = 0; i < mine.Length; i++)
                    {
                        double want = N(i < last ? a[i + 2] : a[a.Length - 1]),
                            off = Math.Abs(mine[i] - want) / Math.Max(1, Math.Abs(want));
                        worst = Math.Max(worst, off);
                        if (off > 1e-6)
                        {
                            Console.WriteLine(
                                $"{file}: frame {frame} (at {s.You.D:0.0} m, {s.Mode}), value {i} is {mine[i]}, the prototype has {want}"
                            );
                            return false;
                        }
                    }
                    break;
                case "T":
                    var said = JsonSerializer.Deserialize<string[]>(rest);
                    string hint = game.Hint?.Words ?? "",
                        call = game.Run != null ? game.Call ?? "" : "",
                        first = game.Run != null ? game.Run.FirstStrikeWords : "";
                    if (
                        hint != said[0]
                        || call != said[1]
                        || game.Run != null && game.Run.Active && game.Run.Fight == null && first != said[2]
                    )
                    {
                        Console.WriteLine(
                            $"{file}: frame {frame} says [{hint}|{call}|{first}], the prototype says [{string.Join("|", said)}]"
                        );
                        return false;
                    }
                    break;
                case "E":
                    var end = JsonSerializer.Deserialize<string[]>(rest);
                    var words = new EndWords(game.Run, game.Gain, game.Save);
                    if (!ended || words.Title != end[0] || words.Pay != end[1] || words.Story != end[2])
                    {
                        Console.WriteLine(
                            $"{file}: ends with [{words.Title}|{words.Pay}|{words.Story}], the prototype with [{string.Join("|", end)}]"
                        );
                        return false;
                    }
                    ended = false;
                    break;
            }
        }
        Console.WriteLine($"{Path.GetFileName(file)}: {frame} frames match, largest difference {worst:0.0e0}");
        return true;
    }
}
