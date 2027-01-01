using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using RealmRun;

/// <summary>
/// Looks over everything a hall is made of, then has a made-up good player run through each piece by itself, both ways round and at every gate
/// it can turn up in. It fails if a kind of thing has no drawing, a piece does not fit its length, or a piece hurts a good player too often.
/// dotnet run -c Release              every piece
/// dotnet run -c Release saws fork    only these
/// It says whether a piece is fair. Whether it is any fun is for somebody to play.
/// </summary>
static class HallTest
{
    const double dt = 1 / 60.0,
        Start = 40,
        Wall = 3.5, // where the hall ends, near enough
        TooMany = 0.5; // times hurt on one way through, for a good player
    const int tries = 24;
    static int wrong;

    static void Wrong(string what)
    {
        wrong++;
        Console.WriteLine("WRONG: " + what);
    }

    static int Main(string[] only)
    {
        Kinds();
        var pieces = Piece.All.Concat(Piece.Fights).ToList();
        foreach (var twice in pieces.GroupBy(p => p.Name).Where(g => g.Count() > 1))
            Wrong($"two pieces are called {twice.Key}");
        foreach (string name in only.Where(n => pieces.All(p => p.Name != n)))
            Wrong($"there is no piece called {name}");
        Console.WriteLine("piece        level  metres  cut   hurt a run, at each gate it can turn up in");
        foreach (var piece in pieces.Where(p => only.Length == 0 || only.Contains(p.Name)))
        {
            Fits(piece);
            Play(piece);
        }
        Console.WriteLine(wrong == 0 ? "all well" : $"{wrong} things are wrong");
        return wrong == 0 ? 0 : 1;
    }

