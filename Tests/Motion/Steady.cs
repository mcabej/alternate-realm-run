using System;
using System.Linq;
using RealmRun;

/// <summary>Holds what one king looks like in a frame against the frame before.</summary>
sealed class Steady
{
    const double back = 0.08, // seconds his clip may go back in a frame
        over = 0.16, // and seconds it may go on in one over the end of a loop
        skip = 7, // seconds of it that may go by in a second: 5 do at a trot, and fewer in a blow
        drop = 0.25, // metres he may go up or down in a frame
        sinks = 0.01, // and as he is beaten, and how far off the floor his paws may be then
        runs = 13.1, // metres a second he goes in an attack from afar, as the rules have it
        steps = 18, // and as he is drawn, which is a step into the blow on top of that
        slides = 2, // and once he is beaten, if the blow does not throw him
        top = 0.95, // how much of the height of a leap he still has as he comes down out of his hang
        rest = 0.03, // seconds of his clip that may be left when his blow lands
        turns = 0.1, // seconds he needs to get into a blow, if he could not start it in time
        feet = 0.3; // metres around where he stands that nothing glints in: his weapon may be low, but not there

    readonly Foe king;
    readonly Findings findings;
    readonly double dt;
    Blow leap,
        coming;
    Clip clip;
    int cue;
    double at, // in his clip
        high, // off the floor, his paws
        paw, // and how much higher than where he is put
        gap,
        since,
        aloft, // how high the rules have him, and how far off
        off,
        left, // seconds until his blow lands
        busy, // and since he turned to it from something else
        low = double.MaxValue, // the lowest he was put since he hit the floor
        x, // where he is drawn
        z;
    bool whole = true,
        attacked; // from afar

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
        if (king.Body is FourLegged) // the clips of people skip a piece after a blow: see Moves.Follow
        {
            double went = f.At - at;
            if (goesOn && went > skip * dt && went < clip.Length / 2) // or he walks backwards, and is at the end of it again
                findings.Wrong($"{king.Name}: {clip} skips from {at:0.00} s to {f.At:0.00}");
            Stand(f, goesOn);
            Land(run, f);
        }
        Move(f);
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
            double highest = Enumerable.Range(0, (int)(f.Move.Length / dt)).Max(n => f.Move.Paws(n * dt));
            if (f.Move.Paws(f.At) < highest * top)
                findings.Wrong($"{king.Name}: comes down with {f.Move} from {f.At:0.00} s, and that is not where he is highest in it");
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
        double most = f.Beaten && !goesOn ? sinks : drop;
        if (clip != null && Math.Abs(now - high) > most)
            findings.Wrong($"{king.Name}: with {f.Move} his paws go {(now < high ? "down" : "up")} {most} m and more in a single frame");
        if (f.Beaten)
            Lie(f, now);
        high = now;
    }

    // now: how high his paws are. They may come up as he rolls on his side, which is after they were lowest, but he himself stays down once he has hit the floor
    void Lie(Figure f, double now)
    {
        double height = f.Body.Apply(0, 0, 0).Y;
        if (now < -sinks || now > sinks && (f.At == f.Move.Length || f.At < Lowest(f.Move)))
            findings.Wrong($"{king.Name}: goes down with his paws {now:0.00} m off the floor");
        if (since > king.Body.Downfall.Lands)
            low = Math.Min(low, height);
        if (height > low + sinks)
            findings.Wrong($"{king.Name}: hops up as he lies there");
        if (f.At == f.Move.Length)
            findings.Saw($"{king.Name} lay still");
    }

    // Seconds into it when his paws are lowest
    double Lowest(Clip clip) => Enumerable.Range(0, (int)(clip.Length / dt)).Select(n => n * dt).OrderBy(clip.Paws).First();

    // The rules say when a blow lands, and by then his clip has to be there
    void Land(Run run, Figure f)
    {
        busy = f.Cue == cue ? busy + f.Beat : 0;
        var attack = run.Fight?.Attack;
        if (
            attack != null
            && attack.Now == coming
            && left > 0
            && attack.Left <= 0
            && !attack.Parried
            && coming.Foe == king
            && !coming.IsWave
        )
        {
            var swing = king.Body.SwingOf(coming.Kind, attack.Index, coming.Far);
            if (f.Move != swing.Clip)
            {
                if (king.Thrown <= 0) // your combo throws him back
                    findings.Wrong($"{king.Name}: his blow lands with {swing.Clip}, and he plays {f.Move}");
            }
            else if (busy > turns)
                if ((swing.Lands - f.At) * Math.Sign(swing.Lands - swing.Wound) > rest) // his clip runs backwards in some
                    findings.Wrong($"{king.Name}: his blow lands at {swing.Lands:0.00} s of {f.Move}, and he is only at {f.At:0.00}");
                else
                    findings.Saw($"{king.Name} landed a blow on time");
        }
        coming = attack?.Now;
        left = attack?.Left ?? 0;
    }

    // Up close nothing holds him to a speed
    void Move(Figure f)
    {
        double fastest = f.Beaten ? Math.Max(slides, Maths.Hypot(king.Body.Flung.Drift, king.Body.Flung.Aside))
            : attacked ? steps
            : double.MaxValue,
            far = Maths.Hypot(f.Body.M03 - x, f.Body.M23 - z);
        if (clip != null && far > fastest * dt)
            findings.Wrong($"{king.Name}: is drawn {far:0.00} m further in a single frame, with {f.Move}");
        x = f.Body.M03;
        z = f.Body.M23;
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
        if (far && attacked && Math.Abs(king.Z - off) > runs * dt)
            findings.Wrong($"{king.Name}: is {Math.Abs(king.Z - off):0.0} m further in a single frame");
        attacked = far;
        aloft = king.Y;
        off = king.Z;
    }
}
