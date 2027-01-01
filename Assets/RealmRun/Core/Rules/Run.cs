using System;
using System.Collections.Generic;
using static RealmRun.Maths;
using static RealmRun.Tuning;

namespace RealmRun
{
    public enum Mode { Run, Fight, Win, Lose }

    /// <summary>
    /// One trip through the gates, with no drawing in here. Steer with TargetX, call Jump, Slide, Tap and Flick, then Step.
    /// This half is the running. Fight.cs is the fighting and Hall.cs builds what you run through.
    /// </summary>
    public sealed partial class Run
    {
        // The whole trip
        public int Tier; public readonly Weapon Weapon; public readonly Hunter Hunter; public int Depth = 1, Again, Pot; // Again: times you have gone past the last gate
        public readonly List<Power> Powers = new List<Power>();
        uint seed;
        // This gate
        public Mode Mode; public double Time, End, Total; public int First; // First: items before this one are behind you
        public List<Item> Items = new List<Item>(); public readonly List<Pit> Pits = new List<Pit>(); public readonly List<Deck> Decks = new List<Deck>();
        public readonly List<GameEvent> Events = new List<GameEvent>();
        public int Lives, Chain, BestChain, Cuts, Hits, Blows, Answered, Combos, Pay, BasePay; public HurtBy Why;
        public double ChainLeft, Charge;
        // The body
        public double D, X, Y, TargetX, UpSpeed, Speed, TopSpeed;
        public double SlideLeft, AirTime, WallTime, Safe, Slowed, Carry, Freeze; // Carry: being lifted out of a pit, up to this distance. Freeze: the short stop when a blow lands
        public bool Grounded; public int Wall; // Wall: -1 or 1 while running on one
        double wantJump; int airJumps, lastWall, ricochet;

        public GateTuning Gate => Gates[Tier];
        public WeaponTuning Hand => Of(Weapon);
        public bool Has(Power p) => Powers.Contains(p);
        public int MaxLives => Math.Max(1, Gate.Lives + Hunter.ExtraLives - (Has(Power.Greed) ? 1 : 0));
        public bool Active => Mode == Mode.Run || Mode == Mode.Fight;
        public double ChainTime => Gate.Hold * Hand.Hold;
        public bool Smashes => Hand.Smash || Has(Power.Smash);
        double Height => SlideLeft > 0 ? Low : Tall;
        double Reach => Hand.Reach + (Has(Power.Reach) ? 0.8 : 0);

        public Run(int tier, Weapon weapon, uint seed, Hunter hunter = null) { Tier = tier; Weapon = weapon; Hunter = hunter ?? new Hunter(); this.seed = seed; Enter(99); }

        /// <summary>On to a harder gate with one life back. Fall there and the whole pot is lost.</summary>
        public void GoDeeper() { Depth++; if (Tier < Gates.Length - 1) Tier++; else Again++; Enter(Lives + 1); }

        void Enter(int lives)
        {
            Mode = Mode.Run; Time = D = X = Y = TargetX = UpSpeed = 0; Speed = Gate.Speed; TopSpeed = Gate.Speed * (1 + Again * 0.07); // past the last gate it just keeps getting faster
            SlideLeft = AirTime = WallTime = Safe = Slowed = Carry = Freeze = wantJump = 0; Grounded = true; airJumps = Wall = lastWall = ricochet = 0;
            Lives = Math.Min(lives, MaxLives); Chain = BestChain = Cuts = Hits = Blows = Answered = Combos = 0; ChainLeft = Charge = 0;
            tapLock = commit = wantParry = quiet = late = lateTap = calm = 0; lastFight = ""; SwingSide = 1; Lunge = null; Fight = null; mobSeed = seed; lastStriker = -99;
            Events.Clear(); Items.Clear(); Pits.Clear(); Decks.Clear();
            Build();
        }

        // ---------- Chance. The same seed always gives the same hall ----------
        internal double Rand() { seed = unchecked(seed * 1664525u + 1013904223u); return seed / 4294967296.0; }
        double Between(double a, double b) => a + Rand() * (b - a);
        T Choose<T>(IReadOnlyList<T> list) => list[(int)Math.Floor(Rand() * list.Count)];

