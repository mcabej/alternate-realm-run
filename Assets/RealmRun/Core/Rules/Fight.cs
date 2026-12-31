using System;
using System.Collections.Generic;
using System.Linq;
using static RealmRun.FightTuning;
using static RealmRun.Maths;
using static RealmRun.Tuning;

namespace RealmRun
{
    public sealed class Foe
    {
        public readonly FoeKind Kind;
        public double X, Y, Z;               // across the hall, off the floor, and how far in front of you
        public readonly double HomeX;        // where he stood at the start, which keeps their swaying out of step
        public double Hp, Guard; public readonly double MaxHp, MaxGuard;
        public double Side;                  // which side he waits on. 0 for the one in front
        public double Rest;                  // seconds until his guard starts to come back
        public double Open; public bool OpenByDodge; // seconds he is still open, and whether a dodge or a parry did it
        public double Recoil, Flinch, Thrown; // Thrown: seconds left of being thrown back by a combo
        public double Heat, Patience = 5;    // hits on a closed guard add heat. At this much he swings back at once
        public bool Dead;

        public Foe(FoeKind kind, double x, double z, double tough = 1, double more = 1)
        {
            var t = FightTuning.Of(kind); Kind = kind; X = HomeX = x; Z = z; Hp = MaxHp = t.Hp * more; Guard = MaxGuard = t.Guard * tough; Side = Math.Sign(x); if (kind >= FoeKind.Brute) Patience = 3;
        }
    }

    public sealed class Blow { public BlowKind Kind; public Foe Foe; public bool Far, Beaten; public double After; } // Beaten: you were out of its way as it landed

    public sealed class Attack
    {
        public Foe Foe; public List<Blow> Blows; public int Index; // the blow on its way
        public double Time;          // seconds since the last one landed
        public double Aim;           // where across the hall it will land
        public int Early;            // taps that came too soon
        public bool Parried;
        public int Flurry, Caught;   // cuts in the king's flurry, and how many you have parried
        public Blow Now => Blows[Index];
        public double Left => Now.After - Time;
    }

    public sealed class Combo { public Foe Foe; public string Keys = ""; public double Time, Left = BrokenTime; public bool Sharp = true; } // Sharp: every flick on the beat so far

    public sealed class Lunge { public Foe Foe; public double Time, Length; }

    public sealed class Fight
    {
        public List<Foe> Foes; public Foe Front; // the one who has stepped up to you
        public bool Boss; public Queue<FoeKind> More; public double FirstStrike;
        public Attack Attack; public Combo Combo;
        public double Time, Wait = 1.1, Done;    // Wait: seconds to the next attack. Done: seconds left once the last one falls
        public int Stage;                        // the king's, from 0
        public bool Far;                         // the king is away down the hall
        internal int Turn, KingStep; internal double Push; internal bool Drained; // Drained: a life has been won back with Drain
        public IEnumerable<Foe> Alive => Foes.Where(e => !e.Dead);
    }

    /// <summary>
    /// You stop, they come at you. Tap hits, a tap as the blow lands parries, red blows must be jumped, slid under or sidestepped.
    /// A parry or a dodged red blow leaves him open for a moment, and that is when hits count. Break his guard and you get a
    /// combo: two or three flicks, best on the beat.
    /// </summary>
    public sealed partial class Run
    {
        public Fight Fight; public Lunge Lunge; public int SwingSide = 1;
        double tapLock, commit, wantParry, quiet, late;

        // ---------- Starting and finishing ----------
        Item MakeArena(double d, int section, double level)
        {
            var i = new Item { Kind = ItemKind.Arena, D = d, Boss = section == Sections - 1 };
            if (section == 2) { i.Foes = new List<Foe> { new Foe(FoeKind.King, 0, 3.3, Gate.Tough, Gate.KingHp * (1 + (Depth - 1) * 0.12)) }; i.More = new List<FoeKind>(); return i; }
            int tier = level < 1.3 ? 0 : level < 2.1 ? 1 : level < 2.9 ? 2 : level < 3.7 ? 3 : level < 4.7 ? 4 : 5;
            i.Foes = Choose(Groups[tier][section]).Select((k, n) => new Foe(k, (n - 1) * 1.95, n == 1 ? 3.3 : 2.9, Gate.Tough)).ToList();
            i.More = FightTuning.More[tier][section].ToList();
            return i;
        }

