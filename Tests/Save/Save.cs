using System;
using System.Collections.Generic;
using System.Linq;
using RealmRun;

/// <summary>
/// Checks what is kept between plays and what the base hears: old saves, damaged ones, names a later version added, paying, the report of
/// a gate, and time going by. dotnet run -c Release. It fails if anything is off.
/// </summary>
static class SaveTest
{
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

    static string List(IEnumerable<string> names) => string.Join(" ", names);

    static int Main()
    {
        OldOnes();
        Damaged();
        Later();
        Paying();
        Time();
        Gates();
        Console.WriteLine(bad == 0 ? $"All {all} checks are right" : $"{bad} of {all} checks are wrong");
        return bad;
    }

    static void OldOnes()
    {
        var s = new OldSave
        {
            coins = 4321,
            gate = 3,
            weapon = 2,
            paid = new[] { 500, 600, 800, 0, 0, 0, 0 },
            xp = 30 * 9 * 8,
            strength = 3,
            vitality = 4,
            senses = 1,
            weapons = { 2 },
            moves = { 2, 4 },
            carried = new List<int> { 4, 0, 2 },
            musicOff = true,
            known =
            {
                new SaveData.Lesson { name = "steer", times = 2 },
            },
        }.Bring();
        Is("coins", s.Coins, 4321);
        Is("gate", s.gate, "A");
        Is("in hand", s.Weapon, Weapon.Hook);
        Is("weapons", List(s.weapons), "Sword Hook");
        Is("moves", List(s.moves), "Flurry Launcher Sweep Sunder");
        Is("carried", List(s.carried), "Sunder Flurry Sweep");
        Is("best pay", $"{s.Paid(0)} {s.Paid(1)} {s.Paid(2)} {s.Paid(3)}", "500 600 800 0");
        Is("how far", $"{s.Reached(0)} {s.Reached(3)}", $"{Reach.All} 0");
        Is("rank", s.Rank, 2);
        Is("level", s.Level, 9);
        Is("points", s.Points, 0);
        Is("stats", $"{s.strength} {s.vitality} {s.senses}", "3 4 1");
        Is("music off", s.musicOff, true);
        Is("sound off", s.soundOff, false);
        Is("hints", s.Known("steer"), 2);
        Is("version", s.version, SaveData.Latest);
        var h = s.MakeHunter();
        Is("into a run", string.Join(" ", h.Moves), "Sunder Flurry Sweep");
        Is("lives", h.ExtraLives, 1);
        // From before there were seven gates, and one where everything is missing or wrong
        Is(
            "five gates",
            new OldSave { paid = new[] { 300, 0, 0, 0, 0 }, gate = 1 }
                .Bring()
                .Gate,
            1
        );
        s = new OldSave
        {
            coins = -5,
            gate = 99,
            weapon = -1,
            paid = null,
            known = null,
            weapons = null,
            moves = new List<int> { 77, -3 },
            carried = null,
        }.Bring();
        Is(
            "broken old save",
            $"{s.Coins} {s.gate} {s.weapon} {List(s.weapons)} {List(s.moves)} {List(s.carried)}",
            "0 D Sword Sword Flurry Launcher Flurry"
        );
        Is("a new player is the same either way", Words(new OldSave().Bring()), Words(new SaveData()));
    }

    static string Words(SaveData s) =>
        $"{s.Coins} {s.gate} {s.weapon} {s.Rank} {s.Level} {List(s.weapons)} {List(s.moves)} {List(s.carried)}";

