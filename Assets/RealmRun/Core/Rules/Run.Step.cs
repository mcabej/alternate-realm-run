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
                if (i.Solid(x, d))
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
            Hurt("You fell down a pit.");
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
                if (Lively && i is Mob m)
                {
                    Act(m, dt);
                    if (m.Done || m.Coming || m.Beaten > 0 || m.Past)
                    {
                        if (Mode != Mode.Run)
                            return;
                        continue;
                    }
                }
                i.Meet(this, i.D - D, Math.Abs(i.X - X), dt);
                if (Mode != Mode.Run)
                    return;
            }
        }

        /// <summary>Thrown up off whatever he landed on, with his jumps back.</summary>
        internal void Bounce()
        {
            UpSpeed = 7.2;
            airJumps = 0;
        }

        internal void Gain(Power p)
        {
            Powers.Add(p);
            Lives = Math.Min(Lives, MaxLives);
            Events.Add(new GameEvent { Kind = EventKind.Power, Power = p });
        }
    }
}
