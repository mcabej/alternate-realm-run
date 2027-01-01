using System;
using System.Collections.Generic;
using static RealmRun.Maths;
using static RealmRun.Tuning;

namespace RealmRun
{
    /// <summary>Blows on their way.</summary>
    public sealed partial class Ears
    {
        // ---------- Blows on their way ----------
        sealed class Threat
        {
            public bool Warned,
                Swung,
                Called,
                Landed;
            public double Left = 9;
        }

        Blow seen;
        Threat threat;
        readonly Dictionary<Item, Threat> threats = new Dictionary<Item, Threat>();
        readonly List<Item> gone = new List<Item>();

        static Cue SwingOf(FoeKind k) =>
            k == FoeKind.King ? Cue.WindKing
            : k == FoeKind.Brute ? Cue.WindHeavy
            : k == FoeKind.Blade ? Cue.WindBlade
            : Cue.WindLight;

        // Starts a cue so that its peak falls as the blow lands. If there is no longer time for all of it, the front is left off
        bool Ahead(Cue cue, double left, double dt, double louder, double x)
        {
            double wait = left - Cues.Of(cue).Peak;
            if (wait > dt)
                return false;
            Say(cue, louder, x, delay: Math.Max(0, wait), skip: Math.Max(0, -wait));
            return true;
        }

        void Watch(Fight f, double dt)
        {
            var b = f.Attack?.Now;
            if (b != seen)
            {
                if (threat != null && threat.Swung && threat.Left > 0.08)
                    Hush = true;
                seen = b;
                threat = b != null ? new Threat() : null;
            }
            if (b == null || f.Attack.Parried)
                return;
            double left = f.Attack.Left / session.Pace,
                x = b.Foe.X;
            if (left > threat.Left + 0.1 && threat.Left < 9)
            {
                Hush |= threat.Swung || threat.Warned;
                threat = new Threat();
            }
            threat.Left = left; // a lesson has just slowed time down, so his swing starts again
            bool red = b.Kind != BlowKind.Cut,
                leap = b.Far && b.Kind == BlowKind.Slam;
            if (red && !threat.Warned)
                threat.Warned = Ahead(Cue.Warn, left, dt, 0, 0);
            if (!threat.Called && left < 0.46)
            {
                threat.Called = true;
                Effort(b.Foe.Kind, x, f.Attack.Flurry > 0 ? 0.6 : 1);
            }
            if (!threat.Swung)
                threat.Swung = Ahead(b.Far && !leap ? Cue.Wave : SwingOf(b.Foe.Kind), left, dt, red && !b.Far ? -3 : 0, x);
            if (b.Kind == BlowKind.Slam && !threat.Landed && left < dt)
            {
                threat.Landed = true;
                Say(leap ? Cue.KingLand : Cue.Slam, 0, x, delay: Math.Max(0, left));
            }
        }

        // The same for the crowd: the duels you can parry, the ones who swing at you in red, the small ones that leap and the lancers
        void Watch(Run run, double dt)
        {
            double saw = 0,
                pan = 0;
            for (int n = run.First; n < run.Items.Count; n++)
            {
                var i = run.Items[n];
                double away = i.D - run.D;
                if (away > 60)
                    break;
                if (i.Done)
                    continue;
                if (i.Kind == ItemKind.Saw)
                {
                    double near = Clamp(1 - Math.Abs(away) / (away > 0 ? 26 : 9), 0, 1);
                    near *= near;
                    if (near > saw)
                    {
                        saw = near;
                        pan = Clamp((i.X - run.X) / HalfWidth, -1, 1) * 0.6;
                    }
                    continue;
                }
                if (away < -3 || i.Kind > ItemKind.Climber)
                    continue;
                threats.TryGetValue(i, out var t);
                if (i.Coming)
                {
                    if (t == null || i.Due > t.Left + 0.1)
                        threats[i] = t = new Threat();
                    double left = t.Left = i.Due / session.Pace;
                    if (left < 0.4 && !t.Called)
                    {
                        t.Called = true;
                        if (i.Kind == ItemKind.Enemy)
                            Effort(FoeKind.Goon, i.X, 0.5);
                    }
                    if (!t.Swung)
                        t.Swung = Ahead(Cue.WindLight, left, dt, 1, i.X - run.X);
                }
                else if (i.Swung > 0 && i.Beaten <= 0 && !i.Past && t == null)
                {
                    threats[i] = new Threat { Swung = true };
                    if (Math.Abs(i.X - run.X) < 2.6)
                    {
                        if (i.Kind == ItemKind.Climber)
                            Say(Cue.MinionHiss, 0, i.X);
                        else
                            Say(Cue.WindLight, -2, i.X - run.X, -2);
                    }
                }
                else if (i.Kind == ItemKind.Lancer && i.Charge == 2 && t == null)
                {
                    threats[i] = new Threat();
                    Say(Cue.Charge, 0, i.X);
                }
            }
            sawNear = saw;
            if (saw > 0)
                SawPan = pan;
            if (threats.Count > 12)
            {
                foreach (var i in threats.Keys)
                    if (i.Done || i.D < run.D - 4)
                        gone.Add(i);
                foreach (var i in gone)
                    threats.Remove(i);
                gone.Clear();
            }
        }

        double sawNear;
    }
}
