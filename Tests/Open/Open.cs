using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using RealmRun;

/// <summary>
/// A road without walls and creatures that fly, in a realm that is only here. Made-up players run every gate of it, one who plays well and one
/// with his thumbs everywhere, and every frame is held against the rules: nobody runs on a wall that is not there or falls off the side, flyers
/// cross the gaps and stay up until they are beaten, and then they come down. And it plays just like the same road with walls beside it.
/// dotnet run -c Release
/// </summary>
static class OpenTest
{
    const double dt = 1 / 60.0;
    const int most = 200; // seconds of a run
    static readonly int[] rates = { 30, 60, 120 }; // frames a second
    static readonly Findings findings = new Findings();
    static readonly Ledge ledge = new Ledge();

    static int Main()
    {
        Parallel.For(0, Tuning.Gates.Length, Courses);
        var plays =
            from gate in Enumerable.Range(0, Tuning.Gates.Length)
            from seed in Enumerable.Range(1, 4)
            from rate in rates
            select (gate, seed, rate);
        Parallel.ForEach(plays, p => Play(p.gate, (uint)p.seed, p.seed > 2, 1.0 / p.rate));
        var falls = new Falls(findings, ledge);
        var cuts = from gate in Enumerable.Range(0, Tuning.Gates.Length) from rate in rates select (gate, rate);
        Parallel.ForEach(cuts, c => falls.Play(c.gate, 1.0 / c.rate));
        GapHints.Check(findings, ledge, new WalledIn(ledge));
        MidLeap.Check(findings);
        Flock.Check(findings, ledge);
        Aloft.Check(findings, ledge);
        Parallel.For(0, Tuning.Gates.Length, gate => LikeWalls(gate));
        Grabs();
        findings.Expect(
            "pushed past the edge in the air",
            "gull over a gap",
            "gull cut",
            "gull cried",
            "gull hit you",
            "gull hint",
            "gull cut where the floor changes",
            "you at the very edge of a gap",
            "edge of the road",
            "king's guard broken in his leap",
            "king killed after his leap",
            "slam from the side",
            "slam of a mate after a wave",
            "slam out of a leap",
            "Parry in the air",
            "Clash in the air",
            "Hit in the air",
            "Break in the air",
            "Slash in the air",
            "Combo in the air",
            "Kill in the air",
            "Clash over a gap",
            "chips of a Hit",
            "chips of a Break",
            "chips of a Slash",
            "chips of a Combo",
            "chips of a Kill",
            "flyer hit",
            "wave from a flyer",
            "flyer struck in a duel",
            "flyer picked for a duel",
            "you fell in a gap",
            "Harpy beaten",
            "Roc beaten",
            "Gull fell and lay there",
            "Gull fell into a gap",
            "Harpy fell and lay there",
            "Roc fell and lay there",
            "walker thrown over the edge",
            "debris over the edge",
            "gate won",
            "wall grabbed where there is one"
        );
        Console.WriteLine(findings.Wrongs == 0 ? "all well" : $"{findings.Wrongs} things are wrong");
        return findings.Wrongs == 0 ? 0 : 1;
    }

    // Nothing on the road asks for a wall, and that is all that is missing
    static void Courses(int gate)
    {
        for (uint seed = 1; seed <= 40; seed++)
        {
            var course = new Run(gate, Weapon.Sword, seed, null, ledge).Course;
            if (seed <= 3)
                for (double d = seed * 0.37; d < course.End; d += 80)
                    Rims.Check(findings, course, d);
            foreach (var i in course.Items.Where(i => i is Climber))
                findings.Wrong($"a {i.GetType().Name} hangs on a wall that is not there");
            if (course.Pits.Exists(p => p.To - p.From > 6 && p.Len > 10 && !course.Decks.Exists(k => k.D > p.D && k.D < p.D + 10)))
                findings.Wrong("there is a gap too long to jump, and no wall to get over it");
        }
        foreach (var piece in LedgePieces.All.Concat(Ledge.Borrowed))
        {
            bool climbs = new[] { LedgePieces.Abyss.Name, "chasm", "ledge", "bigChasm", "stepping", "longDrop" }.Contains(piece.Name);
            if (piece.NeedsWall(Tuning.Gates[gate].Speed) != climbs)
                findings.Wrong($"{piece.Name} {(climbs ? "needs a wall, and is" : "needs no wall, and is not")} let in");
        }
    }