    static void Damaged()
    {
        var s = new SaveData
        {
            version = 0,
            wallet = null,
            best = null,
            reached = null,
            known = null,
            weapons = null,
            moves = null,
            carried = null,
            clothes = null,
            worn = null,
            recruits = null,
            gate = null,
            weapon = null,
            xp = -4,
            strength = 50,
            seen = -1,
        };
        s.Repair();
        Is("empty", Words(s), "0 D Sword -1 1 Sword Flurry Launcher Flurry");
        s.Reaches(0, 40);
        s.Reaches(0, 30);
        Is("the furthest counts", s.Reached(0), 40);
        Is("stats it cannot have", s.strength, 0);
        Is("lists", s.clothes.Count + s.worn.Count + s.recruits.Count, 0);
        s = new SaveData
        {
            gate = "S",
            weapon = "Hammer",
            carried = { "Drain" },
        };
        s.Repair();
        Is("closed gate, no hammer, no Drain", $"{s.gate} {s.weapon} {List(s.carried)}", "D Sword Flurry Launcher");
        s = new SaveData();
        s.wallet.all.Add(null);
        s.wallet.all.Add(new Pile.Heap { name = Goods.Coins, count = 70 });
        s.wallet.all.Add(new Pile.Heap { name = Goods.Coins, count = 9 });
        s.wallet.all.Add(new Pile.Heap { name = "Rice", count = -2 });
        s.Repair();
        Is("heaps", $"{s.Coins} {s.wallet.Of("Rice")} {s.wallet.all.Count}", "70 0 2");
        s = new SaveData
        {
            recruits =
            {
                null,
                new Recruit(),
                new Recruit
                {
                    who = "Mika",
                    tier = 40,
                    xp = -1,
                    closeness = -1,
                },
            },
        };
        s.Repair();
        Is("recruits", string.Join(",", s.recruits.Select(r => $"{r.who} {Recruit.Tiers[r.tier]} {r.xp} {r.closeness}")), "Mika S 0 0");
        s = new SaveData { clothes = { "Coat", "Coat" }, worn = { "Coat", "Hat" } };
        s.Repair();
        Is("clothes", $"{List(s.clothes)}/{List(s.worn)}", "Coat/Coat");
    }

    // Somebody played a newer version, then opens this one
    static void Later()
    {
        var s = new SaveData
        {
            version = 9,
            weapons = { "Bow" },
            weapon = "Bow",
            moves = { "Meteor" },
            carried = { "Meteor" },
        };
        s.wallet.Add("Stones", 3);
        s.Repair();
        Is("still yours", $"{List(s.weapons)}/{List(s.moves)}/{s.wallet.Of("Stones")}/{s.version}", "Sword Bow/Flurry Launcher Meteor/3/9");
        Is("but not used here", $"{s.weapon} {List(s.carried)}", "Sword Flurry Launcher");
    }

    static void Paying()
    {
        var p = new Pile();
        p.Add("Rice", 5);
        Is("too dear", p.Take("Rice", 6), false);
        Is("nothing taken", p.Of("Rice"), 5);
        Is("below nothing", p.Take("Rice", -6), false);
        Is("enough", p.Take("Rice", 5) && p.Of("Rice") == 0, true);
        Is("free", p.Take("Fish", 0), true);
        p.Set("Gold", int.MaxValue);
        p.Add("Gold", 5);
        Is("the most there can be", p.Of("Gold"), int.MaxValue);
        var save = new SaveData();
        save.wallet.Add(Goods.Coins, 1700);
        int kept = 0;
        var s = new Session(save, new Look(), () => 1, () => 1000);
        s.Saved += () => kept++;
        s.Visit(s.Home.Forge);
        Is("in the forge", s.Page == Page.Room && s.Room == s.Home.Forge, true);
        s.Home.Forge.Tap(Weapon.Hammer);
        Is("refused", s.Home.Forge.Refused, "Hammer costs 2000 coins. You need 300 more.");
        Is("nothing paid", save.Coins, 1700);
        Is("still the sword", save.Weapon, Weapon.Sword);
        s.Home.Forge.Tap(Weapon.Hook);
        Is("bought and in hand", $"{save.Coins} {save.weapon} {s.Home.Forge.Refused}", "700 Hook ");
        s.Home.Forge.Tap(Weapon.Sword);
        s.Home.Forge.Tap(Weapon.Hook);
        Is("only paid once", $"{save.Coins} {save.weapon}", "700 Hook");
        s.Home.Forge.Tap(ComboKind.Sweep);
        Is("packed", $"{save.Coins} {List(save.carried)}", "100 Flurry Launcher Sweep");
        s.Home.Forge.Tap(ComboKind.Flurry);
        s.Home.Forge.Tap(ComboKind.Launcher);
        s.Home.Forge.Tap(ComboKind.Sweep);
        Is("carry at least one", $"{List(save.carried)}: {s.Home.Forge.Refused}", "Sweep: Carry at least one combo.");
        Is("written down every time", kept, 8);
        s.ShowMenu();
        Is("out again", s.Room, null);
        s.Visit(s.Home.Forge);
        Is("forgotten when you come back", s.Home.Forge.Refused, null);
    }

