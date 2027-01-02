using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using RealmRun;

/// <summary>One play of the game, kept as a line for each frame: which play it is, which frame, and a number for each of the Sides.</summary>
sealed class Film
{
    public static readonly string[] Sides = { "rules", "picture", "sound", "words", "music", "screens", "save" };

    static readonly Song[] songs = new[] { Songs.Menu, Songs.Win, Songs.Lose }
        .Concat(Realms.All.SelectMany(r => new[] { r.Sound.Run, r.Sound.King, r.Sound.Last }))
        .Distinct()
        .ToArray();

    public readonly List<string> Lines = new List<string>();

    /// <summary>What happened, which screens, hints and songs came, which sounds of the screens were heard, and how often.</summary>
    public readonly Dictionary<string, int> Seen = new Dictionary<string, int>();

    public double Clock { get; private set; }

    readonly string play;
    readonly Session session;
    readonly Hearing hearing;
    ulong happened,
        told; // what the session has told the game around it
    string hint;
    Song song;

    /// <summary>play: two words that no other play has.</summary>
    public Film(string play, Session session, int seed)
    {
        this.play = play;
        this.session = session;
        hearing = new Hearing(session, seed);
        session.Happened += e =>
        {
            Saw(e.Kind == EventKind.Hurt ? "Hurt" + e.Why : e.Kind.ToString());
            happened = Mix(Mix(Mix(Mix(Mix(happened, (ulong)e.Kind), e.X), e.Y), e.Z), e.Why);
            told = Mix(Mix(told, (ulong)e.Kind), session.Call);
        };
        session.Saved += () => told = Mix(Mix(told, 101), session.Save.Coins);
        session.Buzz += f => told = Mix(Mix(told, 103), (ulong)f);
        session.PageChanged += () =>
        {
            told = Mix(Mix(told, 102), (ulong)session.Page);
            Saw(
                $"Page{session.Page}{(session.Paused ? "Paused" : session.Page == Page.End ? $"{session.Run.Mode}{session.Run.Depth}" : "")}"
            );
        };
    }

    void Saw(string what) => Seen[what] = Seen.GetValueOrDefault(what) + 1;

    public void Tapped() => hearing.Tapped();

    /// <summary>The songs to get ready now.</summary>
    public HashSet<Song> Coming()
    {
        var coming = new HashSet<Song>();
        hearing.Conductor.Coming(coming);
        return coming;
    }

    /// <summary>going: 0 to 1 while he runs into the gate on the menu.</summary>
    public void Frame(double dt, double going, Func<Song, bool> ready)
    {
        session.Frame(dt);
        Clock += dt;
        hearing.Frame(dt, going, Clock, ready);
        foreach (var p in hearing.Ears.Plays.Where(p => p.Cue.Bus == Bus.Screens))
            Saw(p.Cue.Name);
        if (session.Hint?.Words != hint && session.Hint != null)
            Saw("Hint " + session.Hint.Words);
        hint = session.Hint?.Words;
        if (hearing.Conductor.Band.Now != song)
            Saw("Song " + Array.IndexOf(songs, hearing.Conductor.Band.Now));
        song = hearing.Conductor.Band.Now;
        var sides = new[]
        {
            Mix(Rules(session), happened),
            Picture(session.Look),
            Sound(),
            Words(session),
            Music(),
            Mix(Screens(session), told),
            Mix(7, JsonSerializer.Serialize(session.Save, everything)),
        };
        Lines.Add($"{play} {Lines.Count} {string.Join(" ", sides.Select(side => side.ToString("x")))}");
        hearing.Ears.Hush = false;
        hearing.Ears.Plays.Clear();
        hearing.Conductor.Band.Starts.Clear();
    }

    static ulong Mix(ulong h, ulong v)
    {
        h = (h ^ v) * 0x9E3779B97F4A7C15;
        return h ^ (h >> 29);
    }

    static ulong Mix(ulong h, double v) => Mix(h, (ulong)BitConverter.DoubleToInt64Bits(v));

    static ulong Mix(ulong h, string s)
    {
        foreach (char c in s ?? "-")
            h = Mix(h, c);
        return h;
    }

    static ulong Mix(ulong h, Mat m)
    {
        h = Mix(Mix(Mix(Mix(h, m.M00), m.M01), m.M02), m.M03);
        h = Mix(Mix(Mix(Mix(h, m.M10), m.M11), m.M12), m.M13);
        return Mix(Mix(Mix(Mix(h, m.M20), m.M21), m.M22), m.M23);
    }

    static ulong Mix(ulong h, Vec v) => Mix(Mix(Mix(h, v.X), v.Y), v.Z);

    static ulong Rules(Session s)
    {
        var r = s.Run ?? s.Demo;
        ulong h = Mix(Mix(Mix(Mix(Mix(Mix(1, r.You.D), r.You.X), r.You.Y), r.You.Speed), r.Time), r.Tally.Charge);
        h = Mix(Mix(Mix(Mix(Mix(Mix(h, r.Health.Lives), r.Tally.Cuts), r.Tally.Hits), r.Tally.Chain), (ulong)r.Mode), r.Gear.Powers.Count);
        for (int n = r.Course.First; n < r.Course.Items.Count && r.Course.Items[n].D < r.You.D + 90; n++)
        {
            var i = r.Course.Items[n];
            h = Mix(Mix(Mix(Mix(h, i.D), i.X), i.Y), i.Done ? 1 : 0);
        }
        if (r.Fight != null)
            foreach (var f in r.Fight.Foes)
                h = Mix(Mix(Mix(Mix(Mix(h, f.X), f.Y), f.Z), f.Hp), f.Guard);
        return h;
    }

