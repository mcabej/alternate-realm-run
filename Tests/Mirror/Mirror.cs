using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RealmRun;

/// <summary>
/// Checks the room where you choose how you look: what the save keeps of it, what it does with names and numbers that are off, taking things
/// back, colours that go together, and that everybody you can start from or be surprised by is somebody the wardrobe has.
/// dotnet run -c Release. It fails if anything is off.
/// </summary>
static class MirrorTest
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

    // A phone in Swedish, Finnish or Norwegian has another sign for less than nothing, and it is in force before anything here is made
    static void Abroad()
    {
        var there = (CultureInfo)CultureInfo.InvariantCulture.Clone();
        there.NumberFormat.NegativeSign = "~"; // .NET forgives the sign they really have, and Unity does not
        there.NumberFormat.NumberDecimalSeparator = ",";
        CultureInfo.CurrentCulture = there;
    }

    static int Main()
    {
        Abroad();
        Names();
        Kept();
        Damaged();
        Steps();
        Dragging();
        Together();
        Everybody();
        Arriving();
        Console.WriteLine(bad == 0 ? $"All {all} checks are right" : $"{bad} of {all} checks are wrong");
        return bad;
    }

    sealed class Play
    {
        public readonly SaveData Save;
        public readonly Session Session;
        public int Kept,
            Shown; // since he came in
        public Mirror Mirror => Session.Home.Mirror;
        public Looks Looks => Save.Looks;

        public Play(SaveData save = null)
        {
            Save = save ?? new SaveData();
            uint seed = 1;
            Session = new Session(Save, new Look(), () => seed++, () => 1000);
            Session.Saved += () => Kept++;
            Session.Visit(Mirror);
            Session.PageChanged += () => Shown++;
        }
    }

    // The save finds everything by these
    static void Names()
    {
        static void Once(string what, IEnumerable<string> names) =>
            Is("two " + what + " with one name", names.Count(), names.Distinct().Count());
        Once("slots", Wardrobe.Slots.Select(s => s.Id));
        Once("slides", Slides.All.Select(s => s.Id));
        Once("dyes", Dyes.All.Select(d => d.Id));
        Once("choices", Wardrobe.Slots.SelectMany(s => s.Choices).Where(c => !c.None).Select(c => c.Id));
        Once("starts", Starts.All.Select(s => s.Name));
        foreach (var slot in Wardrobe.Slots)
            Is(slot + " has nothing at all at most once", slot.Choices.Count(c => c.None) < 2, true);
    }

    static void Kept()
    {
        var p = new Play();
        Is("nobody chose yet", p.Save.looks.Untouched && p.Looks.Same(Starts.Hunter.Looks), true);
        p.Mirror.Wear(Wardrobe.Back, Wardrobe.Back.Find("BackTwin"));
        p.Mirror.Wear(Wardrobe.Over, Wardrobe.Over.Find("Cape"));
        p.Mirror.Wear(Wardrobe.Over, Wardrobe.Over.Find(""));
        p.Mirror.Drag(Slides.Height, -73);
        p.Mirror.LetGo();
        p.Mirror.Dip(Dyes.Trim, 0xff6ab8);
        Is("written down at once", p.Kept, 5);
        Is("and shown", p.Shown, 5);
        Is("never looked in the mirror before", Starts.Hunter.Looks[Wardrobe.Back].Id, "BackWild");
        var again = new SaveData { looks = Reread(p.Save.looks) };
        again.Repair();
        Is("the same after a round trip", again.Looks.Same(p.Looks), true);
        Is("hair", again.Looks[Wardrobe.Back].Id, "BackTwin");
        Is("nothing over it", again.Looks[Wardrobe.Over].None, true);
        Is("height", again.Looks[Slides.Height], -73);
        Is("light", again.Looks[Dyes.Trim], 0xff6ab8);
        Is("the rest as he was", again.Looks[Dyes.EyeLeft], Starts.Hunter.Looks[Dyes.EyeLeft]);
        var copy = p.Looks.Copy();
        copy[Slides.Height] = 5;
        Is("a copy is somebody else", p.Looks[Slides.Height], -73);
    }

    // Everything through the plain fields Unity writes down, and nothing else
    static Looks Reread(Looks l) =>
        new Looks
        {
            worn = l.worn.Select(w => new Looks.Worn { slot = w.slot, id = w.id }).ToList(),
            slides = l.slides.Select(s => new Looks.Set { name = s.name, value = s.value }).ToList(),
            dyes = l.dyes.Select(s => new Looks.Set { name = s.name, value = s.value }).ToList(),
        };

    static void Damaged()
    {
        var save = new SaveData { looks = null };
        save.Repair();
        Is("no looks at all", save.Looks.Same(Starts.Hunter.Looks), true);
        save = new SaveData
        {
            looks = new Looks
            {
                worn = new List<Looks.Worn>
                {
                    null,
                    new Looks.Worn(),
                    new Looks.Worn { slot = "Outfit", id = "Kimono" },
                    new Looks.Worn { slot = "Wings", id = "Raven" },
                },
                slides = new List<Looks.Set>
                {
                    null,
                    new Looks.Set(),
                    new Looks.Set { name = "Height", value = 900 },
                    new Looks.Set { name = "Jaw", value = int.MinValue },
                    new Looks.Set { name = "Tail", value = 20 },
                },
                dyes = new List<Looks.Set>
                {
                    new Looks.Set { name = "Skin", value = -1 },
                    new Looks.Set { name = "Wings", value = 0x123456 },
                },
            },
        };
        save.Repair();
        var l = save.Looks;
        Is("an outfit of a later version", l[Wardrobe.Outfit].Id, "Coat");
        Is("too tall", l[Slides.Height], 100);
        Is("far too narrow", l[Slides.Jaw], -100);
        Is("no such colour", l[Dyes.Skin], 0xffffff);
        var p = new Play(save);
        p.Mirror.Wear(Wardrobe.Mark, Wardrobe.Mark.Find("MarkScar"));
        l = p.Save.looks;
        Is("still keeps the outfit", l.worn.Find(w => w.slot == "Outfit").id, "Kimono");
        Is("and what goes in a slot it does not know", l.worn.Find(w => w.slot == "Wings").id, "Raven");
        Is("and a slide", l.slides.Find(s => s.name == "Tail").value, 20);
        Is("and a colour", l.dyes.Find(s => s.name == "Wings").value, 0x123456);
        l[Slides.Chin] = 4000;
        Is("no further than the end", l[Slides.Chin], 100);
    }

    static void Steps()
    {
        var p = new Play();
        var m = p.Mirror;
        Is("nothing to take back", m.CanUndo, false);
        m.Undo();
        Is("and nothing happens", $"{p.Kept} {p.Shown}", "0 0");
        m.Wear(Wardrobe.Outfit, p.Looks[Wardrobe.Outfit]);
        m.Dip(Dyes.Skin, p.Looks[Dyes.Skin]);
        Is("what he has on already is no step", m.CanUndo, false);
        var was = new List<Looks> { p.Looks.Copy() };
        void Then(Action act)
        {
            int version = m.Version,
                shown = p.Shown;
            act();
            Is("seen to change", m.Version > version, true);
            Is("and the page with him", p.Shown, shown + 1);
            was.Add(p.Looks.Copy());
        }
        Then(() => m.Wear(Wardrobe.Outfit, Wardrobe.Outfit.Choices[3]));
        Then(() => m.Become(Starts.Night));
        Then(m.Surprise);
        Then(() => m.Dip(Dyes.Cloth, 0x123456));
        Then(() => m.Colour(Dyes.Hair, 0x123457));
        for (int i = was.Count - 2; i >= 0; i--)
        {
            int shown = p.Shown;
            m.Undo();
            Is("back to step " + i, p.Looks.Same(was[i]), true);
            Is("and shown", p.Shown, shown + 1);
        }
        Is("all the way", m.CanUndo, false);
        for (int i = 1; i < 90; i++)
            m.Dip(Dyes.Cloth, i);
        int steps = 0;
        for (; m.CanUndo; steps++)
            m.Undo();
        Is("the last sixty", $"{steps} {p.Looks[Dyes.Cloth]}", "60 29");
        m.Dip(Dyes.Cloth, 1);
        p.Session.ShowMenu();
        p.Session.Visit(m);
        Is("a new visit starts afresh", m.CanUndo, false);
        m.Surprise();
        int version = m.Version;
        m.Anew();
        Is("another save has no steps to take back", m.CanUndo, false);
        Is("and somebody else in it", m.Version != version, true);
        Is("one of them is not changed by what you do to him", Starts.Night.Looks[Dyes.Hair], 0x8a5fd0);
    }

    static void Dragging()
    {
        var p = new Play();
        var m = p.Mirror;
        for (int i = 1; i <= 80; i++)
            m.Drag(Slides.Build, i);
        Is("seen while it goes", $"{p.Looks[Slides.Build]} {m.Version}", "80 80");
        Is("not written down yet", p.Kept, 0);
        m.LetGo();
        m.LetGo();
        Is("once, when he lets go", $"{p.Kept} {p.Shown}", "1 1");
        m.Drag(Slides.Build, 20);
        m.LetGo();
        m.Undo();
        Is("the second drag", p.Looks[Slides.Build], 80);
        m.Undo();
        Is("the whole first drag is one step", $"{p.Looks[Slides.Build]} {m.CanUndo}", "0 False");
        m.Drag(Slides.Build, 30);
        m.Drag(Slides.Build, 0);
        m.LetGo();
        Is("there and back is no step", m.CanUndo, false);
        m.Drag(Slides.Jaw, 10);
        m.Wear(Wardrobe.Face, Wardrobe.Face.Choices[1]);
        m.Undo();
        m.Undo();
        Is("a drag nobody let go of", p.Looks.Same(Starts.Hunter.Looks), true);
        m.Drag(Slides.Jaw, 500);
        Is("no further than the end", p.Looks[Slides.Jaw], 100);
    }

    static void Together()
    {
        var p = new Play();
        var m = p.Mirror;
        string Hair() => $"{p.Looks[Dyes.Hair]:x} {p.Looks[Dyes.Tips]:x} {p.Looks[Dyes.Brows]:x}";
        string Eyes() => $"{p.Looks[Dyes.EyeLeft]:x} {p.Looks[Dyes.EyeRight]:x}";
        m.Colour(Dyes.EyeRight, 0xff4a3c);
        Is("both eyes", Eyes(), "ff4a3c ff4a3c");
        m.Undo();
        Is("in one step", $"{Eyes()} {m.CanUndo}", "3aa0ff 3aa0ff False");
        m.Split(Pairs.Eyes);
        Is("splitting them is no step", m.CanUndo, false);
        m.Colour(Dyes.EyeRight, 0xff4a3c);
        Is("one eye", Eyes(), "3aa0ff ff4a3c");
        m.Join(Pairs.Eyes);
        Is("both like the first", $"{Eyes()} {m.Apart(Pairs.Eyes)}", "3aa0ff 3aa0ff False");
        m.Undo();
        Is("and back", $"{Eyes()} {m.Apart(Pairs.Eyes)}", "3aa0ff ff4a3c True");
        m.Colour(Dyes.Hair, 0xeed59a);
        Is("hair with tips and brows", Hair(), "eed59a eed59a eed59a");
        m.Colour(Dyes.Brows, 0x5a3a28);
        Is("brows alone", Hair(), "eed59a eed59a 5a3a28");
        m.Colour(Dyes.Hair, 0xe0708f);
        Is("and they stay as he made them", Hair(), "e0708f e0708f 5a3a28");
        m.Split(Pairs.Hair);
        m.Colour(Dyes.Tips, 0xf2f4fb);
        Is("tips alone", Hair(), "e0708f f2f4fb 5a3a28");
        m.Become(Starts.Hunter);
        Is("somebody new is in one piece", $"{m.Apart(Pairs.Hair)} {m.Apart(Pairs.Eyes)}", "False False");
        m.Become(Starts.Night);
        m.Colour(Dyes.Hair, 0x3f68b8);
        Is("white tips stay white", Hair(), "3f68b8 f2f4fb 3f68b8");
        Is("shown every time it is written down", p.Shown, p.Kept);
    }

    // The very first thing anybody sees
    static void Arriving()
    {
        var save = new SaveData();
        var session = new Session(save, new Look(), () => 1, () => 1000);
        var m = session.Home.Mirror;
        int kept = 0;
        session.Saved += () => kept++;
        session.Arrive();
        Is("a new player makes a hero first", $"{session.Page} {session.Room == m} {m.First}", "Room True True");
        m.Wear(Wardrobe.Outfit, Wardrobe.Outfit.Find("Plate"));
        var later = new Session(save, new Look(), () => 1, () => 1000);
        later.Arrive();
        Is("and again if the game was closed halfway", later.Room == later.Home.Mirror && later.Home.Mirror.CanUndo == false, true);
        Is("with what was chosen", save.Looks[Wardrobe.Outfit].Id, "Plate");
        m.Turn(false);
        Is("a man who stays one is nobody else", save.Looks[Wardrobe.Outfit].Id, "Plate");
        m.Turn(true);
        Is("a woman instead, the first there is", save.Looks.Same(Starts.Women[0].Looks), true);
        m.Wear(Wardrobe.Outfit, Wardrobe.Outfit.Find("Gown"));
        m.Turn(false);
        Is("back to the man who was being made", $"{save.Looks.Feminine} {save.Looks[Wardrobe.Outfit].Id}", "False Plate");
        m.Turn(true);
        Is("and to the woman", $"{save.Looks.Feminine} {save.Looks[Wardrobe.Outfit].Id}", "True Gown");
        m.Undo();
        Is("it can be taken back", $"{save.Looks.Feminine} {save.Looks[Wardrobe.Outfit].Id}", "False Plate");
        m.Turn(true);
        Is("and nobody gets lost over that", $"{save.Looks.Feminine} {save.Looks[Wardrobe.Outfit].Id}", "True Gown");
        later = new Session(save, new Look(), () => 1, () => 1000);
        later.Arrive();
        later.Home.Mirror.Turn(false);
        Is("not even when the game was closed", $"{save.Looks.Feminine} {save.Looks[Wardrobe.Outfit].Id}", "False Plate");
        m.Drag(Slides.Frame, 40);
        m.Drag(Slides.Frame, 80);
        m.LetGo();
        m.Turn(false);
        Is("a slide can turn him too, and he waits", $"{save.Looks.Feminine} {save.Looks[Wardrobe.Outfit].Id}", "False Plate");
        Is("nobody to start from was changed by it", Starts.Women[0].Looks[Wardrobe.Outfit].Id, "Coat");
        kept = 0;
        m.Settle();
        m.Settle();
        Is("done once, and written down", $"{m.First} {kept}", "False 1");
        Is("nobody waits any more", save.waiting.Untouched, true);
        m.Turn(true);
        Is("a hero who is made is not swapped for a word", save.Looks[Wardrobe.Outfit].Id, "Plate");
        later = new Session(save, new Look(), () => 1, () => 1000);
        later.Arrive();
        Is("from then on the menu", later.Page, Page.Menu);

        save = new SaveData();
        session = new Session(save, new Look(), () => 1, () => 1000);
        session.Arrive();
        session.Home.Mirror.Settle();
        Is("whoever changes nothing keeps who was there", save.looks.Same(Starts.Hunter.Looks) && !save.looks.Untouched, true);

        foreach (bool feminine in new[] { true, false })
        {
            m.Surprise(feminine);
            Is("a surprise of the kind asked for", m.Looks.Feminine, feminine);
            m.Surprise();
            Is("and the dice keep to it", m.Looks.Feminine, feminine);
        }
        Is("as many women as men to start from", Starts.Women.Count, Starts.Men.Count);
        Is("women", Starts.Women.All(s => s.Looks.Feminine), true);
        Is("men", Starts.Men.All(s => !s.Looks.Feminine), true);
    }

    static void Everybody()
    {
        foreach (var s in Starts.All)
        {
            Valid(s.Name, s.Looks);
            var l = s.Looks.Copy();
            l.Repair();
            Is(s.Name + " needs no repair", l.Same(s.Looks), true);
        }
        Is("nobody to start from is somebody else", Starts.All.Count(a => Starts.All.Any(b => a != b && a.Looks.Same(b.Looks))), 0);
        var whim = new Whim(new Random(7).NextDouble);
        var seen = new List<Looks>();
        for (int i = 0; i < 1000; i++)
        {
            var l = whim.Make(i % 2 == 0);
            Valid("whim " + i, l);
            Is($"whim {i}: a woman or a man as asked", Math.Abs(l[Slides.Frame]) >= 70 && l.Feminine == (i % 2 == 0), true);
            Is($"whim {i}: every slide set", l.slides.Count, Slides.All.Count);
            seen.Add(l);
            var body = new Physique(l);
            Girths skirt = body.Of("tail"),
                hips = body.Of("hips");
            Is($"whim {i}: a skirt goes round the hips", skirt.Across >= hips.Across && skirt.Deep >= hips.Deep, true);
        }
        foreach (var slot in Wardrobe.Slots)
            Is("whims get to all of " + slot, slot.Choices.Count(c => c.None || seen.Any(l => l[slot] == c)), slot.Choices.Count); // nobody is bald by chance
        foreach (double edge in new[] { 0, 0.999999999 })
        {
            int n = 0;
            Valid("whim at " + edge, new Whim(() => n++ % 2 == 0 ? edge : 0.5).Make(edge > 0)); // never the same twice, or it would pick nothing for ever
        }
    }

    static void Valid(string who, Looks l)
    {
        foreach (var w in l.worn)
        {
            var slot = Wardrobe.Slots.FirstOrDefault(s => s.Id == w.slot);
            Is($"{who}: {w.slot} {w.id}", slot != null && slot.Choices.Any(c => c.Id == w.id), true);
        }
        Is(who + " has one thing in each slot", l.worn.Select(w => w.slot).Distinct().Count(), l.worn.Count);
        Is(who + " wears something", l.worn.Exists(w => w.slot == Wardrobe.Outfit.Id), true);
        foreach (var s in l.slides)
            Is($"{who}: {s.name} {s.value}", Slides.All.Any(x => x.Id == s.name) && Math.Abs(s.value) <= Slide.Most, true);
        foreach (var d in Dyes.All)
            Is($"{who}: {d} {l[d]:x}", d.Colours.Contains(l[d]), true);
    }
}