    static void Time()
    {
        long now = 5000;
        var save = new SaveData();
        var s = new Session(save, new Look(), () => 1, () => now);
        var shed = new Shed(save);
        s.Home.Rooms[0] = shed;
        Is("the first time nothing has gone by", $"{shed.Gone} {save.seen}", "0 5000");
        now += 90;
        s.ShowMenu();
        Is("a minute and a half", shed.Gone, 90L);
        s.ShowMenu();
        Is("not twice", shed.Gone, 90L);
        now -= 4000;
        s.ShowMenu();
        Is("a clock put back", shed.Gone, 90L);
        now += 10;
        s.Return();
        Is("goes on from there", shed.Gone, 100L);
        s.StartRun();
        now += 50;
        s.Return();
        Is("not in the middle of a run", shed.Gone, 100L);
        s.ShowMenu();
        Is("but after it", shed.Gone, 150L);
    }

    sealed class Shed : Room
    {
        public long Gone;
        public readonly List<Report> Heard = new List<Report>();

        public Shed(SaveData save)
            : base(save, () => { }) { }

        public override void Pass(long seconds) => Gone += seconds;

        public override void Hear(Report r) => Heard.Add(r);
    }

    // Real gates, played by the made-up players of the balance test through the whole session
    static void Gates()
    {
        int won = 0,
            lost = 0;
        int felled = 0,
            kings = 0;
        for (uint seed = 1; seed < 400 && (won < 3 || lost < 3); seed++)
        {
            var save = new SaveData
            {
                xp = Growth.XpFor(20),
                strength = 8,
                vitality = 8,
            };
            var s = new Session(save, new Look(), () => seed, () => 1000) { OnlyRealm = new StoneHall() };
            var shed = new Shed(save);
            s.Home.Rooms[0] = shed;
            s.StartRun();
            var p = new GateTest.Player
            {
                Name = "",
                Slow = 0.05,
                Off = seed % 2 == 0 ? 0.025 : 0.2,
                Wrong = seed % 2 == 0 ? 0.01 : 0.6,
            };
            var runner = new GateTest.Runner(p, (int)seed);
            var fighter = new GateTest.Fighter(p, (int)seed);
            double clock = 0;
            while (s.Page == Page.Playing && clock < 600)
            {
                if (s.Run.Active)
                {
                    if (s.Run.Fight == null)
                        runner.Play(s.Run, clock);
                    else
                        fighter.Play(s.Run, clock);
                }
                double dt = s.Run.Fight?.Done > 0 ? 1 : 1 / 60.0; // the game hangs for a second just as the last one falls
                s.Frame(dt);
                clock += dt;
            }
            Is("one report", shed.Heard.Count, 1);
            var r = shed.Heard[0];
            felled += r.Felled<Foe>();
            kings += r.Felled<Boss>();
            Is("king", r.Felled<Boss>(), r.Won ? 1 : 0);
            Is("gate", r.Gate, 0);
            Is("xp", save.xp, Growth.XpFor(20) + r.Xp);
            Is("first", r.First, r.Won);
            Is("cuts", r.Cuts, s.Run.Tally.Cuts);
            Is("best pay", save.Paid(0), r.Pay);
            Is("next gate", save.Gate, r.Won ? 1 : 0);
            if (!r.Won)
            {
                lost++;
                Is("pays nothing", r.Pay, 0);
                continue;
            }
            won++;
            Is("pays", r.Pay > 0, true);
            int pot = s.Run.Pot;
            s.Bank();
            Is("banked", save.Coins, pot);
        }
        Is("wins and falls seen", won > 0 && lost > 0, true);
        Is("others than the king fell too", felled > kings, true);
        Console.WriteLine($"{won} gates won and {lost} lost. Felled: {felled}, {kings} of them kings");
    }
}