        void Say(EventKind kind) => Events.Add(new GameEvent { Kind = kind });

        // ---------- What you can do ----------
        public void Jump() { if (Active) wantJump = 0.14; }

        void TryJump()
        {
            if (Wall != 0) { lastWall = Wall; Wall = 0; UpSpeed = JumpSpeed * 0.95; }
            else if (Grounded || AirTime < 0.11) { UpSpeed = JumpSpeed; Grounded = false; AirTime = 1; SlideLeft = 0; airJumps = 0; }
            else if (Has(Power.Jump) && airJumps < 1) { UpSpeed = JumpSpeed * 0.95; airJumps++; }
            else return;
            wantJump = 0; Say(EventKind.Jump);
        }

        public void Slide()
        {
            if (!Active || Wall != 0) return;
            if (!Grounded) UpSpeed = Math.Min(UpSpeed, -24);
            if (Mode == Mode.Run) Speed = Math.Max(Speed, TopSpeed * 1.22); // a slide starts with a burst of speed
            SlideLeft = 0.62; Say(EventKind.Slide);
        }

        // ---------- Pay: up to what the gate is worth, for cutting the crowd, answering blows and staying unhurt ----------
        double Score => 40 * Math.Min(1, Cuts / (Total * 0.65)) + 35 * (Blows > 0 ? (double)Answered / Blows : 1) + 25 * Math.Max(0, 1 - Hits / 4.0);

        int WorkOutPay()
        {
            double n = Score; BasePay = Gate.Worth / 5 * (n >= 88 ? 5 : n >= 74 ? 4 : n >= 58 ? 3 : n >= 42 ? 2 : 1);
            return (int)(BasePay * PayTimes[Math.Min(PayTimes.Length, Depth) - 1] * (Has(Power.Greed) ? 2 : 1));
        }

        /// <summary>What this gate has taught you. Falling still teaches you something, more the further you got.</summary>
        public int Xp => (int)(Gate.Xp * (Mode == Mode.Win ? 0.6 + Score * 0.004 : 0.4 * Math.Min(1, D / End)));

        void Cut(Item i, bool free = false)
        {
            i.Done = true; i.Coming = false; Cuts++; Chain++; BestChain = Math.Max(BestChain, Chain); ChainLeft = ChainTime; Charge = Math.Min(FullCharge, Charge + 3.2 + Math.Min(4, Chain / 10.0));
            if (!free) Freeze = 0.028;
            Events.Add(new GameEvent { Kind = EventKind.Cut, X = i.X, Y = i.Y, Z = i.D, Item = i.Kind, Flag = i.Swung > 0 });
            if (Has(Power.Blood) && Chain % 25 == 0 && Lives < MaxLives) { Lives++; Say(EventKind.Life); }
            if (free || !Has(Power.Bounce) || ++ricochet % 3 != 0) return;
            foreach (var o in Items) if (!o.Done && o.Cuttable && o.D > D + 1 && o.D < D + 16) { Cut(o, true); break; }
        }

        bool Hurt(HurtBy why)
        {
            if (Safe > 0 || Carry != 0) return false;
            Lives--; Hits++; Chain = 0; ChainLeft = 0; Safe = Gate.Mercy; Slowed = 1; Freeze = 0.09; Events.Add(new GameEvent { Kind = EventKind.Hurt, Why = why });
            if (Lives <= 0) { Mode = Mode.Lose; Why = why; Say(EventKind.Lose); }
            return true;
        }

        // ---------- One tick ----------
        public const double Bottomless = -99;

        /// <summary>How high the floor is at a spot, or Bottomless over a pit.</summary>
        public double FloorAt(double x, double d)
        {
            double f = 0;
            foreach (var p in Pits) if (d > p.D && d < p.D + p.Len && x > p.From && x < p.To) { f = Bottomless; break; }
            foreach (var k in Decks) if (d > k.D && d < k.D + k.Len && x > k.From - 0.15 && x < k.To + 0.15) f = Math.Max(f, k.Ramp > 0 ? k.Height * Clamp((d - k.D) / k.Ramp, 0, 1) : k.Height);
            return f;
        }