    // ---------- Whole runs ----------
    static void Play(int gate, uint seed, bool wild, double dt)
    {
        var session = Stage.Set(gate, ledge, seed);
        var look = session.Look;
        var hearing = new Hearing(session, (int)seed);
        var happened = new List<GameEvent>();
        session.Happened += happened.Add;
        var run = session.Run;
        var player = new GateTest.Player
        {
            Name = "good",
            Slow = 0.08,
            Off = 0.03,
            Wrong = 0.05,
        };
        var runner = new GateTest.Runner(player, (int)seed);
        var fighter = new GateTest.Fighter(player, (int)seed);
        var dice = new Random((int)seed * 31 + gate);
        var corpses = new Corpses(findings);
        var gulls = new Dictionary<Gull, double>();
        double clock = 0;
        while (clock < most && session.Page == Page.Playing)
        {
            foreach (var g in run.Course.Items.OfType<Gull>().Where(g => !g.Done))
                gulls[g] = g.D;
            if (run.Active && run.Fight != null)
                fighter.Play(run, clock);
            else if (run.Active && !wild)
                runner.Play(run, clock);
            else if (run.Active)
                Thumbs(run, dice, dt * 60);
            run.Health.Lives = 50;
            happened.Clear();
            session.Frame(dt);
            clock += dt;
            hearing.Frame(dt, 0, clock, s => true);
            if (hearing.Ears.Plays.Any(p => p.Cue == Cues.Charge))
                findings.Saw("gull cried");
            hearing.Ears.Plays.Clear();
            hearing.Conductor.Band.Starts.Clear();
            Road(run, happened);
            Feet(run, look);
            Flying(run, happened, gulls);
            if (session.Hint?.Words == Gull.Warning.Words)
                findings.Saw("gull hint");
            if (session.Hint != null && session.Hint.Words.Contains("wall"))
                findings.Wrong($"a hint asks for a wall: {session.Hint.Words}");
            corpses.Watch(run, look);
            if (look.Pen.Models.Any(m => (m.Part == Parts.Puff || m.Part == Parts.Gem) && m.Place.Apply(0, 0, 0).Y < -0.3))
                findings.Saw("debris over the edge");
        }
        if (run.Mode == Mode.Win)
            findings.Saw("gate won");
        else
            findings.Wrong($"nobody got to the end of gate {run.Gate.Name}, seed {seed}: {run.Mode} at {run.You.D:0}");
    }

    // often: how many sixtieths of a second it is since the last time
    static void Thumbs(Run run, Random dice, double often)
    {
        if (dice.NextDouble() < 0.03 * often)
            run.You.TargetX = dice.NextDouble() * 12 - 6;
        double act = dice.NextDouble() / often;
        if (act < 0.03)
            run.Jump();
        else if (act < 0.04)
            run.Slide();
        else if (act < 0.08)
            run.Tap();
    }

    // You stay on the road, and only a gap in it takes you down
    static void Road(Run run, List<GameEvent> happened)
    {
        var you = run.You;
        if (you.Wall != 0 || happened.Exists(e => e.Kind == EventKind.Wall || e.Kind == EventKind.Kick))
            findings.Wrong("you run on a wall that is not there");
        if (Math.Abs(you.X) > Tuning.HalfWidth + 1e-9)
            findings.Wrong($"you are {you.X:0.00} to the side, past the edge");
        if (!you.Grounded && Math.Abs(you.TargetX) > Tuning.HalfWidth + 0.2 && Math.Abs(you.X) > Tuning.HalfWidth - 0.01)
            findings.Saw("pushed past the edge in the air");
        bool gap =
            run.Course.Pits.Exists(p => you.D > p.D - 1 && you.D < p.D + p.Len + 2.5 && you.X > p.From - 0.5 && you.X < p.To + 0.5)
            || run.Course.Decks.Exists(k => you.D > k.D && you.D < k.D + k.Len + 2.5 && you.X > k.From - 0.2 && you.X < k.To + 0.2); // whoever gets inside a platform falls through the floor, in any realm
        if (you.Y < -0.01 && !gap && !you.Carried)
            findings.Wrong($"you are {you.Y:0.0} high with the road under you");
        if (happened.Exists(e => e.Kind == EventKind.Hurt && e.Why.Contains("pit")))
        {
            findings.Saw("you fell in a gap");
            if (!gap)
                findings.Wrong("you fell where there is no gap");
        }
    }

    // The picture has the same floor under you as the rules
    static void Feet(Run run, Look look)
    {
        double floor = run.Course.FloorWithin(run.You.X, run.You.D);
        foreach (var you in look.Cast.Where(f => f.Role == Roles.Hero && f.Floor != floor))
            findings.Wrong($"the rules have your floor at {floor:0.0}, and the picture at {you.Floor:0.0}");
        if (floor == Course.Bottomless && Math.Abs(run.You.X) == Tuning.HalfWidth)
            findings.Saw("you at the very edge of a gap");
    }