        void StartFight(Item stop)
        {
            double share = Charge / FullCharge * Gate.First; stop.Done = true;
            Mode = Mode.Fight; D = stop.D; Y = 0; UpSpeed = 0; Wall = 0; Carry = 0; Grounded = true; SlideLeft = 0; TargetX = Clamp(TargetX, -3.1, 3.1); Safe = 0.4; tapLock = 0; Lunge = null; Charge = 0;
            Fight = new Fight { Foes = stop.Foes, Boss = stop.Boss, Wait = stop.Foes.Exists(e => e.Side == 0 && Big(e)) ? 0.5 : 1.1, More = new Queue<FoeKind>(stop.More), FirstStrike = share, Front = stop.Foes.Find(e => e.Side == 0) };
            foreach (var e in stop.Foes) e.Guard = e.MaxGuard * (1 - share);
            Events.Add(new GameEvent { Kind = EventKind.Fight, Number = (int)Math.Floor(share * 100 + 0.5), Flag = stop.Boss });
        }

        void EndFight()
        {
            if (Fight.Boss) { Mode = Mode.Win; Pay = WorkOutPay(); Pot += Pay; Say(EventKind.Win); return; }
            Fight = null; Mode = Mode.Run; Speed = 7; Safe = 0.5; ChainLeft = ChainTime; Say(EventKind.Go);
        }

        void Kill(Foe e)
        {
            var f = Fight; e.Dead = true; e.Hp = 0; AddChain();
            Events.Add(new GameEvent { Kind = EventKind.Kill, X = e.X, Z = e.Z, Foe = e.Kind });
            if (f.Attack != null && f.Attack.Foe == e) f.Attack = null;
            if (f.Attack == null) f.Wait = Math.Max(f.Wait, 0.45 + 0.4 * Gate.Rest);
            if (f.Front == e) NextUp();
            if (f.More.Count > 0)
            {
                var n = new Foe(f.More.Dequeue(), (f.Alive.Any(o => o.Side == -1) ? 1 : -1) * 2.5, 3, Gate.Tough) { Z = 9 };
                n.Guard *= 1 - f.FirstStrike; f.Foes.Add(n); Events.Add(new GameEvent { Kind = EventKind.Join, Foe = n.Kind });
                if (f.Front == null || f.Front.Dead) StepUp(n);
            }
            if (!f.Alive.Any()) { f.Done = f.Boss ? 0.7 : 0.75; f.Combo = null; }
        }

        void AddChain() { Chain++; BestChain = Math.Max(BestChain, Chain); }

        // ---------- Who is in front ----------
        /// <summary>Your taps go to whoever is open, otherwise to the one in front.</summary>
        public Foe Target()
        {
            Foe best = null; foreach (var e in Fight.Foes) if (!e.Dead && e.Open > 0 && (best == null || e.Open > best.Open)) best = e;
            return best ?? (Fight.Front != null && !Fight.Front.Dead ? Fight.Front : null);
        }

        List<Foe> Waiting() => Fight.Alive.Where(e => e != Fight.Front && e.Z < 5.8).ToList();

        void StepUp(Foe e)
        {
            var f = Fight; var old = f.Front; if (e == null || e == old) return;
            if (old != null && !old.Dead) old.Side = e.Side != 0 ? e.Side : 1;
            e.Side = 0; f.Front = e; Events.Add(new GameEvent { Kind = EventKind.Front, Foe = e.Kind });
        }

        void NextUp() => StepUp(Fight.Alive.OrderBy(e => Math.Abs(e.X - X) + e.Z).FirstOrDefault());

        // ---------- Tap: parry if a blow is about to land, otherwise strike ----------
        public double ParryWindow => Gate.Window * Hunter.Eye * Hand.Parry * (Has(Power.Steady) ? 1.4 : 1);
        double PerfectWindow => Math.Min(0.075, Gate.Window * 0.38);

        const double Never = 9;
        double Coming() // seconds until a blow you could parry
        {
            var a = Fight.Attack; return a != null && a.Now.Kind == BlowKind.Cut && !a.Parried && (a.Now.Far || Math.Abs(X - a.Aim) < 1.15) ? a.Left : Never;
        }
        bool InTime() => Coming() <= ParryWindow * (Fight.Attack != null && Fight.Attack.Early > 0 ? 0.45 : 1) && Fight.Attack != null && Fight.Attack.Early < 2;

