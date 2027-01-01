using System;
using System.Collections.Generic;
using System.Linq;
using static RealmRun.FightTuning;
using static RealmRun.Maths;
using static RealmRun.Tuning;

namespace RealmRun
{
    /// <summary>
    /// You stop, they come at you. Tap hits, a tap as the blow lands parries, red blows must be jumped, slid under or sidestepped.
    /// A parry or a dodged red blow leaves him open for a moment, and that is when hits count. Break his guard and you get a
    /// combo: two or three flicks, best on the beat.
    /// </summary>
    public sealed partial class Run
    {
        public Fight Fight;
        public Lunge Lunge;
        public int SwingSide = 1;
        double tapLock,
            commit,
            wantParry,
            quiet,
            late;

        // ---------- Starting and finishing ----------
        Item MakeArena(double d, int section, double level)
        {
            var i = new Item
            {
                Kind = ItemKind.Arena,
                D = d,
                Boss = section == Sections - 1,
            };
            if (section == 2)
            {
                i.Foes = new List<Foe> { new Foe(FoeKind.King, 0, 3.3, Gate.Tough, Gate.KingHp * (1 + (Depth - 1) * 0.12)) };
                i.More = new List<FoeKind>();
                return i;
            }
            int tier =
                level < 1.3 ? 0
                : level < 2.1 ? 1
                : level < 2.9 ? 2
                : level < 3.7 ? 3
                : level < 4.7 ? 4
                : 5;
            i.Foes = Choose(Groups[tier][section]).Select((k, n) => new Foe(k, (n - 1) * 1.95, n == 1 ? 3.3 : 2.9, Gate.Tough)).ToList();
            i.More = FightTuning.More[tier][section].ToList();
            return i;
        }

        void StartFight(Item stop)
        {
            double share = Charge / FullCharge * Gate.First;
            stop.Done = true;
            Mode = Mode.Fight;
            D = stop.D;
            Y = 0;
            UpSpeed = 0;
            Wall = 0;
            Carry = 0;
            Grounded = true;
            SlideLeft = 0;
            TargetX = Clamp(TargetX, -3.1, 3.1);
            Safe = 0.4;
            tapLock = 0;
            Lunge = null;
            Charge = 0;
            Fight = new Fight
            {
                Foes = stop.Foes,
                Boss = stop.Boss,
                Wait = stop.Foes.Exists(e => e.Side == 0 && Big(e)) ? 0.5 : 1.1,
                More = new Queue<FoeKind>(stop.More),
                FirstStrike = share,
                Front = stop.Foes.Find(e => e.Side == 0),
            };
            foreach (var e in stop.Foes)
                e.Guard = e.MaxGuard * (1 - share);
            Events.Add(
                new GameEvent
                {
                    Kind = EventKind.Fight,
                    Number = (int)Math.Floor(share * 100 + 0.5),
                    Flag = stop.Boss,
                }
            );
        }

        void EndFight()
        {
            if (Fight.Boss)
            {
                Mode = Mode.Win;
                Pay = WorkOutPay();
                Pot += Pay;
                Say(EventKind.Win);
                return;
            }
            Fight = null;
            Mode = Mode.Run;
            Speed = 7;
            Safe = 0.5;
            ChainLeft = ChainTime;
            Say(EventKind.Go);
        }

        void Kill(Foe e)
        {
            var f = Fight;
            e.Dead = true;
            e.Hp = 0;
            AddChain();
            Events.Add(
                new GameEvent
                {
                    Kind = EventKind.Kill,
                    X = e.X,
                    Z = e.Z,
                    Foe = e.Kind,
                }
            );
            if (f.Attack != null && f.Attack.Foe == e)
                f.Attack = null;
            if (f.Attack == null)
                f.Wait = Math.Max(f.Wait, 0.45 + 0.4 * Gate.Rest);
            if (f.Front == e)
                NextUp();
            if (f.More.Count > 0)
            {
                var n = new Foe(f.More.Dequeue(), (f.Alive.Any(o => o.Side == -1) ? 1 : -1) * 2.5, 3, Gate.Tough) { Z = 9 };
                n.Guard *= 1 - f.FirstStrike;
                f.Foes.Add(n);
                Events.Add(new GameEvent { Kind = EventKind.Join, Foe = n.Kind });
                if (f.Front == null || f.Front.Dead)
                    StepUp(n);
            }
            if (!f.Alive.Any())
            {
                f.Done = f.Boss ? 0.7 : 0.75;
                f.Combo = null;
            }
        }

        void AddChain()
        {
            Chain++;
            BestChain = Math.Max(BestChain, Chain);
        }

        // ---------- Who is in front ----------
        /// <summary>Your taps go to whoever is open, otherwise to the one in front.</summary>
        public Foe Target()
        {
            Foe best = null;
            foreach (var e in Fight.Foes)
                if (!e.Dead && e.Open > 0 && (best == null || e.Open > best.Open))
                    best = e;
            return best ?? (Fight.Front != null && !Fight.Front.Dead ? Fight.Front : null);
        }

        List<Foe> Waiting() => Fight.Alive.Where(e => e != Fight.Front && e.Z < 5.8).ToList();

        void StepUp(Foe e)
        {
            var f = Fight;
            var old = f.Front;
            if (e == null || e == old)
                return;
            if (old != null && !old.Dead)
                old.Side = e.Side != 0 ? e.Side : 1;
            e.Side = 0;
            f.Front = e;
            Events.Add(new GameEvent { Kind = EventKind.Front, Foe = e.Kind });
        }

        void NextUp() => StepUp(Fight.Alive.OrderBy(e => Math.Abs(e.X - X) + e.Z).FirstOrDefault());

