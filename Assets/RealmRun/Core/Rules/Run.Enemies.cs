using System;
using System.Collections.Generic;
using System.Linq;
using static RealmRun.FightTuning;
using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>Their side of a fight: who attacks, when, and where they stand.</summary>
    public sealed partial class Run
    {
        // ---------- Their side ----------
        void StartAttack(Foe e, double quick = 1, BlowPlan[] set = null) // set: these blows and nothing else
        {
            var f = Fight;
            double pace = Gate.Pace * (1 - Math.Min(0.2, Again * 0.05));
            double Vary() => 1 + (chance.Next() - 0.35) * Gate.Twist;
            KingMove plan = null;
            BlowPlan[] moves;
            if (set != null)
                moves = set;
            else if (e.Kind == FoeKind.King)
            {
                var list = FightTuning.King[f.Stage];
                plan = list[f.KingStep++ % list.Length];
                moves = plan.Blows;
            }
            else
                moves = e == f.Front ? chance.Pick(Gate.Level < 1.5 && e.Kind == FoeKind.Blade ? EasyBlade : MovesOf(e.Kind)) : FromTheSide;
            bool far = plan != null && plan.Far,
                flurry = plan != null && plan.Flurry;
            var blows = new List<Blow>();
            for (int i = 0; i < moves.Length; i++)
                blows.Add(
                    new Blow
                    {
                        Kind = moves[i].Kind,
                        Foe = e,
                        Far = far,
                        After = moves[i].After * (far ? Math.Max(0.8, pace) : pace) * (i > 0 ? 1 : quick) * Vary(),
                    }
                );
            if (plan == null && set == null)
                for (double joint = Gate.Joint; joint > 0 || joint == Gate.Joint; joint--)
                    if (chance.Next() < joint) // sometimes others follow straight on
                    {
                        var mates = f.Alive.Where(o => o != e && o.Z < 5.8).ToList();
                        if (mates.Count == 0)
                            chance.Next();
                        else
                        {
                            var mate = chance.Pick(mates);
                            blows.Add(
                                new Blow
                                {
                                    Kind = BlowKind.Cut,
                                    Foe = mate,
                                    After = Math.Max(0.5, 0.95 * pace * Vary()),
                                }
                            );
                        }
                    }
            for (int i = 0; i < blows.Count; i++) // never too quick to read. Two jumps in a row need time to land
            {
                var b = blows[i];
                double least = Gate.Lead + 0.04;
                if (b.Far && i == 0)
                    least = Math.Max(least, WaveTime + 0.45);
                if (b.Far && b.Kind == BlowKind.Slam)
                    least = Math.Max(least, LeapTime + 0.45);
                if (i > 0 && b.Kind == BlowKind.Low && blows[i - 1].Kind == BlowKind.Low)
                    least = Math.Max(least, 0.76);
                b.After = Math.Max(least, b.After);
            }
            f.Far = far;
            f.Attack = new Attack
            {
                Foe = e,
                Aim = You.X,
                Blows = blows,
                Flurry = flurry ? blows.Count : 0,
            };
            if (!Big(e))
                e.Heat = 0;
            Moment.Add(
                new GameEvent
                {
                    Kind = EventKind.Wind,
                    Foe = e.Kind,
                    Flag = e != f.Front,
                    Far = far,
                    IsFlurry = flurry,
                }
            );
        }

        static double Toward(double v, double to, double by) => v + Clamp(to - v, -by, by);

        void Place(Foe e, double dt) // where he wants to stand
        {
            var f = Fight;
            var a = f.Attack;
            bool mine = a != null && a.Foe == e,
                front = f.Front == e;
            double deep = 1.75 + (FightTuning.Of(e.Kind).Size - 1),
                x,
                z,
                fast = 2.6;
            if (f.Far && e.Kind == FoeKind.King) // away down the hall, then back through the air onto the spot you stood on
            {
                if (a != null && a.Now.Kind == BlowKind.Slam && a.Left < LeapTime)
                {
                    double p = Clamp(1 - a.Left / LeapTime, 0, 1);
                    e.X = Lerp(e.X, a.Aim, p);
                    e.Z = Lerp(AwayAt, deep + 0.2, p);
                    e.Y = Math.Sin(p * Math.PI) * 3.2;
                    return;
                }
                e.X = Toward(e.X, Clamp(You.X, -1.6, 1.6), 3 * dt);
                e.Z = Toward(e.Z, AwayAt, 13 * dt);
                e.Y = e.Z < AwayAt - 0.05 ? Math.Sin(Clamp((e.Z - 2) / (AwayAt - 2), 0, 1) * Math.PI) * 1.3 : 0;
                return;
            }
            if (front && Big(e))
            {
                PlaceBig(e, mine, dt);
                return;
            }
            if (mine)
            {
                x = front ? Clamp(You.X, -2.6, 2.6) : Clamp(You.X + e.Side * 1.15, -3, 3);
                z = front ? deep : deep - 0.15;
                fast = 6.5;
            }
            else if (e.Open > 0)
            {
                x = e.X;
                z = Math.Min(e.Z, 2.6);
            }
            else if (front)
            {
                x = Clamp(You.X * 0.8, -2, 2);
                z = a != null ? 3.5 : 2.8;
                fast = 3.4;
            }
            else
            {
                x = e.Side * (2.45 + Math.Sin(f.Time * 0.9 + e.Side) * 0.3);
                z = 4.7 + Math.Cos(f.Time * 0.7 + e.Side) * 0.25;
            }
            e.X = Toward(e.X, x, fast * dt);
            e.Z = Lerp(e.Z, z, 1 - Math.Exp(-(mine ? 5 : 3.5) * dt));
            e.Y = 0;
        }

        void StepFight(double dt)
        {
            var f = Fight;
            f.Time += dt;
            tapLock = Math.Max(0, tapLock - dt);
            commit = Math.Max(0, commit - dt);
            quiet = Math.Max(0, quiet - dt);
            late = Math.Max(0, late - dt);
            wantParry = Math.Max(0, wantParry - dt);
            if (Lunge != null && (Lunge.Time += dt) > Lunge.Length)
                Lunge = null;
            foreach (var e in f.Foes)
            {
                e.Flinch = Math.Max(0, e.Flinch - dt);
                e.Open = Math.Max(0, e.Open - dt);
                e.Recoil = Math.Max(0, e.Recoil - dt);
                e.Thrown = Math.Max(0, e.Thrown - dt);
            }
            if (f.Done != 0)
            {
                if ((f.Done -= dt) <= 0)
                    EndFight();
                return;
            }
            if (f.Combo != null)
            {
                StepCombo(f, dt);
                return;
            }
            foreach (var e in f.Foes)
                if (!e.Dead)
                {
                    Place(e, dt);
                    // leave him alone and he gets his guard back
                    if ((e.Rest -= dt) < 0 && e.MaxGuard > 0 && !f.Far)
                        e.Guard = Math.Min(e.MaxGuard, e.Guard + 1.8 * dt);
                }
            if (f.Attack == null)
                StepWait(f, dt);
            else
                StepAttack(f, f.Attack, dt);
        }

        void StepCombo(Fight f, double dt)
        {
            var c = f.Combo;
            c.Time += dt;
            foreach (var e in f.Foes)
                if (!e.Dead && e != c.Foe)
                    Place(e, dt);
            if ((c.Left -= dt) > 0)
                return;
            if (c.Keys != "")
                FinishCombo(null);
            else
            {
                c.Foe.Guard = c.Foe.MaxGuard * 0.5;
                f.Combo = null;
                f.Wait = 0.5;
                Moment.Say(EventKind.Missed);
            }
        }

        void StepWait(Fight f, double dt)
        {
            f.Push = Math.Abs(You.TargetX) > 2.9 ? f.Push + dt : 0; // push against an edge to call out whoever is waiting there
            if (f.Push > 0.15)
            {
                var e = Waiting().Find(o => o.Side == Math.Sign(You.TargetX));
                if (e != null)
                {
                    StepUp(e);
                    f.Push = -1;
                }
            }
            if ((f.Wait -= dt) > 0)
                return;
            var near = Waiting();
            int often = Gate.Level < 2 ? 3 : 2;
            f.Turn++;
            if (f.Front.Z > 4.4 && near.Count == 0)
                return;
            StartAttack(near.Count > 0 && (f.Turn % often == 0 || f.Front.Z > 4.4) ? chance.Pick(near) : f.Front);
        }

        void StepAttack(Fight f, Attack a, double dt)
        {
            a.Time += dt;
            var b = a.Now;
            double left = a.Left;
            // he follows you until he commits
            if (left > (b.Kind == BlowKind.Slam ? 0.5 : 0.16))
                a.Aim += Clamp(You.X - a.Aim, -8.5 * dt, 8.5 * dt);
            if (wantParry > 0 && commit <= 0 && InTime())
                Parry(a, false);
            if (f.Attack != a)
                return;
            if (left < 0.03)
            {
                bool inLine = b.Far && b.Kind == BlowKind.Cut || Math.Abs(You.X - a.Aim) < (b.Kind == BlowKind.Slam ? 0.95 : 1.15);
                if (
                    b.Kind == BlowKind.Cut ? a.Parried || !inLine
                    : b.Kind == BlowKind.Low ? You.Y > 0.35
                    : b.Kind == BlowKind.High ? You.SlideLeft > 0
                    : !inLine
                )
                    b.Beaten = true;
            }
            if (left > -LateBy)
                return;
            bool leap = b.Far && b.Kind == BlowKind.Slam,
                wave = b.Far && !leap;
            if (b.Beaten)
            {
                if (!a.Parried)
                {
                    Tally.AddBlow(true);
                    Moment.Add(
                        new GameEvent
                        {
                            Kind = EventKind.Dodge,
                            Blow = b.Kind,
                            Flag = !wave,
                        }
                    );
                    if (b.Kind != BlowKind.Cut)
                    {
                        a.Foe.Open = wave ? 0 : OpenDodge * (b.Far ? 1.6 : 1);
                        a.Foe.OpenByDodge = true;
                        a.Foe.Rest = 1.5;
                    }
                }
            }
            else if (Health.Hurt(b.Kind))
            {
                Tally.AddBlow(false);
                late = b.Kind == BlowKind.Cut ? 0.16 : 0;
                if (Mode != Mode.Fight)
                    return;
            }
            a.Index++;
            a.Time -= b.After;
            a.Early = 0;
            a.Parried = false;
            while (a.Index < a.Blows.Count && a.Now.Foe.Dead)
                a.Index++;
            Moment.Add(
                new GameEvent
                {
                    Kind = EventKind.Swing,
                    Blow = b.Kind,
                    Flag = leap,
                }
            );
            if (a.Index < a.Blows.Count)
            {
                a.Foe = a.Now.Foe;
                return;
            }
            f.Attack = null;
            f.Far = false;
            foreach (var e in f.Foes)
                e.Y = 0;
            if (Big(f.Front))
            {
                f.Wait = BigRest(b.Beaten);
                return;
            }
            f.Wait = Math.Max(chance.Between(0.3, 0.8) * Gate.Rest, b.Beaten ? 0.5 * Gate.Rest + 0.3 : 0);
        }
    }
}