        public void Tap()
        {
            if (Mode == Mode.Run) { TapOnRun(); return; }
            var f = Fight; if (Mode != Mode.Fight || f.Done != 0 || f.Combo != null || quiet > 0) return; // quiet: a second tap right after a parry is a nervous thumb, not a choice
            double left = Coming();
            if (left < Never && InTime()) { if (commit > 0) wantParry = 0.2; else Parry(f.Attack, Math.Abs(left) < PerfectWindow); return; }
            if (late > 0) { late = 0; Say(EventKind.Late); return; }
            bool press = CanPress(Target());
            if (left < Spoil) { f.Attack.Early++; Say(EventKind.Early); }
            if (tapLock > 0 || !Grounded) return;
            var e = Target(); if (e == null || e.Z > 5) return;
            var w = Hand; tapLock = w.Beat; commit = w.Commit; SlideLeft = 0; SwingSide = -SwingSide; Lunge = new Lunge { Foe = e, Length = w.Beat }; e.Flinch = 0.12;
            Events.Add(new GameEvent { Kind = EventKind.Hit, X = e.X, Z = e.Z, Flag = e.Open > 0, Pressed = press && e.Open <= 0 }); Freeze = Math.Max(Freeze, e.Open > 0 ? 0.035 : 0.02);
            if (e.Kind == FoeKind.Goon)
            {
                e.Hp -= 1; if (f.Attack != null && f.Attack.Foe == e) { f.Attack = null; f.Wait = 0.45; }
                if (e.Hp <= 0) Kill(e);
                return;
            }
            if (!Big(e) || e.Open <= 0) e.Heat += w.Hit;
            e.Rest = 2; Wear(e, w.Hit * (e.Open > 0 ? e.OpenByDodge ? w.Dodged : w.Parried : press ? Pressed : w.Guarded) * (Has(Power.Smash) ? 1.5 : 1));
            if (Big(e)) { if (!e.Dead && f.Combo == null && e.Open <= 0 && e.Heat >= e.Patience && (f.Attack == null || press && f.Attack.Index == 0)) Clash(e); return; }
            if (f.Attack != null || e.Dead || f.Combo != null || e.Open > 0) return;
            if (e.Heat >= e.Patience) { e.Patience = 3 + Math.Floor(Rand() * 3); StartAttack(e, 0.8); } // hammer on a closed guard and he swings back. Heavy hits provoke him sooner
        }

        void Parry(Attack a, bool perfect)
        {
            var e = a.Foe; a.Parried = true; tapLock = commit = wantParry = 0; quiet = 0.16; Lunge = null; SwingSide = -SwingSide; e.Recoil = 0.34; e.Rest = 2.4; Freeze = perfect ? 0.13 : 0.07; AddChain();
            Events.Add(new GameEvent { Kind = EventKind.Parry, X = e.X, Z = e.Z, Flag = perfect, Far = a.Now.Far }); Answer();
            if (a.Flurry > 0 && ++a.Caught >= a.Flurry) { Say(EventKind.Flurry); BreakGuard(e); return; }
            if (a.Now.Far) { e.Guard = Math.Max(1, e.Guard - (perfect ? 5 : 3)); return; } // his own wave goes back at him. It cannot break him while he is out of reach
            if (perfect && a.Flurry == 0) a.Blows = a.Blows.Where((b, i) => i <= a.Index || b.Foe != e).ToList(); // a perfect one stops the rest of his attack
            if (e.Kind == FoeKind.Goon) { Kill(e); return; } // a parried goon is finished
            e.Open = perfect ? OpenPerfect : OpenGood; e.OpenByDodge = false; Wear(e, perfect ? 5 : 3);
        }

        void Answer() { Blows++; Answered++; }
        void Wear(Foe e, double n) { e.Guard -= n * Hunter.Might; if (e.Guard <= 0) BreakGuard(e); }

        void BreakGuard(Foe e)
        {
            var f = Fight; e.Guard = 0; StepUp(e); f.Attack = null; f.Far = false; f.Combo = new Combo { Foe = e, Left = Big(e) ? BigBrokenTime : BrokenTime }; SlideLeft = 0; Freeze = 0.12; Lunge = null;
            Events.Add(new GameEvent { Kind = EventKind.Break, X = e.X, Z = e.Z });
        }

        // ---------- Combos ----------
        public static string SwapSides(string keys) => keys.Replace('l', '*').Replace('r', 'l').Replace('*', 'r');

        /// <summary>Whether these flicks could still turn into this combo.</summary>
        public static bool Fits(ComboKind k, string keys)
        {
            string all = FightTuning.Of(k).Keys; return all.StartsWith(keys, StringComparison.Ordinal) || SwapSides(all).StartsWith(keys, StringComparison.Ordinal);
        }

