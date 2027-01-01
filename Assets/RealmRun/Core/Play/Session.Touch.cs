using System;
using System.Collections.Generic;
using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>Fingers and keys. Drag anywhere to steer, flick up or down to jump or slide, tap to parry, and to hit in a fight.</summary>
    public sealed partial class Session
    {
        const double SteerRange = 11; // metres for a drag as wide as the screen
        const double FlickLength = 26; // how far a flick must travel, in 360ths of the width

        public double Width = 360; // of the play area, in the same units as the finger positions
        public bool HoldLeft,
            HoldRight; // arrow keys

        struct Spot
        {
            public double Time,
                X,
                Y;
        }

        sealed class Stroke
        {
            public Combo Combo;
            public double X,
                Y;
            public char Way;
        }

        int? finger;
        double lastX,
            rest;
        readonly List<Spot> trail = new List<Spot>();
        Stroke stroke;

        void Steer(double by) => Run.TargetX = Clamp(Run.TargetX + by, -4.5, 4.5);

        /// <summary>
        /// A finger lands. Y goes down the screen and ms is a clock. On the run and in a fight every touch is a tap the moment it lands, so parries
        /// never wait for the finger to lift. A second finger can tap while the first steers.
        /// </summary>
        public void Press(int id, double x, double y, double ms)
        {
            if (!Playing && CountDown == 0)
                return;
            if (Playing && Combo == null)
                Run.Tap();
            if (finger != null && id != finger)
                return;
            finger = id;
            lastX = x;
            trail.Clear();
            trail.Add(
                new Spot
                {
                    Time = ms,
                    X = x,
                    Y = y,
                }
            );
            rest = 0;
            stroke = null;
        }

        public void Drag(int id, double x, double y, double ms)
        {
            if (id != finger)
                return;
            // moving your thumb about while it counts down does nothing
            if (!Playing)
            {
                lastX = x;
                trail.Clear();
                return;
            }
            if (Combo != null)
            {
                DragCombo(x, y);
                lastX = x;
                trail.Clear();
                rest = ms + 170;
                return;
            }
            double k = 360 / Width;
            Steer((x - lastX) / Width * SteerRange);
            lastX = x;
            var here = new Spot
            {
                Time = ms,
                X = x,
                Y = y,
            };
            if (ms < rest)
            {
                trail.Clear();
                trail.Add(here);
                return;
            }
            trail.Add(here);
            while (trail.Count > 2 && ms - trail[0].Time > 130)
                trail.RemoveAt(0);
            foreach (var p in trail) // any moment in the last 130 ms will do as the start of the flick, so it still counts straight after steering sideways
            {
                double dy = (y - p.Y) * k,
                    dx = Math.Abs(x - p.X) * k;
                if (Math.Abs(dy) < FlickLength || Math.Abs(dy) < dx * 1.1)
                    continue;
                if (dy < 0)
                    Run.Jump();
                else
                    Run.Slide();
                rest = ms + 170;
                // the thumb gets a moment to come back without setting off the other one
                trail.Clear();
                break;
            }
        }

        public void Release(int id)
        {
            if (id == finger)
                finger = null;
        }

        // A combo flick fires as soon as the finger has gone far enough one way, and again if it turns back
        void DragCombo(double x, double y)
        {
            double k = 360 / Width;
            var c = Combo;
            if (stroke == null || stroke.Combo != c)
            {
                stroke = new Stroke
                {
                    Combo = c,
                    X = x,
                    Y = y,
                };
                return;
            }
            double dx = (x - stroke.X) * k,
                dy = (y - stroke.Y) * k,
                far = Math.Max(Math.Abs(dx), Math.Abs(dy));
            char way =
                Math.Abs(dx) > Math.Abs(dy)
                    ? dx < 0
                        ? 'l'
                        : 'r'
                    : dy < 0
                        ? 'u'
                        : 'd';
            if (way == stroke.Way)
            {
                stroke.X = x;
                stroke.Y = y;
                return;
            }
            if (far < (stroke.Way != 0 ? 44 : 24))
                return;
            stroke = new Stroke
            {
                Combo = c,
                X = x,
                Y = y,
                Way = way,
            };
            Run.Flick(way);
            Buzz?.Invoke(12);
        }

        /// <summary>A key goes down: l, r, u or d for the arrows, x for space. Set HoldLeft and HoldRight as well.</summary>
        public void Key(char key)
        {
            if (Page == Page.Menu && (key == 'l' || key == 'r'))
                TurnGate(key == 'l' ? -1 : 1);
            if (!Playing)
                return;
            if (Combo != null)
            {
                if (key != 'x')
                    Run.Flick(key);
            }
            else if (key == 'u' || key == 'x' && Run.Mode == Mode.Run && !(Run.Incoming?.Due < 0.8))
                Run.Jump(); // space jumps, unless somebody is about to strike
            else if (key == 'd')
                Run.Slide();
            else if (key == 'x')
                Run.Tap();
        }
    }
}
