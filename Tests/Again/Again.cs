using System;
using System.Collections.Generic;
using System.Linq;
using RealmRun;

/// <summary>
/// Checks what happens from a fall until you run again: a thumb that is still fighting starts nothing, the first touch after it has rested
/// does and steers at once, and the screen says how close you were, what beat you and whether you never got that far. dotnet run -c Release.
/// </summary>
static class AgainTest
{
    const double Frame = 1 / 60.0;
    static int bad,
        all;

    static void Is<T>(string what, T got, T want)
    {
        all++;
        if (EqualityComparer<T>.Default.Equals(got, want))
            return;
        bad++;
        Console.WriteLine($"{what}: {got}, should be {want}");
    }

    static int Main()
    {
        Thumbs();
        HowClose();
        Advice();
        Won();
        Off();
        Console.WriteLine(bad == 0 ? $"All {all} checks are right" : $"{bad} of {all} checks are wrong");
        return bad;
    }

    static Session Begin(SaveData save = null, uint seed = 1)
    {
        var s = new Session(save ?? new SaveData(), new Look(new Random(1).NextDouble), () => seed++, () => 1000)
        {
            Controls = { Width = 390 },
            OnlyRealm = new StoneHall(),
        };
        s.StartRun();
        return s;
    }

    static void Pass(Session s, double seconds)
    {
        for (double t = 0; t < seconds - 1e-9; t += Frame)
            s.Frame(Frame);
    }

    static Arena King(Session s) => s.Run.Course.Items.OfType<Arena>().Last();

    // To the king, with this much of him left
    static Foe Meet(Session s, double left)
    {
        s.Run.You.D = King(s).D - 1;
        foreach (var i in s.Run.Course.Items)
            i.Done = !(i is Arena a && a.Boss);
        Pass(s, 0.2);
        var king = s.Run.Fight.Boss;
        king.Hp = king.MaxHp * left;
        return king;
    }

    // Takes the last life as soon as he runs on
    sealed class Trap : Item
    {
        public string Why;

        internal override void Meet(Run run, double away, double gap, double dt)
        {
            Done = true;
            run.Health.LoseLife(Why);
        }
    }

    static void Fall(Session s, string why = "You were cut. Parry it.")
    {
        s.Run.Health.Lives = 1;
        s.Run.Course.Items.Insert(s.Run.Course.First, new Trap { D = s.Run.You.D, Why = why });
        s.Frame(Frame);
    }

    // Stands there until the king has taken the last life. taps: for every cut, and too early, and nothing but a cut gets through to him
    static void FallToTheKing(Session s, bool taps = false)
    {
        s.Run.Health.Lives = 1;
        Attack tapped = null;
        for (double t = 0; t < 30 && s.Run.Active; t += Frame)
        {
            s.Frame(Frame);
            var a = s.Run.Fight.Attack;
            bool cut = a?.Now.Kind.CanParry == true;
            if (taps && !cut)
                s.Run.Health.Protect(0.1);
            if (taps && cut && a != tapped && a.Left < 0.4)
            {
                tapped = a;
                s.Run.Tap();
            }
        }
    }

    // Falls, and gives back how many seconds later a thumb that comes down every so often has started the next run
    static double StartedBy(double every, double from = 0, double most = 5)
    {
        var s = Begin();
        var run = s.Run;
        Fall(s);
        double next = from;
        for (double t = 0; t < most; t += Frame)
        {
            if (t >= next)
            {
                s.Press(1, 200, 700, t * 1000);
                s.Controls.Release(1);
                next += every;
            }
            if (s.Run != run)
                return t;
            s.Frame(Frame);
        }
        return most;
    }

    static void Thumbs()
    {
        for (double every = 0.08; every < 0.44; every += 0.02)
            Is($"a thumb that hits every {every:0.00} s starts nothing for nearly two seconds", StartedBy(every) > 1.9, true);
        Is("but it does in the end", StartedBy(0.15) < 2.3, true);
        Is("nor does one tap too soon", StartedBy(99, from: 0.95), 5);
        for (double at = 1.1; at < 3; at += 0.3)
            Is($"one tap after {at:0.0} s does", Math.Abs(StartedBy(99, from: at) - at) < 2 * Frame, true);

        var s = Begin();
        s.Press(1, 200, 700, 0); // steers as he falls, and is never lifted
        var run = s.Run;
        Fall(s);
        Pass(s, 2);
        s.Controls.Drag(1, 300, 700, 2000);
        Is("a thumb that stays down starts nothing", s.Run == run, true);
        s.Controls.Release(1);
        s.Press(1, 200, 700, 2100);
        Is("one tap and he runs", s.Run != run && s.Page == Page.Playing && s.Defeat == null, true);
        Pass(s, Frame);
        s.Controls.Drag(1, 260, 700, 2120);
        Is("and the same thumb steers", s.Run.You.TargetX > 1, true);
        Is("with all his lives", s.Run.Health.Lives, s.Run.Health.Max);

        s = Begin();
        Fall(s);
        Pass(s, 1.1);
        run = s.Run;
        s.Key('x');
        Is("space runs again", s.Run != run && s.Run.You.Grounded, true);
    }