    // was: where each gull was a tick ago
    static void Flying(Run run, List<GameEvent> happened, Dictionary<Gull, double> was)
    {
        foreach (var g in was.Keys.ToList())
        {
            double floor = run.Course.FloorAt(g.X, g.D);
            if (g.Done)
            {
                bool cut = happened.Exists(e => e.Mob == g),
                    hit = happened.Exists(e => e.Kind == EventKind.Hurt && e.Why.Contains("gull"));
                findings.Saw(cut ? "gull cut" : "gull hit you");
                if (!cut && !hit)
                    findings.Wrong("a gull is gone, and nobody touched it");
                if (hit && !cut && g.Since < Gull.Cries)
                    findings.Wrong("a gull hits you without a warning");
                was.Remove(g);
                continue;
            }
            if (g.Since == 0 && !new[] { 0, LedgePieces.Low, LedgePieces.Terrace }.Any(y => Math.Abs(g.Y - Gull.High - y) < 1e-9))
                findings.Wrong($"a gull flies {g.Y:0.0} high before it swoops");
            if (floor > g.Y)
                findings.Wrong("a gull flies through the side of a platform");
            if (floor == Course.Bottomless && g.D < was[g])
                findings.Saw("gull over a gap");
            was[g] = g.D;
        }
        var waiting = run.Course.Items.OfType<Arena>().Where(a => a.D > run.You.D - 1).SelectMany(a => a.Foes);
        foreach (var e in waiting)
            if (!e.Dead && e.Y < e.Flies - 1e-9)
                findings.Wrong($"a {e.GetType().Name} is {e.Y:0.0} high, and it flies at {e.Flies}");
        foreach (var e in happened.Where(e => e.Kind == EventKind.Kill && e.Foe.Flies > 0))
            findings.Saw($"{e.Foe.GetType().Name} beaten");
    }

    // ---------- Against the same road with walls ----------
    // As long as nobody reaches for a wall, it makes no difference that there is none
    static void LikeWalls(int gate)
    {
        for (uint seed = 1; seed <= 3; seed++)
        {
            var two = new[] { ledge, (Realm)new WalledIn(ledge) }.Select(r => new Run(gate, Weapon.Sword, seed, null, r)).ToArray();
            var dice = new Random((int)seed + gate);
            var fighters = two.Select(_ => new GateTest.Fighter(new GateTest.Player { Off = 0.03, Wrong = 0.05 }, 5)).ToArray();
            for (int n = 0; n * dt < most && two[0].Active; n++)
            {
                double x = dice.NextDouble() * 6.6 - 3.3,
                    act = dice.NextDouble(),
                    steer = dice.NextDouble();
                for (int i = 0; i < 2; i++)
                {
                    var run = two[i];
                    if (run.Fight != null)
                        fighters[i].Play(run, n * dt);
                    else
                    {
                        if (steer < 0.04)
                            run.You.TargetX = x;
                        if (act < 0.02)
                            run.Jump();
                        else if (act < 0.035)
                            run.Slide();
                        else if (act < 0.07)
                            run.Tap();
                    }
                    run.Health.Lives = 50;
                    run.Step(dt);
                    run.Moment.Events.Clear();
                }
                if (State(two[0]) == State(two[1]))
                    continue;
                findings.Wrong($"gate {two[0].Gate.Name}, {n * dt:0.0} seconds in, it plays differently from the same road with walls");
                break;
            }
            if (two[0].Mode != Mode.Win)
                findings.Wrong($"gate {two[0].Gate.Name} beside one with walls was not played to the end");
        }
    }

    static (double, double, double, double, int, int, double) State(Run r) =>
        (r.You.D, r.You.X, r.You.Y, r.You.Speed, r.Tally.Hits, r.Tally.Cuts, r.Fight?.Foes.Sum(f => f.Hp + f.X + f.Y + f.Z) ?? 0);

    // The same push that does nothing at an edge takes hold of a wall
    static void Grabs()
    {
        foreach (var realm in new Realm[] { ledge, new WalledIn(ledge) })
        {
            var run = new Run(0, Weapon.Sword, 3, null, realm);
            run.Course.Items.Clear();
            run.Course.Pits.Clear();
            run.You.TargetX = 5;
            for (int n = 0; n < 90; n++)
            {
                if (n == 40)
                    run.Jump();
                run.Step(dt);
                if (run.You.Wall != 0)
                    findings.Saw(realm.Walled ? "wall grabbed where there is one" : "wall grabbed where there is none");
            }
            if (!realm.Walled && !FallsAt(run, 5) | !FallsAt(run, -5))
                findings.Wrong("you can run over a gap along its side");
            if (Math.Abs(Math.Abs(run.You.X) - Tuning.HalfWidth) > 1e-9)
                findings.Wrong($"pushed to the side you end up at {run.You.X:0.00}, and not at the edge");
        }
    }

    // Whether a gap from side to side takes you down when you keep to one side of it
    static bool FallsAt(Run run, double x)
    {
        run.You.TargetX = x;
        for (int n = 0; n < 60; n++)
            run.Step(dt);
        int hits = run.Tally.Hits;
        run.Course.Pits.Add(
            new Pit
            {
                D = run.You.D + 5,
                From = -Tuning.HalfWidth,
                To = Tuning.HalfWidth,
                Len = 20,
            }
        );
        for (int n = 0; n < 200; n++)
            run.Step(dt);
        return run.Tally.Hits > hits;
    }
}
