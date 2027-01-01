using System;
using System.Collections.Generic;
using System.Linq;
using RealmRun;

/// <summary>Watches whoever is beaten on his way down, in the picture of one run.</summary>
sealed class Corpses
{
    const double pull = 16,
        lost = -1,
        longest = 1.2, // seconds anybody lies there, with the time it takes him to crumble
        still = 0.5; // seconds until he has slid to a stop

    sealed class Corpse
    {
        public Role Role;
        public Vec At;
        public double Y,
            Floor,
            Speed,
            Lay;
        public bool Fell;
    }

    readonly Findings findings;
    readonly Dictionary<object, double> alive = new Dictionary<object, double>();
    readonly Dictionary<object, Corpse> down = new Dictionary<object, Corpse>();

    public Corpses(Findings findings) => this.findings = findings;

    static bool Flies(Role role) => role == Flyers.Gull || role == Flyers.Harpy || role == Flyers.Roc;

    public void Watch(Run run, Look look)
    {
        foreach (var f in look.Cast.Where(f => f.Who is Mob || f.Who is Foe))
        {
            var at = f.Body.Apply(0, 0, 0);
            if (!f.Beaten)
                alive[f.Who] = at.Y;
            else
                Watch(run, f, at, f.Beat);
        }
        foreach (object who in down.Keys.Except(look.Cast.Where(f => f.Beaten).Select(f => f.Who)).ToList())
        {
            End(down[who]);
            down.Remove(who);
        }
    }

    void Watch(Run run, Figure f, Vec at, double dt)
    {
        if (!down.TryGetValue(f.Who, out var c))
        {
            down[f.Who] = c = new Corpse
            {
                Role = f.Role,
                At = at,
                Y = alive.GetValueOrDefault(f.Who, at.Y),
            };
            if (Math.Abs(c.Y - at.Y) > 0.25)
                findings.Wrong($"a {f.Role} is beaten at {c.Y:0.0} high and begins to fall at {at.Y:0.0}");
        }
        bool past = Math.Abs(at.X) > Edges.Room;
        double floor = past ? Course.Bottomless : run.Course.FloorWithin(at.X, -at.Z);
        if (dt > 0)
        {
            double speed = (at.Y - c.Y) / dt;
            if (speed - c.Speed < -pull * dt - 0.01 && c.Speed < 0)
                findings.Wrong($"a {f.Role} is pulled down faster than a body falls");
            if (Flies(f.Role))
                Flyer(f, c, at, floor, speed, dt);
            else if (past && speed >= 0 && c.Speed < 0)
                findings.Wrong($"a {f.Role} lies on nothing, beyond the edge");
            else if (past && speed < 0)
                findings.Saw("walker thrown over the edge");
            c.Speed = speed;
        }
        c.At = at;
        c.Y = at.Y;
        c.Floor = floor;
    }

    void Flyer(Figure f, Corpse c, Vec at, double floor, double speed, double dt)
    {
        bool lies = Math.Abs(at.Y - floor) < 0.01;
        if (speed > 0.01 && !lies) // he may slide up a ramp
            findings.Wrong($"a beaten {f.Role} goes up");
        if (speed < 0)
            c.Fell = true;
        if (lies)
        {
            c.Lay += dt;
            if (c.Lay > longest)
                findings.Wrong($"a beaten {f.Role} does not go away");
            if (c.Lay > still && Math.Sqrt(Math.Pow(at.X - c.At.X, 2) + Math.Pow(at.Z - c.At.Z, 2)) > 1.5 * dt)
                findings.Wrong($"a beaten {f.Role} slides on and on");
        }
        else if (speed > -0.001 && at.Y > lost)
            findings.Wrong($"a beaten {f.Role} hangs in the air");
        if (!lies && at.Y > lost && f.Gone > 0 && c.Lay == 0)
            findings.Wrong($"a {f.Role} crumbles before it is down");
    }

    void End(Corpse c)
    {
        if (!Flies(c.Role))
            return;
        if (c.Y < lost)
        {
            findings.Saw($"{c.Role} fell into a gap");
            return;
        }
        if (Math.Abs(c.Y - c.Floor) > 0.01)
            findings.Wrong($"a beaten {c.Role} is gone at {c.Y:0.0} high, before it is down");
        else if (!c.Fell || c.Lay < 0.4)
            findings.Wrong($"a beaten {c.Role} does not fall and lie there");
        else
            findings.Saw($"{c.Role} fell and lay there");
    }
}