        bool Solid(double x, double d)
        {
            foreach (var i in Items) if (i.Kind == ItemKind.Tall && d > i.D - 0.2 && d < i.D + i.Len && x > i.From - 0.35 && x < i.To + 0.35) return true;
            return false;
        }

        public void Step(double dt)
        {
            if (Freeze > 0) { Freeze -= dt; return; }
            if (!Active) return;
            Time += dt; Safe = Math.Max(0, Safe - dt); Slowed = Math.Max(0, Slowed - dt * 0.8); SlideLeft = Math.Max(0, SlideLeft - dt); lateTap = Math.Max(0, lateTap - dt); calm = Math.Max(0, calm - dt);
            bool run = Mode == Mode.Run;
            if (run && Chain > 0 && (ChainLeft -= dt) <= 0) { Say(EventKind.Drop); Chain = 0; }
            double want = TopSpeed * (1 + Math.Min(1, Chain / 40.0) * 0.28) * (1 - Slowed * 0.45);
            Speed = run ? Lerp(Speed, want, 1 - Math.Exp(-4 * dt)) : 0; D += Speed * dt;
            Across(run, dt);
            UpAndDown(run, dt);
            if (run) Meet(dt); else StepFight(dt);
        }

        void Across(bool run, double dt)
        {
            double limit = run ? HalfWidth : 3.1, gap = Clamp(TargetX, -limit, limit) - X;
            double quick = Math.Min(run ? SideSpeed : 9.5, Math.Abs(gap) * (run ? Hand.Turn : 22) + 2); // the + 2 makes it stop dead instead of easing to a halt
            double next = X + Math.Sign(gap) * Math.Min(Math.Abs(gap), quick * dt);
            if (!run || Carry != 0) X = next;
            else if (Wall == 0 && !(Solid(next, D) && !Solid(X, D)) && !(FloorAt(next, D) - Y > 0.55)) X = next;
        }

        void UpAndDown(bool run, double dt)
        {
            wantJump -= dt; if (wantJump > 0) TryJump();
            if (Carry != 0)
            {
                Y = Lerp(Y, 1.6, 1 - Math.Exp(-9 * dt));
                if (D > Carry) { Carry = 0; UpSpeed = 0; Safe = 0.7; }
                return;
            }
            if (Wall != 0)
            {
                WallTime += dt; X = HalfWidth * Wall; Y = Lerp(Y, 1.75, 1 - Math.Exp(-9 * dt)); UpSpeed = 0;
                if (TargetX * Wall < HalfWidth - 0.5) { lastWall = Wall; Wall = 0; UpSpeed = 6.4; Say(EventKind.Kick); }
                else if (WallTime > Tuning.WallTime) { lastWall = Wall; Wall = 0; }
                return;
            }
            double f = FloorAt(X, D); UpSpeed -= (UpSpeed > 0 ? Rise : Fall) * dt; Y += UpSpeed * dt;
            bool near = Grounded && f > -9 && Y - f < 0.6 && UpSpeed <= 0; // stay on the floor down a ramp
            if ((Y <= f || near) && UpSpeed <= 0 && Y > f - 1.2)
            {
                if (!Grounded) Events.Add(new GameEvent { Kind = EventKind.Land, X = AirTime, Y = UpSpeed });
                Y = f; UpSpeed = 0; Grounded = true; AirTime = 0; airJumps = 0; lastWall = 0;
            }
            else { Grounded = false; AirTime += dt; }
            if (run && !Grounded && Y > 0.15 && UpSpeed < 7.5 && Math.Abs(X) > HalfWidth - 0.3 && Math.Abs(TargetX) > HalfWidth + 0.2 && Math.Sign(TargetX) != lastWall)
            {
                Wall = Math.Sign(TargetX); WallTime = 0; airJumps = 0; SlideLeft = 0; Say(EventKind.Wall);
            }
            if (Y >= -1.3) return;
            double far = D; foreach (var p in Pits) if (D > p.D - 1 && D < p.D + p.Len + 1) { far = p.D + p.Len; break; }
            Safe = 0; Hurt(HurtBy.Pit); Carry = far + 1.5; Y = -1; Wall = 0;
        }