    static void HowClose()
    {
        var save = new SaveData();
        var s = Begin(save);
        s.Run.You.D = s.Run.Course.End * 0.305;
        Fall(s);
        Pass(s, 1.1);
        Is("on the road", s.Defeat.Close, "30% of the way");
        Is("the first time is no record", s.Defeat.Record, false);
        Is("kept", save.Reached(0), 30);
        s.StartRun();
        s.Run.You.D = s.Run.Course.End * 0.2;
        Fall(s);
        Pass(s, 1.1);
        Is("less far", $"{s.Defeat.Close} {s.Defeat.Record} {save.Reached(0)}", "20% of the way False 30");
        s.StartRun();
        Is("where the best mark stands", s.Furthest, 30);
        Meet(s, 0.345);
        FallToTheKing(s);
        Pass(s, 1.1);
        Is("the king", $"{s.Defeat.Close} {s.Defeat.Record} {save.Reached(0)}", "35% left True 165");
        s.StartRun();
        Meet(s, 0.0001);
        FallToTheKing(s);
        Pass(s, 1.1);
        Is("a hair's breadth", $"{s.Defeat.Close} {s.Defeat.Record}", "1% left True");
        save.Pays(0, 100);
        s.StartRun();
        Meet(s, 0.00001);
        FallToTheKing(s);
        Pass(s, 1.1);
        Is("nothing is a record where the king has fallen", $"{s.Defeat.Record} {save.Reached(0)}", $"False {Reach.All}");
    }

    // In the king's second stage, where he mixes his blows. Taps too early for every cut, and only what comes right after one and cannot be
    // parried gets through to him
    static string AfterCutsThatMissed(uint seed)
    {
        var s = Begin(seed: seed);
        Meet(s, 0.6).Stage = 1;
        s.Run.Health.Lives = 1;
        Blow tapped = null;
        for (double t = 0; t < 30 && s.Run.Active; t += Frame)
        {
            var a = s.Run.Fight.Attack;
            bool cut = a?.Now.Kind.CanParry == true;
            if (cut || a == null || a.Index == 0 || a.Blows[a.Index - 1] != tapped)
                s.Run.Health.Protect(0.1);
            if (cut && a.Now != tapped && a.Left < 0.4)
            {
                tapped = a.Now;
                s.Run.Tap();
            }
            s.Frame(Frame);
        }
        if (s.Run.Active)
            return null;
        Pass(s, 1.1);
        return s.Defeat.Better;
    }

    static Defeat After(Action<Session> what)
    {
        var s = Begin();
        what(s);
        Pass(s, 1.1);
        return s.Defeat;
    }

    static void Advice()
    {
        var d = After(s => Fall(s, "You ran onto spikes. Flick up to jump them."));
        Is("what it was and what to do", $"{d.Cause}|{d.Better}", "You ran onto spikes|Flick up to jump them.");
        d = After(s => Fall(s, "You ran into a saw."));
        Is("nothing to say about it", $"{d.Cause}|{d.Better}", "You ran into a saw|Look further ahead.");
        d = After(s =>
        {
            s.Run.Pot = 750;
            Fall(s);
        });
        Is("the coins are gone", d.Better, "Parry it. You lost 750 coins.");
        d = After(s =>
        {
            Meet(s, 1);
            FallToTheKing(s);
        });
        Is("no tap at all", d.Better.StartsWith("You tapped"), false);
        d = After(s =>
        {
            Meet(s, 1);
            FallToTheKing(s, taps: true);
        });
        Is("too early", $"{d.Cause}|{d.Better}", "You were cut|You tapped too early. Wait until the blow lands.");
        d = After(s =>
        {
            s.Run.Moment.Add(new GameEvent { Kind = EventKind.Early });
            Fall(s, "You ran into a saw.");
        });
        Is("a saw on the run has nothing to do with tapping", d.Better, "Look further ahead.");
        var others = Enumerable.Range(1, 20).Select(i => AfterCutsThatMissed((uint)i)).Where(b => b != null).ToList();
        Is("some fell to what nobody can parry", others.Count > 5, true);
        Is("and are not told about their tap", others.Count(b => b.StartsWith("You tapped")), 0);
    }

    /// <summary>hammers: his thumb goes on fighting after the king is down.</summary>
    static Session Win(bool hammers)
    {
        var s = Begin();
        var king = Meet(s, 1);
        var fighter = new GateTest.Fighter(new GateTest.Player { Name = "good", Slow = 0.08 }, 1);
        for (double t = 0; t < 60 && s.Page != Page.End; t += Frame)
        {
            if (s.Run.Active)
            {
                s.Run.Health.Lives = s.Run.Health.Max;
                king.Hp = Math.Min(king.Hp, king.Floor + 1);
                king.Guard = Math.Min(king.Guard, 1);
                fighter.Play(s.Run, t);
            }
            else if (hammers)
                s.Press(1, 200, 700, t * 1000);
            s.Frame(Frame);
        }
        Is("won", s.Page == Page.End && s.Run.Mode == Mode.Win, true);
        return s;
    }

    static void Won()
    {
        var s = Win(false);
        Is("a win is no defeat", s.Defeat, null);
        Is("and its buttons listen at once to a thumb that rested", s.Listens, true);
        var run = s.Run;
        s.Press(1, 200, 300, 0);
        Is("but a touch beside them does nothing", s.Run == run && s.Page == Page.End, true);
        Is("as far as you can get", s.Save.Reached(0), Reach.All);

        s = Win(true);
        for (double t = 0; t < 1.9; t += Frame)
        {
            s.Press(1, 200, 700, t * 1000);
            s.Frame(Frame);
        }
        Is("a thumb that still fights chooses nothing", s.Listens, false);
        Pass(s, 1);
        Is("until it has rested", s.Listens, true);
    }

    static void Off()
    {
        Trials.OneMoreGo.On = false;
        var s = Begin();
        var run = s.Run;
        Fall(s);
        Pass(s, 3);
        s.Press(1, 200, 700, 0);
        s.Key('x');
        Is("without it", $"{s.Page} {s.Run == run} {s.Defeat == null} {s.Listens} {s.Save.reached.all.Count}", "End True True True 0");
        Trials.OneMoreGo.On = true;
    }
}
