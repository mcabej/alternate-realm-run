using System;
using System.Linq;
using RealmRun;

/// <summary>Holds what one king looks like in a frame against the frame before.</summary>
sealed class Steady
{
    const double back = 0.08, // seconds his clip may go back in a frame
        over = 0.16, // and seconds it may go on in one over the end of a loop
        skip = 7, // seconds of it that may go by in a second: his fastest blow takes 5
        drop = 0.25, // metres he may go up or down in a frame
        runs = 13.1, // metres a second he goes to get away from you or back to you
        early = 0.02, // seconds he may come out of his hang before the clip has him highest, and after it
        late = 0.12,
        feet = 0.3; // metres around where he stands that nothing glints in: his weapon may be low, but not there

    readonly Foe king;
    readonly Findings findings;
    readonly double dt;
    Blow leap;
    Clip clip;
    int cue;
    double at, // in his clip
        high, // off the floor, his paws
        paw, // and how much higher than where he is put
        gap,
        since,
        aloft, // how high the rules have him, and how far off
        off;
    bool whole = true,
        went; // it was from afar that he attacked

    public Steady(Foe king, Findings findings, double dt)
    {
        this.king = king;
        this.findings = findings;
        this.dt = dt;
    }

    public void See(Run run, Look look)
    {
        Count(run);
        var f = look.Cast.FirstOrDefault(c => c.Who == king);
        if (f == null)
            return;
        bool goesOn = f.Move == clip && f.Cue == cue;
        if (goesOn && at - f.At > back && clip.Length - at + f.At > over)
            findings.Wrong($"{king.Name}: {clip} jumps back, from about {at:0.0} s to {f.At:0.0}");
        if (!goesOn && run.Fight?.Attack?.Now is { Far: true } blow)
            Enter(f, king.Body.SwingOf(blow.Kind, 0, true), blow.IsWave);
        if (king.Body is FourLegged) // the clips of people skip a piece after a blow: see Look.Foes
        {
            double went = f.At - at;
            if (goesOn && went > skip * dt && went < clip.Length / 2) // or he walks backwards, and is at the end of it again
                findings.Wrong($"{king.Name}: {clip} skips from {at:0.00} s to {f.At:0.00}");
            Stand(f, goesOn);
        }
        if (f.Beaten)
            findings.Saw($"{king.Name} was beaten");
        foreach (var glint in look.Pen.Models.Where(m => m.Part == Parts.Glint))
            if (
                glint.Place.M13 < 0
                || Maths.Hypot(glint.Place.M03 - f.Body.M03, glint.Place.M23 - f.Body.M23) < feet && glint.Place.M13 < f.Body.M13 + feet
            )
                findings.Wrong($"{king.Name}: a blow glints at his feet or under the floor, with {f.Move}");
            else
                findings.Saw($"{king.Name} glinted");
        clip = f.Move;
        cue = f.Cue;
        at = f.At;
    }

    // A wave has to be seen coming, so he may not turn up in the middle of throwing it. Out of the air he comes down from where he is highest
    void Enter(Figure f, Swing swing, bool wave)
    {
        if (f.Move != swing.Clip)
            return;
        if (!wave)
        {
            if (!(king.Body is FourLegged) || king.Y < drop)
                return;
            double over = f.At - swing.Clip.Top;
            if (over < -early || over > late)
                findings.Wrong($"{king.Name}: comes down with {f.Move} from {f.At:0.00} s, and is highest in it at {swing.Clip.Top:0.00}");
            else
                findings.Saw($"{king.Name} came down out of a leap");
            return;
        }
        double thrown = (f.At - swing.Wound) / (swing.Lands - swing.Wound); // 0 drawn back, 1 thrown
        if (thrown > 0.25)
            findings.Wrong($"{king.Name}: throws a wave without drawing back, {f.Move} starts at {f.At:0.00} s");
        else
            findings.Saw($"{king.Name} drew back for a wave");
    }

    // How high his paws are to be seen. Into another clip his bones take as long as its Ease, and his paws with them
    void Stand(Figure f, bool goesOn)
    {
        double paws = f.Move.Paws(f.At) * king.Size;
        if (!goesOn)
        {
            gap = clip == null ? 0 : paw - paws;
            since = 0;
        }
        since += f.Beat;
        paw = paws + gap * (1 - Maths.Smooth(since / f.Ease));
        double now = f.Body.Apply(0, 0, 0).Y + paw;
        if (clip != null && Math.Abs(now - high) > drop)
            findings.Wrong($"{king.Name}: with {f.Move} his paws go {(now < high ? "down" : "up")} {drop} m and more in a single frame");
        high = now;
    }

    void Count(Run run)
    {
        var now = run.Fight?.Attack?.Now;
        if (now != null && now.Leaps && now != leap)
        {
            if (leap != null && run.Fight.Attack.Blows.Contains(leap))
                findings.Saw($"{king.Name} leapt twice running");
            leap = now;
        }
        if (whole && run.Fight?.Combo != null && aloft > 1)
            findings.Saw($"{king.Name}'s guard broken in his leap");
        whole = run.Fight?.Combo == null;
        bool far = now != null && now.Far && !king.Dead;
        if (far && went && Math.Abs(king.Z - off) > runs * dt)
            findings.Wrong($"{king.Name}: is {Math.Abs(king.Z - off):0.0} m further in a single frame");
        went = far;
        aloft = king.Y;
        off = king.Z;
    }
}