        void Meet(double dt)
        {
            while (First < Items.Count && Items[First].D + Items[First].Len < D - 6) First++;
            for (int n = First; n < Items.Count; n++)
            {
                var i = Items[n]; if (i.D - D > 60) break; if (i.Done) continue;
                if (Lively && i.Cuttable) { Act(i, dt); if (i.Done || i.Coming || i.Beaten > 0 || i.Past) { if (Mode != Mode.Run) return; continue; } }
                double away = i.D - D;
                double gap = Math.Abs(i.X - X);
                switch (i.Kind)
                {
                    case ItemKind.Arena: if (away <= 0) StartFight(i); break;
                    case ItemKind.Enemy:
                    case ItemKind.Climber:
                        if (InSwing(i, away, gap)) { if (away < 1.1 && Hurt(HurtBy.Striker)) i.Done = true; }
                        else if (away < 1.5 && away > -0.8 && gap < Reach && Math.Abs(Y - i.Y) < 1.7 && !(i.Mood == Mood.Block && Clash(i))) Cut(i);
                        break;
                    case ItemKind.Shield: MeetShield(i, away, gap); break;
                    case ItemKind.Lancer: MeetLancer(i, away, gap, dt); break;
                    case ItemKind.Low: if (Math.Abs(away) < 0.45 && X > i.From - 0.2 && X < i.To + 0.2 && Y < 0.7) Hurt(HurtBy.Low); break;
                    case ItemKind.High: if (Math.Abs(away) < 0.45 && X > i.From - 0.1 && X < i.To + 0.1 && Y + Height > 1.1 && Y < 2.3) Hurt(HurtBy.High); break;
                    case ItemKind.Tall: if (away < 0.2 && away > -i.Len && X > i.From - 0.25 && X < i.To + 0.25 && Y < 3) Hurt(HurtBy.Tall); break;
                    case ItemKind.Saw:
                        i.X = i.X0 + Math.Sin(i.Phase + Time * 2.3) * i.Swing;
                        if (Math.Abs(away) < 0.55 && Math.Abs(i.X - X) < 0.95 && Y - i.Y < 1.35 && Y - i.Y > -1) Hurt(HurtBy.Saw);
                        break;
                    case ItemKind.Gate: if (away < 0 && (X < 0 ? -1 : 1) == i.Side) PassGate(i); break;
                }
                if (Mode != Mode.Run) return;
            }
        }

        void MeetShield(Item i, double away, double gap)
        {
            if (away > 1.4 || away < -0.6) return;
            double up = Y - i.Y; if (Math.Abs(up) > 2.2) return;
            if (gap < 1.15 && (Smashes || SlideLeft > 0 && up < 0.8 || up > 0.75 && UpSpeed < 0))
            {
                Cut(i); if (up > 0.75) { UpSpeed = 7.2; airJumps = 0; }
            }
            else if (gap < 0.85 && away < 0.7 && up < 1.3 && Hurt(HurtBy.Shield)) i.Done = true;
        }

        // He marks a line at where you are, then charges down it. Slip past him close enough and you cut him
        void MeetLancer(Item i, double away, double gap, double dt)
        {
            if (i.Charge == 0 && away < Speed * 1.35) { i.Charge = 1; i.Aimed = 0; i.Aim = Clamp(X, -2.9, 2.9); Say(EventKind.Aim); }
            if (i.Charge == 1) { i.Aimed += dt; i.X = Lerp(i.X, i.Aim, 1 - Math.Exp(-12 * dt)); if (i.Aimed > 0.5) i.Charge = 2; }
            if (i.Charge == 2) i.D -= 11 * dt;
            double a = i.D - D; if (a >= 1.2 || a <= -1) return;
            if (gap < 0.75 && Y < 1.15 && a < 0.9) { if (Hurt(HurtBy.Lancer)) i.Done = true; }
            else if (gap < Math.Max(1.75, Reach) && a < 0.35) Cut(i);
        }

        void PassGate(Item i)
        {
            foreach (var o in Items) if (o.Kind == ItemKind.Gate && Math.Abs(o.D - i.D) < 1) o.Done = true;
            Powers.Add(i.Power); Lives = Math.Min(Lives, MaxLives); Events.Add(new GameEvent { Kind = EventKind.Power, Power = i.Power });
        }
    }
}
