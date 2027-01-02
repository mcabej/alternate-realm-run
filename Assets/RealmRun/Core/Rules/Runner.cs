using System;
using static RealmRun.Maths;
using static RealmRun.Tuning;

namespace RealmRun
{
    /// <summary>Your body on a course: where it is and how it moves. Set TargetX to steer, call Jump and Slide, then Run or Stand once a tick.</summary>
    public sealed class Runner
    {
        const double FightWidth = 3.1; // how far to the side you can go in a fight

        public double D { get; set; }
        public double TargetX;
        public double Speed { get; internal set; }
        public double X { get; private set; }
        public double Y { get; private set; }
        public double UpSpeed { get; private set; }
        public readonly double TopSpeed;
        public double SlideLeft { get; private set; }
        public double AirTime { get; private set; }

        /// <summary>You are being lifted out of a pit.</summary>
        public bool Carried => carriedTo != 0;
        public bool Grounded { get; private set; } = true;

        /// <summary>The side of the wall you run on: -1 or 1, and 0 if you do not.</summary>
        public int Wall { get; private set; }
        public double Height => SlideLeft > 0 ? Low : Tall;

        readonly Gear gear;
        readonly Moment moment;
        readonly bool walled;
        double carriedTo,
            wallTime,
            wantJump;
        int airJumps,
            lastWall;

        /// <summary>walled: there are walls along the course to run on.</summary>
        internal Runner(Gear gear, double speed, double topSpeed, Moment moment, bool walled)
        {
            this.gear = gear;
            this.moment = moment;
            this.walled = walled;
            Speed = speed;
            TopSpeed = topSpeed;
        }

        /// <summary>You will soon be at d, with just time enough to be told what to do there.</summary>
        internal bool Nears(double d) => d - D > 2 && d - D < Speed * 1.7;

        // ---------- What you can do ----------
        internal void Jump() => wantJump = 0.14;

        internal void Slide(bool running)
        {
            if (Wall != 0)
                return;
            if (!Grounded)
                UpSpeed = Math.Min(UpSpeed, -24);
            // a slide starts with a burst of speed
            if (running)
                Speed = Math.Max(Speed, TopSpeed * 1.22);
            SlideLeft = 0.62;
            moment.Say(EventKind.Slide);
        }

        internal void StandUp() => SlideLeft = 0;

        /// <summary>Thrown up off whatever you landed on, with your jumps back.</summary>
        internal void Bounce()
        {
            UpSpeed = 7.2;
            airJumps = 0;
        }

        /// <summary>Stops dead on the floor at d, ready to fight.</summary>
        internal void Halt(double d)
        {
            D = d;
            Y = 0;
            UpSpeed = 0;
            Wall = 0;
            carriedTo = 0;
            Grounded = true;
            SlideLeft = 0;
            TargetX = Clamp(TargetX, -FightWidth, FightWidth);
        }

        // ---------- One tick ----------
        /// <summary>want: the speed you are heading for.</summary>
        internal Footing Run(Course course, double want, double dt)
        {
            SlideLeft = Math.Max(0, SlideLeft - dt);
            Speed = Lerp(Speed, want, 1 - Math.Exp(-4 * dt));
            D += Speed * dt;
            double next = Across(HalfWidth, SideSpeed, gear.Hand.Turn, dt);
            bool free = Wall == 0 && !(course.Solid(next, D) && !course.Solid(X, D)) && !(course.FloorAt(next, D) - Y > 0.55);
            if (Carried || free)
                X = next;
            return UpAndDown(course, true, dt);
        }

        /// <summary>In a fight: you stay where you are down the course, and step from side to side.</summary>
        internal Footing Stand(Course course, double dt)
        {
            SlideLeft = Math.Max(0, SlideLeft - dt);
            Speed = 0;
            X = Across(FightWidth, 9.5, 22, dt);
            return UpAndDown(course, false, dt);
        }

        double Across(double limit, double fastest, double turn, double dt)
        {
            double gap = Clamp(TargetX, -limit, limit) - X;
            double quick = Math.Min(fastest, Math.Abs(gap) * turn + 2); // the + 2 makes it stop dead instead of easing to a halt
            return X + Math.Sign(gap) * Math.Min(Math.Abs(gap), quick * dt);
        }

