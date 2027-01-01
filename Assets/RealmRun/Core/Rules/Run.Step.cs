using System;
using static RealmRun.Maths;
using static RealmRun.Tuning;

namespace RealmRun
{
    /// <summary>One tick: moving, falling, and whatever he runs into.</summary>
    public sealed partial class Run
    {
        // ---------- One tick ----------
        public const double Bottomless = -99;

        /// <summary>How high the floor is at a spot, or Bottomless over a pit.</summary>
        public double FloorAt(double x, double d)
        {
            double f = 0;
            foreach (var p in Pits)
                if (d > p.D && d < p.D + p.Len && x > p.From && x < p.To)
                {
                    f = Bottomless;
                    break;
                }
            foreach (var k in Decks)
                if (d > k.D && d < k.D + k.Len && x > k.From - 0.15 && x < k.To + 0.15)
                    f = Math.Max(f, k.Ramp > 0 ? k.Height * Clamp((d - k.D) / k.Ramp, 0, 1) : k.Height);
            return f;
        }

        bool Solid(double x, double d)
        {
            foreach (var i in Items)
                if (i.Kind == ItemKind.Tall && d > i.D - 0.2 && d < i.D + i.Len && x > i.From - 0.35 && x < i.To + 0.35)
                    return true;
            return false;
        }

        public void Step(double dt)
        {
            if (Freeze > 0)
            {
                Freeze -= dt;
                return;
            }
            if (!Active)
                return;
            Time += dt;
            Safe = Math.Max(0, Safe - dt);
            Slowed = Math.Max(0, Slowed - dt * 0.8);
            SlideLeft = Math.Max(0, SlideLeft - dt);
            lateTap = Math.Max(0, lateTap - dt);
            calm = Math.Max(0, calm - dt);
            bool run = Mode == Mode.Run;
            if (run && Chain > 0 && (ChainLeft -= dt) <= 0)
            {
                Say(EventKind.Drop);
                Chain = 0;
            }
            double want = TopSpeed * (1 + Math.Min(1, Chain / 40.0) * 0.28) * (1 - Slowed * 0.45);
            Speed = run ? Lerp(Speed, want, 1 - Math.Exp(-4 * dt)) : 0;
            D += Speed * dt;
            Across(run, dt);
            UpAndDown(run, dt);
            if (run)
                Meet(dt);
            else
                StepFight(dt);
        }

        void Across(bool run, double dt)
        {
            double limit = run ? HalfWidth : 3.1,
                gap = Clamp(TargetX, -limit, limit) - X;
            double quick = Math.Min(run ? SideSpeed : 9.5, Math.Abs(gap) * (run ? Hand.Turn : 22) + 2); // the + 2 makes it stop dead instead of easing to a halt
            double next = X + Math.Sign(gap) * Math.Min(Math.Abs(gap), quick * dt);
            if (!run || Carry != 0)
                X = next;
            else if (Wall == 0 && !(Solid(next, D) && !Solid(X, D)) && !(FloorAt(next, D) - Y > 0.55))
                X = next;
        }

        void UpAndDown(bool run, double dt)
        {
            wantJump -= dt;
            if (wantJump > 0)
                TryJump();
            if (Carry != 0)
            {
                Y = Lerp(Y, 1.6, 1 - Math.Exp(-9 * dt));
                if (D > Carry)
                {
                    Carry = 0;
                    UpSpeed = 0;
                    Safe = 0.7;
                }
                return;
            }
            if (Wall != 0)
            {
                WallTime += dt;
                X = HalfWidth * Wall;
                Y = Lerp(Y, 1.75, 1 - Math.Exp(-9 * dt));
                UpSpeed = 0;
                if (TargetX * Wall < HalfWidth - 0.5)
                {
                    lastWall = Wall;
                    Wall = 0;
                    UpSpeed = 6.4;
                    Say(EventKind.Kick);
                }
                else if (WallTime > Tuning.WallTime)
                {
                    lastWall = Wall;
                    Wall = 0;
                }
                return;
            }
            double f = FloorAt(X, D);
            UpSpeed -= (UpSpeed > 0 ? Rise : Fall) * dt;
            Y += UpSpeed * dt;
            bool near = Grounded && f > -9 && Y - f < 0.6 && UpSpeed <= 0; // stay on the floor down a ramp
            if ((Y <= f || near) && UpSpeed <= 0 && Y > f - 1.2)
            {
                if (!Grounded)
                    Events.Add(
                        new GameEvent
                        {
                            Kind = EventKind.Land,
                            X = AirTime,
                            Y = UpSpeed,
                        }
                    );
                Y = f;
                UpSpeed = 0;
                Grounded = true;
                AirTime = 0;
                airJumps = 0;
                lastWall = 0;
            }
            else
            {
                Grounded = false;
                AirTime += dt;
            }
            if (
                run
                && !Grounded
                && Y > 0.15
                && UpSpeed < 7.5
                && Math.Abs(X) > HalfWidth - 0.3
                && Math.Abs(TargetX) > HalfWidth + 0.2
                && Math.Sign(TargetX) != lastWall
            )
            {
                Wall = Math.Sign(TargetX);
                WallTime = 0;
                airJumps = 0;
                SlideLeft = 0;
                Say(EventKind.Wall);
            }
            if (Y >= -1.3)
                return;
            double far = D;
            foreach (var p in Pits)
                if (D > p.D - 1 && D < p.D + p.Len + 1)
                {
                    far = p.D + p.Len;
                    break;
                }
            Safe = 0;
            Hurt(HurtBy.Pit);
            Carry = far + 1.5;
            Y = -1;
            Wall = 0;
        }