        // ---------- Tap: parry if a blow is about to land, otherwise strike ----------
        public double ParryWindow => Gate.Window * Hunter.Eye * Hand.Parry * (Has(Power.Steady) ? 1.4 : 1);
        double PerfectWindow => Math.Min(0.075, Gate.Window * 0.38);

        const double Never = 9;

        double Coming() // seconds until a blow you could parry
        {
            var a = Fight.Attack;
            return a != null && a.Now.Kind == BlowKind.Cut && !a.Parried && (a.Now.Far || Math.Abs(X - a.Aim) < 1.15) ? a.Left : Never;
        }

        bool InTime() =>
            Coming() <= ParryWindow * (Fight.Attack != null && Fight.Attack.Early > 0 ? 0.45 : 1)
            && Fight.Attack != null
            && Fight.Attack.Early < 2;

        public void Tap()
        {
            if (Mode == Mode.Run)
            {
                TapOnRun();
                return;
            }
            var f = Fight;
            // quiet: a second tap right after a parry is a nervous thumb, not a choice
            if (Mode != Mode.Fight || f.Done != 0 || f.Combo != null || quiet > 0)
                return;
            double left = Coming();
            if (left < Never && InTime())
            {
                if (commit > 0)
                    wantParry = 0.2;
                else
                    Parry(f.Attack, Math.Abs(left) < PerfectWindow);
                return;
            }
            if (late > 0)
            {
                late = 0;
                Say(EventKind.Late);
                return;
            }
            bool press = CanPress(Target());
            if (left < Spoil)
            {
                f.Attack.Early++;
                Say(EventKind.Early);
            }
            if (tapLock > 0 || !Grounded)
                return;
            var e = Target();
            if (e == null || e.Z > 5)
                return;
            var w = Hand;
            tapLock = w.Beat;
            commit = w.Commit;
            SlideLeft = 0;
            SwingSide = -SwingSide;
            Lunge = new Lunge { Foe = e, Length = w.Beat };
            e.Flinch = 0.12;
            Events.Add(
                new GameEvent
                {
                    Kind = EventKind.Hit,
                    X = e.X,
                    Z = e.Z,
                    Flag = e.Open > 0,
                    Pressed = press && e.Open <= 0,
                }
            );
            Freeze = Math.Max(Freeze, e.Open > 0 ? 0.035 : 0.02);
            if (e.Kind == FoeKind.Goon)
            {
                e.Hp -= 1;
                if (f.Attack != null && f.Attack.Foe == e)
                {
                    f.Attack = null;
                    f.Wait = 0.45;
                }
                if (e.Hp <= 0)
                    Kill(e);
                return;
            }
            if (!Big(e) || e.Open <= 0)
                e.Heat += w.Hit;
            e.Rest = 2;
            Wear(
                e,
                w.Hit
                    * (
                        e.Open > 0
                            ? e.OpenByDodge
                                ? w.Dodged
                                : w.Parried
                            : press
                                ? Pressed
                                : w.Guarded
                    )
                    * (Has(Power.Smash) ? 1.5 : 1)
            );
            if (Big(e))
            {
                if (!e.Dead && f.Combo == null && e.Open <= 0 && e.Heat >= e.Patience && (f.Attack == null || press && f.Attack.Index == 0))
                    Clash(e);
                return;
            }
            if (f.Attack != null || e.Dead || f.Combo != null || e.Open > 0)
                return;
            // hammer on a closed guard and he swings back. Heavy hits provoke him sooner
            if (e.Heat >= e.Patience)
            {
                e.Patience = 3 + Math.Floor(Rand() * 3);
                StartAttack(e, 0.8);
            }
        }

        void Parry(Attack a, bool perfect)
        {
            var e = a.Foe;
            a.Parried = true;
            tapLock = commit = wantParry = 0;
            quiet = 0.16;
            Lunge = null;
            SwingSide = -SwingSide;
            e.Recoil = 0.34;
            e.Rest = 2.4;
            Freeze = perfect ? 0.13 : 0.07;
            AddChain();
            Events.Add(
                new GameEvent
                {
                    Kind = EventKind.Parry,
                    X = e.X,
                    Z = e.Z,
                    Flag = perfect,
                    Far = a.Now.Far,
                }
            );
            Answer();
            if (a.Flurry > 0 && ++a.Caught >= a.Flurry)
            {
                Say(EventKind.Flurry);
                BreakGuard(e);
                return;
            }
            // his own wave goes back at him. It cannot break him while he is out of reach
            if (a.Now.Far)
            {
                e.Guard = Math.Max(1, e.Guard - (perfect ? 5 : 3));
                return;
            }
            // a perfect one stops the rest of his attack
            if (perfect && a.Flurry == 0)
                a.Blows = a.Blows.Where((b, i) => i <= a.Index || b.Foe != e).ToList();
            // a parried goon is finished
            if (e.Kind == FoeKind.Goon)
            {
                Kill(e);
                return;
            }
            e.Open = perfect ? OpenPerfect : OpenGood;
            e.OpenByDodge = false;
            Wear(e, perfect ? 5 : 3);
        }

        void Answer()
        {
            Blows++;
            Answered++;
        }

        void Wear(Foe e, double n)
        {
            e.Guard -= n * Hunter.Might;
            if (e.Guard <= 0)
                BreakGuard(e);
        }

        void BreakGuard(Foe e)
        {
            var f = Fight;
            e.Guard = 0;
            StepUp(e);
            f.Attack = null;
            f.Far = false;
            f.Combo = new Combo { Foe = e, Left = Big(e) ? BigBrokenTime : BrokenTime };
            SlideLeft = 0;
            Freeze = 0.12;
            Lunge = null;
            Events.Add(
                new GameEvent
                {
                    Kind = EventKind.Break,
                    X = e.X,
                    Z = e.Z,
                }
            );
        }
    }
}