        /// <summary>A flick of a combo: l, r, u or d.</summary>
        public void Flick(char way)
        {
            var c = Fight?.Combo; if (c == null || Mode != Mode.Fight) return;
            if (c.Keys != "") { if (c.Time < 0.09) return; if (Math.Abs(c.Time - BeatTime) > Gate.Beat * Hunter.Eye) c.Sharp = false; }
            bool onBeat = c.Sharp; c.Keys += way; c.Time = 0; c.Left = 1.15; c.Foe.Flinch = 0.14; SwingSide = way == 'r' ? 1 : -1; Lunge = new Lunge { Foe = c.Foe, Length = 0.3 }; Freeze = 0.04;
            Events.Add(new GameEvent { Kind = EventKind.Slash, X = c.Foe.X, Z = c.Foe.Z, Flag = onBeat, Way = way });
            bool any = false;
            foreach (var k in Hunter.Moves) if (Fits(k, c.Keys)) { any = true; if (FightTuning.Of(k).Keys.Length == c.Keys.Length) { FinishCombo(k); return; } }
            if (!any) FinishCombo(null);
        }

        void FinishCombo(ComboKind? kind)
        {
            var f = Fight; var c = f.Combo; var e = c.Foe; bool sharp = kind != null && c.Sharp; double more = Has(Power.Heavy) ? 1.5 : 1, damage = 1;
            if (kind != null) { var t = FightTuning.Of(kind.Value); damage = sharp ? t.Sharp : t.Damage; Combos++; }
            damage *= more * Hunter.Might; f.Combo = null; f.Wait = 0.75; Freeze = kind != null ? 0.13 : 0.05;
            Events.Add(new GameEvent { Kind = EventKind.Combo, Combo = kind, Flag = sharp, X = e.X, Z = e.Z });
            var others = f.Alive.Where(o => o != e).ToList();
            if (kind == ComboKind.Sweep) foreach (var o in others)
            {
                o.Flinch = 0.2; if (o.Kind == FoeKind.Goon) Kill(o); else { o.Rest = 2; o.Guard = Math.Max(1, o.Guard - (sharp ? 7 : 4)); }
            }
            double floor = e.Kind == FoeKind.King && f.Stage < 2 ? e.MaxHp * (2 - f.Stage) / 3 : 0; // no stage of the king can be skipped
            e.Hp = Math.Max(floor, e.Hp - damage);
            if (e.Hp <= 0)
            {
                Kill(e); if (sharp && !Gate.NoHeal && Lives < MaxLives) { Lives++; Say(EventKind.Life); }
            }
            else
            {
                e.Guard = e.MaxGuard * (kind == null ? 0.6 : kind == ComboKind.Sunder ? sharp ? 0.35 : 0.55 : 1); if (!Big(e)) e.Heat = 0;
                if (floor > 0 && e.Hp <= floor) { f.Stage++; f.KingStep = 0; Events.Add(new GameEvent { Kind = EventKind.Stage, Number = f.Stage }); }
                if (Big(e)) ThrowBack(e);
            }
            if (kind == ComboKind.Drain && sharp && !f.Drained && Lives < MaxLives) { f.Drained = true; Lives++; Say(EventKind.Life); }
            if (kind != ComboKind.Shove) return;
            var next = others.Where(o => !o.Dead).OrderBy(o => Math.Abs(o.X - e.X)).FirstOrDefault();
            if (next != null) { if (next.Kind == FoeKind.Goon) Kill(next); else BreakGuard(next); }
        }