        void Meet(double dt)
        {
            while (First < Items.Count && Items[First].D + Items[First].Len < D - 6)
                First++;
            for (int n = First; n < Items.Count; n++)
            {
                var i = Items[n];
                if (i.D - D > 60)
                    break;
                if (i.Done)
                    continue;
                if (Lively && i.Cuttable)
                {
                    Act(i, dt);
                    if (i.Done || i.Coming || i.Beaten > 0 || i.Past)
                    {
                        if (Mode != Mode.Run)
                            return;
                        continue;
                    }
                }
                double away = i.D - D;
                double gap = Math.Abs(i.X - X);
                switch (i.Kind)
                {
                    case ItemKind.Arena:
                        if (away <= 0)
                            StartFight(i);
                        break;
                    case ItemKind.Enemy:
                    case ItemKind.Climber:
                        if (InSwing(i, away, gap))
                        {
                            if (away < 1.1 && Hurt(HurtBy.Striker))
                                i.Done = true;
                        }
                        else if (away < 1.5 && away > -0.8 && gap < Reach && Math.Abs(Y - i.Y) < 1.7 && !(i.Mood == Mood.Block && Clash(i)))
                            Cut(i);
                        break;
                    case ItemKind.Shield:
                        MeetShield(i, away, gap);
                        break;
                    case ItemKind.Lancer:
                        MeetLancer(i, away, gap, dt);
                        break;
                    case ItemKind.Low:
                        if (Math.Abs(away) < 0.45 && X > i.From - 0.2 && X < i.To + 0.2 && Y < 0.7)
                            Hurt(HurtBy.Low);
                        break;
                    case ItemKind.High:
                        if (Math.Abs(away) < 0.45 && X > i.From - 0.1 && X < i.To + 0.1 && Y + Height > 1.1 && Y < 2.3)
                            Hurt(HurtBy.High);
                        break;
                    case ItemKind.Tall:
                        if (away < 0.2 && away > -i.Len && X > i.From - 0.25 && X < i.To + 0.25 && Y < 3)
                            Hurt(HurtBy.Tall);
                        break;
                    case ItemKind.Saw:
                        i.X = i.X0 + Math.Sin(i.Phase + Time * 2.3) * i.Swing;
                        if (Math.Abs(away) < 0.55 && Math.Abs(i.X - X) < 0.95 && Y - i.Y < 1.35 && Y - i.Y > -1)
                            Hurt(HurtBy.Saw);
                        break;
                    case ItemKind.Gate:
                        if (away < 0 && (X < 0 ? -1 : 1) == i.Side)
                            PassGate(i);
                        break;
                }
                if (Mode != Mode.Run)
                    return;
            }
        }

        void MeetShield(Item i, double away, double gap)
        {
            if (away > 1.4 || away < -0.6)
                return;
            double up = Y - i.Y;
            if (Math.Abs(up) > 2.2)
                return;
            if (gap < 1.15 && (Smashes || SlideLeft > 0 && up < 0.8 || up > 0.75 && UpSpeed < 0))
            {
                Cut(i);
                if (up > 0.75)
                {
                    UpSpeed = 7.2;
                    airJumps = 0;
                }
            }
            else if (gap < 0.85 && away < 0.7 && up < 1.3 && Hurt(HurtBy.Shield))
                i.Done = true;
        }

        // He marks a line at where you are, then charges down it. Slip past him close enough and you cut him
        void MeetLancer(Item i, double away, double gap, double dt)
        {
            if (i.Charge == 0 && away < Speed * 1.35)
            {
                i.Charge = 1;
                i.Aimed = 0;
                i.Aim = Clamp(X, -2.9, 2.9);
                Say(EventKind.Aim);
            }
            if (i.Charge == 1)
            {
                i.Aimed += dt;
                i.X = Lerp(i.X, i.Aim, 1 - Math.Exp(-12 * dt));
                if (i.Aimed > 0.5)
                    i.Charge = 2;
            }
            if (i.Charge == 2)
                i.D -= 11 * dt;
            double a = i.D - D;
            if (a >= 1.2 || a <= -1)
                return;
            if (gap < 0.75 && Y < 1.15 && a < 0.9)
            {
                if (Hurt(HurtBy.Lancer))
                    i.Done = true;
            }
            else if (gap < Math.Max(1.75, Reach) && a < 0.35)
                Cut(i);
        }

        void PassGate(Item i)
        {
            foreach (var o in Items)
                if (o.Kind == ItemKind.Gate && Math.Abs(o.D - i.D) < 1)
                    o.Done = true;
            Powers.Add(i.Power);
            Lives = Math.Min(Lives, MaxLives);
            Events.Add(new GameEvent { Kind = EventKind.Power, Power = i.Power });
        }
    }
}
