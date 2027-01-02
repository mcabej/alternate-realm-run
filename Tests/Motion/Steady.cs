using System;
using System.Linq;
using RealmRun;

/// <summary>Holds what one king looks like in a frame against the frame before.</summary>
sealed class Steady
{
    const double back = 0.08, // seconds his clip may go back in a frame
        over = 0.16, // and seconds it may go on in one over the end of a loop
        drop = 0.25, // metres he may go up or down in one
        feet = 0.3; // metres around where he stands that nothing glints in: his weapon may be low, but not there

    readonly Foe king;
    readonly Findings findings;
    Blow leap;
    Clip clip;
    int cue;
    double at, // in his clip
        high, // off the floor, his paws
        paw, // and how much higher than where he is put
        gap,
        since,
        aloft; // how high the rules have him
    bool whole = true;

    public Steady(Foe king, Findings findings)
    {
        this.king = king;
        this.findings = findings;
    }

    public void See(Run run, Look look)
    {
        Count(run);
        var f = look.Cast.FirstOrDefault(c => c.Who == king && !c.Beaten);
        if (f == null)
            return;
        bool goesOn = f.Move == clip && f.Cue == cue;
        if (goesOn && at - f.At > back && clip.Length - at + f.At > over)
            findings.Wrong($"{king.Name}: {clip} jumps back, from about {at:0.0} s to {f.At:0.0}");
        if (!goesOn && run.Fight?.Attack is { Parried: false, Now: { IsWave: true } } a) // one you sent back is over
            Wave(f, king.Body.SwingOf(a.Now.Kind, 0, true));
        if (king.Body is FourLegged)
            Stand(f, goesOn);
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

    // A wave has to be seen coming, so he may not turn up in the middle of throwing it
    void Wave(Figure f, Swing swing)
    {
        if (f.Move != swing.Clip)
            return;
        double late = (f.At - swing.Wound) / (swing.Lands - swing.Wound); // 0 drawn back, 1 thrown
        if (late > 0.25)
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
        aloft = king.Y;
    }
}