        // ---------- Their side ----------
        void StartAttack(Foe e, double quick = 1, BlowPlan[] set = null) // set: these blows and nothing else
        {
            var f = Fight; double pace = Gate.Pace * (1 - Math.Min(0.2, Again * 0.05));
            double Vary() => 1 + (Rand() - 0.35) * Gate.Twist;
            KingMove plan = null; BlowPlan[] moves;
            if (set != null) moves = set;
            else if (e.Kind == FoeKind.King) { var list = FightTuning.King[f.Stage]; plan = list[f.KingStep++ % list.Length]; moves = plan.Blows; }
            else moves = e == f.Front ? Choose(Gate.Level < 1.5 && e.Kind == FoeKind.Blade ? EasyBlade : MovesOf(e.Kind)) : FromTheSide;
            bool far = plan != null && plan.Far, flurry = plan != null && plan.Flurry;
            var blows = new List<Blow>();
            for (int i = 0; i < moves.Length; i++) blows.Add(new Blow { Kind = moves[i].Kind, Foe = e, Far = far, After = moves[i].After * (far ? Math.Max(0.8, pace) : pace) * (i > 0 ? 1 : quick) * Vary() });
            if (plan == null && set == null) for (double joint = Gate.Joint; joint > 0 || joint == Gate.Joint; joint--) if (Rand() < joint) // sometimes others follow straight on
            {
                var mates = f.Alive.Where(o => o != e && o.Z < 5.8).ToList(); if (mates.Count == 0) Rand();
                else { var mate = Choose(mates); blows.Add(new Blow { Kind = BlowKind.Cut, Foe = mate, After = Math.Max(0.5, 0.95 * pace * Vary()) }); }
            }
            for (int i = 0; i < blows.Count; i++) // never too quick to read. Two jumps in a row need time to land
            {
                var b = blows[i]; double least = Gate.Lead + 0.04;
                if (b.Far && i == 0) least = Math.Max(least, WaveTime + 0.45);
                if (b.Far && b.Kind == BlowKind.Slam) least = Math.Max(least, LeapTime + 0.45);
                if (i > 0 && b.Kind == BlowKind.Low && blows[i - 1].Kind == BlowKind.Low) least = Math.Max(least, 0.76);
                b.After = Math.Max(least, b.After);
            }
            f.Far = far; f.Attack = new Attack { Foe = e, Aim = X, Blows = blows, Flurry = flurry ? blows.Count : 0 }; if (!Big(e)) e.Heat = 0;
            Events.Add(new GameEvent { Kind = EventKind.Wind, Foe = e.Kind, Flag = e != f.Front, Far = far, IsFlurry = flurry });
        }

        static double Toward(double v, double to, double by) => v + Clamp(to - v, -by, by);

        void Place(Foe e, double dt) // where he wants to stand
        {
            var f = Fight; var a = f.Attack; bool mine = a != null && a.Foe == e, front = f.Front == e; double deep = 1.75 + (FightTuning.Of(e.Kind).Size - 1), x, z, fast = 2.6;
            if (f.Far && e.Kind == FoeKind.King) // away down the hall, then back through the air onto the spot you stood on
            {
                if (a != null && a.Now.Kind == BlowKind.Slam && a.Left < LeapTime)
                {
                    double p = Clamp(1 - a.Left / LeapTime, 0, 1); e.X = Lerp(e.X, a.Aim, p); e.Z = Lerp(AwayAt, deep + 0.2, p); e.Y = Math.Sin(p * Math.PI) * 3.2; return;
                }
                e.X = Toward(e.X, Clamp(X, -1.6, 1.6), 3 * dt); e.Z = Toward(e.Z, AwayAt, 13 * dt);
                e.Y = e.Z < AwayAt - 0.05 ? Math.Sin(Clamp((e.Z - 2) / (AwayAt - 2), 0, 1) * Math.PI) * 1.3 : 0; return;
            }
            if (front && Big(e)) { PlaceBig(e, mine, dt); return; }
            if (mine) { x = front ? Clamp(X, -2.6, 2.6) : Clamp(X + e.Side * 1.15, -3, 3); z = front ? deep : deep - 0.15; fast = 6.5; }
            else if (e.Open > 0) { x = e.X; z = Math.Min(e.Z, 2.6); }
            else if (front) { x = Clamp(X * 0.8, -2, 2); z = a != null ? 3.5 : 2.8; fast = 3.4; }
            else { x = e.Side * (2.45 + Math.Sin(f.Time * 0.9 + e.Side) * 0.3); z = 4.7 + Math.Cos(f.Time * 0.7 + e.Side) * 0.25; }
            e.X = Toward(e.X, x, fast * dt); e.Z = Lerp(e.Z, z, 1 - Math.Exp(-(mine ? 5 : 3.5) * dt)); e.Y = 0;
        }

