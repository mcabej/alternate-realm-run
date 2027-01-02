using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using RealmRun;

/// <summary>
/// Looks over everything each realm is made of, then has a made-up good player run through each piece by itself, both ways round and at every gate
/// it can turn up in. It fails if a kind of thing has no drawing, a piece does not fit its length, a trap hurts nobody
/// or is kept from a player who never met it,
/// or a piece hurts a good player too often.
/// dotnet run -c Release              every piece
/// dotnet run -c Release saws fork    only these
/// dotnet run -c Release StoneHall    only this realm
/// It says whether a piece is fair. Whether it is any fun is for somebody to play.
/// </summary>
static class HallTest
{
    const double dt = 1 / 60.0,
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
        var realms = Realms
            .All.Where(r => only.Length == 0 || only.Contains(r.GetType().Name) || Pieces(r).Any(p => only.Contains(p.Name)))
            .ToList();
        foreach (string name in only.Where(n => !Realms.All.Any(r => r.GetType().Name == n || Pieces(r).Any(p => p.Name == n))))
            Wrong($"there is no realm or piece called {name}");
        Listed();
        if (Realms.All.All(Apart))
            Kinds();
        if (only.Length == 0)
            foreach (string trap in Careless.Harmless(Realms.All.First(r => r is StoneHall)))
                Wrong($"{trap} hurts nobody, not even somebody who runs straight into it");
        if (only.Length == 0)
            foreach (string what in NewFirst.Wrong(Realms.All.First(r => r is StoneHall)))
                Wrong(what);
        foreach (var realm in realms)
            Check(realm, only.Contains(realm.GetType().Name) ? new string[0] : only);
        Console.WriteLine(wrong == 0 ? "all well" : $"{wrong} things are wrong");
        return wrong == 0 ? 0 : 1;
    }

    static IEnumerable<Piece> Pieces(Realm realm) => realm.Kit.AllPieces;

    static void Check(Realm realm, string[] only)
    {
        string called = realm.GetType().Name;
        if (!Apart(realm))
            return;
        Lit(realm);
        foreach (var twice in Pieces(realm).GroupBy(p => p.Name).Where(g => g.Count() > 1))
            Wrong($"two pieces of {called} are called {twice.Key}");
        for (int tier = 0; tier < Tuning.Gates.Length; tier++)
        for (uint seed = 1; seed <= 20; seed++)
            Drawn(new Run(tier, Weapon.Sword, seed, null, realm));
        Console.WriteLine($"{called}\npiece        level  metres  cut   hurt a run, at each gate it can turn up in");
        foreach (var piece in Pieces(realm).Where(p => only.Length == 0 || only.Contains(p.Name)))
        {
            Fits(realm, piece);
            Play(realm, piece);
        }
    }

    static IEnumerable<Type> Real<T>() => typeof(T).Assembly.GetTypes().Where(t => t.IsSubclassOf(typeof(T)) && !t.IsAbstract);

    // A realm that is not found would never be checked, and a gate has to lead somewhere
    static void Listed()
    {
        foreach (var realm in Real<Realm>().Where(t => !t.IsSubclassOf(typeof(Inside)) && Realms.All.All(r => r.GetType() != t)))
            Wrong(
                $"{realm.Name} is not in Realms.All: it has to be a public class of its own, with a public constructor that takes nothing"
            );
        for (int tier = 0; tier < Tuning.Gates.Length; tier++)
        {
            var there = Realms.All.Where(r => r.LiesBehind(tier)).Select(r => r.GetType().Name).ToList();
            if (there.Count != 1)
                Wrong(
                    $"gate {Tuning.Gates[tier].Name} has to have one realm that LiesBehind it, and it has {there.Count} ({string.Join(", ", there)})"
                );
        }
    }

    // Only one class draws each kind of thing
    static bool Apart(Realm realm)
    {
        var scenery = realm.Dress(new Course());
        var kinds = realm.Cast.Where(c => c?.Look != null).Select(c => c.Look.Of).ToList();
        var twice = kinds.GroupBy(k => k).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        var also = kinds.Where(k => scenery.Things.For(k) != null).ToList();
        foreach (var kind in twice)
            Once($"two creatures in the Cast of {realm.GetType().Name} say how a {kind.Name} is drawn");
        foreach (var kind in also)
            Once($"{scenery.GetType().Name} says how a {kind.Name} is drawn, and so does a creature in the Cast of {realm.GetType().Name}");
        return twice.Count + also.Count == 0;
    }

    // Every kind of thing can be drawn somewhere
    static void Kinds()
    {
        var dressed = Realms.All.Select(r => (Realm: r, Scenery: r.Dress(new Course()))).ToList();
        foreach (var kind in Real<Item>())
            if (dressed.All(r => new Look().LookOf(r.Realm, r.Scenery, kind) == null))
                Wrong($"no realm can draw a {kind.Name}");
    }

    static void Drawn(Run run)
    {
        var scenery = run.Realm.Dress(run.Course);
        foreach (
            var kind in run.Course.Items.Select(i => i.GetType()).Distinct().Where(k => new Look().LookOf(run.Realm, scenery, k) == null)
        )
            Once(
                $"{run.Realm.GetType().Name} cannot draw a {kind.Name}, so the game would stop as it came into sight: its Creature is not in the Cast, or it is a danger the Scenery does not draw"
            );
    }

    static void Lit(Realm realm)
    {
        for (int tier = 0; tier < Tuning.Gates.Length; tier++)
            if (realm.Light(tier) == null)
                Wrong($"{realm.GetType().Name} has no light for gate {Tuning.Gates[tier].Name}");
    }

    static Run Lay(Realm realm, Piece piece, int gate, Weapon weapon, uint seed, bool mirrored)
    {
        var run = new Run(gate, weapon, seed, null, new OnePiece(realm, piece, mirrored));
        return run;
    }

    static void Fits(Realm realm, Piece piece)
    {
        foreach (bool mirrored in new[] { false, true })
            Fits(realm, piece, mirrored);
    }

    static bool Across(double from, double to) => from < to && from >= -Wall && to <= Wall;

    static void Fits(Realm realm, Piece piece, bool mirrored)
    {
        var run = Lay(realm, piece, 0, Weapon.Sword, 1, mirrored);
        Drawn(run);
        string way = mirrored ? " when it is mirrored" : "";
        foreach (var i in run.Course.Items)
        {
            string what = $"{piece.Name}: the {i.GetType().Name} at {i.D - OnePiece.Start:0.#}";
            if (i.D < OnePiece.Start || i.D + i.Len > run.Course.End)
                Wrong($"{what} is outside the piece, which is {piece.Length} long");
            if (
                Math.Abs(i.X) > Tuning.HalfWidth
                || i is Span s && !Across(s.From, s.To)
                || i is Saw w && (w.Swing < 0 || Math.Abs(w.Middle) + w.Swing > Wall)
            )
                Wrong($"{what} sticks out of the course{way}");
        }
        foreach (
            var (what, d, len, from, to) in run
                .Course.Pits.Select(p => ("pit", p.D, p.Len, p.From, p.To))
                .Concat(run.Course.Decks.Select(k => ("deck", k.D, k.Len, k.From, k.To)))
        )
        {
            if (d < OnePiece.Start || d + len > run.Course.End)
                Wrong($"{piece.Name}: the {what} at {d - OnePiece.Start:0.#} reaches outside the piece");
            if (!Across(from, to))
                Wrong($"{piece.Name}: the {what} at {d - OnePiece.Start:0.#} sticks out of the course{way}");
        }
        if (!run.Course.Items.Exists(i => i is Mob))
            Wrong($"{piece.Name}: there is nobody to cut");
    }

    static void Play(Realm realm, Piece piece)
    {
        var good = new GateTest.Player
        {
            Name = "good",
            Slow = 0.08,
            Off = 0.03,
            Wrong = 0.05,
        };
        var gates = Enumerable
            .Range(0, Tuning.Gates.Length)
            .Where(g => CourseBuilder.Meets(realm.Kit, realm.Walled, piece, Tuning.Gates[g]))
            .ToList();
        if (gates.Count == 0)
        {
            Wrong(
                $"{piece.Name}: nobody would ever see it. No gate is the right level for it, or it needs a wall and {realm.GetType().Name} has none"
            );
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
                var run = Lay(realm, piece, gates[at], (Weapon)(k % 3), (uint)(k * 7919 + 13), k % 2 == 1);
                int most = run.Course.Items.Count(i => i is Mob);
                var look = k < 4 ? new Look(new Random(k).NextDouble) : null; // drawing is slow, and it is the same every time
                var strikes = new Strikes();
                var runner = new GateTest.Runner(good, k + 1);
                for (double clock = 0; run.You.D < run.Course.End + 4 && clock < 60; clock += dt)
                {
                    runner.Play(run, clock);
                    run.Step(dt);
                    if (look != null)
                    {
                        Draw(piece, look, run);
                        foreach (string odd in strikes.See(run, look))
                            Once($"{piece.Name}: {odd}");
                    }
                    // stone does not stop a lancer
                    foreach (var m in run.Course.Items)
                        if (m is Mob && !(m is Lancer) && !m.Done && run.Course.Items.Exists(i => i.Solid(m.X, m.D)))
                            Once($"{piece.Name}: a {m.GetType().Name} got inside a wall");
                    run.Moment.Events.Clear();
                    run.Health.Lives = run.Health.Max;
                }
                lock (hurt)
                {
                    hurt[at] += run.Tally.Hits;
                    cut += run.Tally.Cuts;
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
}