    // Every kind of thing can be drawn
    static void Kinds()
    {
        var drawn = (IDictionary)typeof(Look).GetField("things", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
        foreach (var kind in typeof(Item).Assembly.GetTypes().Where(t => t.IsSubclassOf(typeof(Item)) && !t.IsAbstract))
            if (!drawn.Contains(kind))
                Wrong($"{kind.Name} is not in the list in Look.Things.cs, so the game would stop as it came into sight");
    }

    static Run Lay(Piece piece, int gate, Weapon weapon, uint seed, bool mirrored)
    {
        var run = new Run(gate, weapon, seed);
        run.Items.Clear();
        run.Pits.Clear();
        run.Decks.Clear();
        // the fights are stretched to the gate's speed, as Run.Hall.cs does
        double stretch = Piece.Fights.Contains(piece) ? Math.Max(0.8, run.Gate.Speed * 1.12 / 20) : 1;
        piece.Make(new Layer(run, mirrored, Start, stretch));
        run.Items = run.Items.OrderBy(i => i.D).ToList();
        run.First = 0;
        run.End = Start + piece.Length * stretch;
        return run;
    }

    static void Fits(Piece piece)
    {
        foreach (bool mirrored in new[] { false, true })
            Fits(piece, mirrored);
    }

    static bool Across(double from, double to) => from < to && from >= -Wall && to <= Wall;

    static void Fits(Piece piece, bool mirrored)
    {
        var run = Lay(piece, 0, Weapon.Sword, 1, mirrored);
        string way = mirrored ? " when it is mirrored" : "";
        foreach (var i in run.Items)
        {
            string what = $"{piece.Name}: the {i.GetType().Name} at {i.D - Start:0.#}";
            if (i.D < Start || i.D + i.Len > run.End)
                Wrong($"{what} is outside the piece, which is {piece.Length} long");
            if (
                Math.Abs(i.X) > Tuning.HalfWidth
                || i is Span s && !Across(s.From, s.To)
                || i is Saw w && (w.Swing < 0 || Math.Abs(w.Middle) + w.Swing > Wall)
            )
                Wrong($"{what} sticks out of the hall{way}");
            if (i is Mob m && (m.Home != m.X || m.Nerve == 0))
                Wrong($"{what} was never woken. If it has a Placed of its own, that has to call base.Placed(run)");
        }
        foreach (
            var (what, d, len, from, to) in run
                .Pits.Select(p => ("pit", p.D, p.Len, p.From, p.To))
                .Concat(run.Decks.Select(k => ("deck", k.D, k.Len, k.From, k.To)))
        )
        {
            if (d < Start || d + len > run.End)
                Wrong($"{piece.Name}: the {what} at {d - Start:0.#} reaches outside the piece");
            if (!Across(from, to))
                Wrong($"{piece.Name}: the {what} at {d - Start:0.#} sticks out of the hall{way}");
        }
        if (!run.Items.Exists(i => i is Mob))
            Wrong($"{piece.Name}: there is nobody to cut");
    }

    static void Play(Piece piece)
    {
        var good = new GateTest.Player
        {
            Name = "good",
            Slow = 0.08,
            Off = 0.03,
            Wrong = 0.05,
        };
        var gates = Enumerable.Range(0, Tuning.Gates.Length).Where(g => Turns(piece, Tuning.Gates[g].Level)).ToList();
        if (gates.Count == 0)
        {
            Wrong($"{piece.Name}: no gate is the right level for it, so nobody would ever see it");
            return;
        }
        var hurt = new int[gates.Count];
        int cut = 0,
            all = 0;
        Parallel.For(
            0,
            gates.Count * tries,
            n =>
            {
                int at = n / tries,
                    k = n % tries;
                var run = Lay(piece, gates[at], (Weapon)(k % 3), (uint)(k * 7919 + 13), k % 2 == 1);
                int most = run.Items.Count(i => i is Mob);
                var look = k < 4 ? new Look(new Random(k).NextDouble) : null; // drawing is slow, and it is the same every time
                var runner = new GateTest.Runner(good, k + 1);
                for (double clock = 0; run.D < run.End + 4 && clock < 60; clock += dt)
                {
                    runner.Play(run, clock);
                    run.Step(dt);
                    if (look != null)
                        Draw(piece, look, run);
                    // a lancer does charge through stone, and did so in the prototype: see docs/HALLS.md
                    foreach (var m in run.Items)
                        if (m is Mob && !(m is Lancer) && !m.Done && run.Items.Exists(i => i.Solid(m.X, m.D)))
                            Once($"{piece.Name}: a {m.GetType().Name} got inside a wall");
                    run.Events.Clear();
                    run.Lives = run.MaxLives;
                }
                lock (hurt)
                {
                    hurt[at] += run.Hits;
                    cut += run.Cuts;
                    all += most;
                }
            }
        );
        var often = gates.Select((g, i) => (gate: Tuning.Gates[g].Name, hurt: hurt[i] / (double)tries)).ToList();
        Console.WriteLine(
            $"{piece.Name, -12} {piece.Level, 4:0.0}  {piece.Length, 5}  {100.0 * cut / Math.Max(1, all), 3:0}%   {string.Join("  ", often.Select(o => $"{o.gate} {o.hurt:0.00}"))}"
        );
        foreach (var o in often.Where(o => o.hurt > TooMany))
            Wrong($"{piece.Name} hurts a good player {o.hurt:0.0} times a run at gate {o.gate}");
    }

    static void Draw(Piece piece, Look look, Run run)
    {
        try
        {
            look.Draw(run, dt);
        }
        catch (Exception e)
        {
            Once($"{piece.Name} cannot be drawn: {e.Message} {e.StackTrace?.Split('\n')[0].Trim()}");
        }
    }

    static readonly HashSet<string> told = new HashSet<string>();

    static void Once(string what)
    {
        lock (told)
            if (told.Add(what))
                Wrong(what);
    }

    // As in Run.Hall.cs: three stretches, each half a level harder
    static bool Turns(Piece piece, double gate) =>
        Enumerable
            .Range(0, 3)
            .Select(k => Math.Min(Tuning.Nastiest, gate + k * 0.5))
            .Any(level => piece.Level <= level && (Piece.Fights.Contains(piece) || piece.Level > level - 3));
}