        void StepFight(double dt)
        {
            var f = Fight; f.Time += dt;
            tapLock = Math.Max(0, tapLock - dt); commit = Math.Max(0, commit - dt); quiet = Math.Max(0, quiet - dt); late = Math.Max(0, late - dt); wantParry = Math.Max(0, wantParry - dt);
            if (Lunge != null && (Lunge.Time += dt) > Lunge.Length) Lunge = null;
            foreach (var e in f.Foes) { e.Flinch = Math.Max(0, e.Flinch - dt); e.Open = Math.Max(0, e.Open - dt); e.Recoil = Math.Max(0, e.Recoil - dt); e.Thrown = Math.Max(0, e.Thrown - dt); }
            if (f.Done != 0) { if ((f.Done -= dt) <= 0) EndFight(); return; }
            if (f.Combo != null) { StepCombo(f, dt); return; }
            foreach (var e in f.Foes) if (!e.Dead)
            {
                Place(e, dt); if ((e.Rest -= dt) < 0 && e.MaxGuard > 0 && !f.Far) e.Guard = Math.Min(e.MaxGuard, e.Guard + 1.8 * dt); // leave him alone and he gets his guard back
            }
            if (f.Attack == null) StepWait(f, dt); else StepAttack(f, f.Attack, dt);
        }

        void StepCombo(Fight f, double dt)
        {
            var c = f.Combo; c.Time += dt; foreach (var e in f.Foes) if (!e.Dead && e != c.Foe) Place(e, dt);
            if ((c.Left -= dt) > 0) return;
            if (c.Keys != "") FinishCombo(null); else { c.Foe.Guard = c.Foe.MaxGuard * 0.5; f.Combo = null; f.Wait = 0.5; Say(EventKind.Missed); }
        }

        void StepWait(Fight f, double dt)
        {
            f.Push = Math.Abs(TargetX) > 2.9 ? f.Push + dt : 0; // push against an edge to call out whoever is waiting there
            if (f.Push > 0.15) { var e = Waiting().Find(o => o.Side == Math.Sign(TargetX)); if (e != null) { StepUp(e); f.Push = -1; } }
            if ((f.Wait -= dt) > 0) return;
            var near = Waiting(); int often = Gate.Level < 2 ? 3 : 2; f.Turn++;
            if (f.Front.Z > 4.4 && near.Count == 0) return;
            StartAttack(near.Count > 0 && (f.Turn % often == 0 || f.Front.Z > 4.4) ? Choose(near) : f.Front);
        }

        void StepAttack(Fight f, Attack a, double dt)
        {
            a.Time += dt; var b = a.Now; double left = a.Left;
            if (left > (b.Kind == BlowKind.Slam ? 0.5 : 0.16)) a.Aim += Clamp(X - a.Aim, -8.5 * dt, 8.5 * dt); // he follows you until he commits
            if (wantParry > 0 && commit <= 0 && InTime()) Parry(a, false);
            if (f.Attack != a) return;
            if (left < 0.03)
            {
                bool inLine = b.Far && b.Kind == BlowKind.Cut || Math.Abs(X - a.Aim) < (b.Kind == BlowKind.Slam ? 0.95 : 1.15);
                if (b.Kind == BlowKind.Cut ? a.Parried || !inLine : b.Kind == BlowKind.Low ? Y > 0.35 : b.Kind == BlowKind.High ? SlideLeft > 0 : !inLine) b.Beaten = true;
            }
            if (left > -LateBy) return;
            bool leap = b.Far && b.Kind == BlowKind.Slam, wave = b.Far && !leap;
            if (b.Beaten)
            {
                if (!a.Parried)
                {
                    Answer(); Events.Add(new GameEvent { Kind = EventKind.Dodge, Blow = b.Kind, Flag = !wave });
                    if (b.Kind != BlowKind.Cut) { a.Foe.Open = wave ? 0 : OpenDodge * (b.Far ? 1.6 : 1); a.Foe.OpenByDodge = true; a.Foe.Rest = 1.5; }
                }
            }
            else if (Hurt(HurtBy.CutBlow + (int)b.Kind)) { Blows++; late = b.Kind == BlowKind.Cut ? 0.16 : 0; if (Mode != Mode.Fight) return; }
            a.Index++; a.Time -= b.After; a.Early = 0; a.Parried = false;
            while (a.Index < a.Blows.Count && a.Now.Foe.Dead) a.Index++;
            Events.Add(new GameEvent { Kind = EventKind.Swing, Blow = b.Kind, Flag = leap });
            if (a.Index < a.Blows.Count) { a.Foe = a.Now.Foe; return; }
            f.Attack = null; f.Far = false; foreach (var e in f.Foes) e.Y = 0;
            if (Big(f.Front)) { f.Wait = BigRest(b.Beaten); return; }
            f.Wait = Math.Max(Between(0.3, 0.8) * Gate.Rest, b.Beaten ? 0.5 * Gate.Rest + 0.3 : 0);
        }
    }
}