        Footing UpAndDown(Course course, bool running, double dt)
        {
            wantJump -= dt;
            if (wantJump > 0)
                TryJump();
            if (Carried)
                return Lift(dt);
            if (Wall != 0)
            {
                AlongWall(dt);
                return Footing.Same;
            }
            Fall(course, dt);
            if (running && CanGrabWall())
                GrabWall();
            return Y < -1.3 ? FallIn(course) : Footing.Same;
        }

        void TryJump()
        {
            if (Wall != 0)
            {
                LeaveWall();
                UpSpeed = JumpSpeed * 0.95;
            }
            else if (Grounded || AirTime < 0.11)
            {
                UpSpeed = JumpSpeed;
                Grounded = false;
                AirTime = 1;
                SlideLeft = 0;
                airJumps = 0;
            }
            else if (gear.Has(Power.Jump) && airJumps < 1)
            {
                UpSpeed = JumpSpeed * 0.95;
                airJumps++;
            }
            else
                return;
            wantJump = 0;
            moment.Say(EventKind.Jump);
        }

        /// <summary>How high the floor is under you, or so many metres ahead. Beside a wall there is a foothold over any pit.</summary>
        internal double FloorUnder(Course course, double ahead = 0) =>
            walled ? course.FloorAt(X, D + ahead) : course.FloorWithin(X, D + ahead);

        void Fall(Course course, double dt)
        {
            double floor = FloorUnder(course);
            UpSpeed -= (UpSpeed > 0 ? Tuning.Rise : Tuning.Fall) * dt;
            Y += UpSpeed * dt;
            bool near = Grounded && floor > -9 && Y - floor < 0.6 && UpSpeed <= 0; // stay on the floor down a ramp
            if (!(Y <= floor || near) || UpSpeed > 0 || Y <= floor - 1.2)
            {
                Grounded = false;
                AirTime += dt;
                return;
            }
            if (!Grounded)
                moment.Add(
                    new GameEvent
                    {
                        Kind = EventKind.Land,
                        X = AirTime,
                        Y = UpSpeed,
                    }
                );
            Y = floor;
            UpSpeed = 0;
            Grounded = true;
            AirTime = 0;
            airJumps = 0;
            lastWall = 0;
        }

        // ---------- Walls ----------
        bool CanGrabWall() =>
            walled
            && !Grounded
            && Y > 0.15
            && UpSpeed < 7.5
            && Math.Abs(X) > HalfWidth - 0.3
            && Math.Abs(TargetX) > HalfWidth + 0.2
            && Math.Sign(TargetX) != lastWall;

        void GrabWall()
        {
            Wall = Math.Sign(TargetX);
            wallTime = 0;
            airJumps = 0;
            SlideLeft = 0;
            moment.Say(EventKind.Wall);
        }

        void AlongWall(double dt)
        {
            wallTime += dt;
            X = HalfWidth * Wall;
            Y = Lerp(Y, 1.75, 1 - Math.Exp(-9 * dt));
            UpSpeed = 0;
            if (TargetX * Wall < HalfWidth - 0.5)
            {
                LeaveWall();
                UpSpeed = 6.4;
                moment.Say(EventKind.Kick);
            }
            else if (wallTime > WallTime)
                LeaveWall();
        }

        void LeaveWall()
        {
            lastWall = Wall;
            Wall = 0;
        }

        // ---------- Pits ----------
        Footing FallIn(Course course)
        {
            double far = D;
            foreach (var p in course.Pits)
                if (D > p.D - 1 && D < p.D + p.Len + 1)
                {
                    far = p.D + p.Len;
                    break;
                }
            carriedTo = far + 1.5;
            Y = -1;
            Wall = 0;
            return Footing.Fell;
        }

        Footing Lift(double dt)
        {
            Y = Lerp(Y, 1.6, 1 - Math.Exp(-9 * dt));
            if (D <= carriedTo)
                return Footing.Same;
            carriedTo = 0;
            UpSpeed = 0;
            return Footing.Lifted;
        }
    }
}