    static readonly ConcurrentDictionary<Type, FieldInfo[]> fields = new ConcurrentDictionary<Type, FieldInfo[]>();

    // By name, so it does not matter in which order they are
    static FieldInfo[] FieldsOf(Type type) =>
        type.GetFields().Where(f => f.FieldType != typeof(object)).OrderBy(f => f.Name, StringComparer.Ordinal).ToArray();

    // By name, so it does not matter what kind of thing one is
    static string Name(object thing) => thing?.ToString() ?? "None";

    static ulong Picture(Look look)
    {
        ulong h = 2;
        foreach (var m in look.Pen.Models)
            h = Mix(Mix(Mix(Mix(h, Name(m.Part)), m.Color), m.Glow), m.Place);
        foreach (var f in look.Cast)
        foreach (var field in fields.GetOrAdd(f.GetType(), FieldsOf))
            h = field.GetValue(f) switch
            {
                double v => Mix(h, v),
                Vec v => Mix(h, v),
                Mat v => Mix(h, v),
                bool v => Mix(h, v ? 1 : 0),
                int v => Mix(h, (ulong)v),
                var v => Mix(h, Name(v)),
            };
        var s = look.Shot;
        return Mix(Mix(Mix(Mix(Mix(h, s.Position), s.Right), s.Up), s.Back), s.Fov);
    }

    ulong Sound()
    {
        ulong h = hearing.Ears.Hush ? 4u : 3u;
        foreach (var p in hearing.Ears.Plays)
            h = Mix(Mix(Mix(Mix(Mix(Mix(Mix(h, Name(p.Cue)), p.Take), p.Volume), p.Pitch), p.Pan), p.Delay), p.Skip);
        foreach (double v in hearing.Levels.Buses.Concat(hearing.Levels.Loops))
            h = Mix(h, v);
        h = Mix(Mix(h, hearing.Surroundings.Pan(Loop.Saw)), hearing.Levels.Music);
        foreach (var s in hearing.Conductor.Band.Starts)
            h = Mix(Mix(Mix(h, Name(s.Song.Parts[s.Part])), s.At), s.From);
        return h;
    }

    ulong Music()
    {
        ulong h = Mix(Mix(6, hearing.Surroundings.Around), Name(hearing.Conductor.Band.Now));
        var coming = Coming();
        foreach (var s in songs)
        {
            h = Mix(h, coming.Contains(s) ? 1 : 0);
            for (int part = 0; part < s.Parts.Count; part++)
                h = Mix(h, hearing.Conductor.Band.Level(s, part));
        }
        return h;
    }

    static ulong Words(Session s)
    {
        ulong h = Mix(Mix(Mix(5, s.Hint?.Words), s.Pace), s.RedFlash);
        if (s.Run == null) // most of them are about a run
            return h;
        var end = new EndWords(s.Run, s.Gain, s.Save);
        var said = new List<string>
        {
            s.Sheet.Title,
            s.Sheet.NextGoal,
            s.Sheet.XpWords,
            s.Sheet.PointWords,
            end.Gained,
            s.Call,
            s.Choice.Words,
            s.Run.FirstStrikeWords,
        };
        if (s.Page == Page.End)
            said.AddRange(new[] { end.Title, end.Pay, end.Story });
        foreach (string words in said)
            h = Mix(h, words);
        var gate = s.NextGate();
        return gate == null ? h : Mix(Mix(h, (ulong)s.PowerOn(-1, gate)), (ulong)s.PowerOn(1, gate));
    }

    // What they show besides, and what the menu, the sheet and the forge say when nobody is on a run
    static ulong Screens(Session s)
    {
        var shown = new List<object>
        {
            s.Page,
            s.Paused,
            s.CountDown,
            s.Choice.Shown,
            s.Choice.Locked,
            s.Choice.Words,
            s.Behind.GetType().Name,
            s.Sheet.Title,
            s.Sheet.NextGoal,
            s.Sheet.LevelPart,
            s.Sheet.XpWords,
            s.Sheet.PointWords,
            s.Sheet.StatWords(Stat.Strength),
            s.Sheet.StatWords(Stat.Vitality),
            s.Sheet.StatWords(Stat.Senses),
            s.Room?.GetType().Name,
            s.Home.Forge.Refused,
            s.CallBig,
            s.Controls.HoldLeft,
            s.Controls.HoldRight,
            s.Combo?.Keys,
            s.Gain.Xp,
            s.Gain.Levels,
            s.Gain.Rank,
            s.Gain.Opened,
        };
        if (s.Run != null)
            shown.AddRange(new object[] { new EndWords(s.Run, s.Gain, s.Save).NextPayTimes, s.Run.You.TargetX });
        return shown.Aggregate(8ul, (h, thing) => Mix(h, FormattableString.Invariant($"{thing}|")));
    }

    // A pile that an older copy does not know is only written down once there is anything in it
    static readonly JsonSerializerOptions everything = new JsonSerializerOptions
    {
        IncludeFields = true,
        TypeInfoResolver = new DefaultJsonTypeInfoResolver
        {
            Modifiers =
            {
                type =>
                {
                    foreach (var field in type.Properties.Where(p => type.Type == typeof(SaveData) && p.Name == nameof(SaveData.reached)))
                        field.ShouldSerialize = (_, pile) => ((Pile)pile).all.Count > 0;
                },
            },
        },
    };
}
