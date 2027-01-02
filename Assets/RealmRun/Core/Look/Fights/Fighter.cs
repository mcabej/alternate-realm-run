using System;
using static RealmRun.FightTuning;
using static RealmRun.Maths;
using static RealmRun.Moves;

namespace RealmRun
{
    /// <summary>Somebody you fight, from one frame to the next: what he is busy with, how far along he is, and where he is drawn.</summary>
    class Fighter : Stance
    {
        /// <summary>How much brighter than after it a blade is in the moment it blazes up.</summary>
        public const double Flares = 1.8;

        static readonly double[] throwsBack = { 0.4, 0.62 }; // how far a parry sends him, and a perfect one

        // Clash: seconds since you parried him, or -1. Reel, struck, after: seconds left of it. Step: towards you. Shove: away from you
        double clash = -1,
            reel,
            struckFor,
            after,
            step,
            shove;
        bool struck,
            sent,
            guarded,
            rang;
        double recoil,
            flinch; // last frame's, to see when a new one starts

        /// <summary>The blow he is busy with.</summary>
        public Blow Blow { get; private set; }
        public Swing Swing { get; private set; } = Swings.SlashRight;

        /// <summary>The side it comes from: 1 his right, -1 his left.</summary>
        public int Hand { get; private set; } = 1;

        /// <summary>Seconds he takes to wind up.</summary>
        public double Winding { get; private set; }

        /// <summary>How far he has turned to you.</summary>
        public double Face { get; private set; }

        /// <summary>How much a hit still shakes him, and to which side.</summary>
        public double Jolt { get; private set; }
        public double JoltSide { get; private set; }

        /// <summary>How far he has sunk into the mist while somebody else is the one to watch, from 0 to 1.</summary>
        public double Sunk { get; private set; }

        /// <summary>How much of your light falls on him: your next cut is for him. From 0 to 1.</summary>
        public double Lit { get; private set; }

        /// <summary>How his blade blazes as he cuts in from the side: it flares up, and then burns on at 1.</summary>
        public double Ablaze { get; private set; }

        /// <summary>You parried him perfectly.</summary>
        public bool Clean { get; private set; }

        /// <summary>Seconds left of him holding your blade off.</summary>
        public double Caught { get; private set; }

        /// <summary>Your blades are against each other.</summary>
        public bool Locked => clash >= 0;

        /// <summary>Where he is drawn, across the hall and down it.</summary>
        public double X { get; private set; }
        public double D { get; private set; }

        /// <summary>Once he is beaten.</summary>
        public FoeFall Fall { get; private set; }

        /// <summary>He has knocked your cut aside.</summary>
        public void HoldOff()
        {
            Caught = Snap + Clash.HoldFor(false);
            after = 0;
            rang = false;
        }

        /// <summary>What you did to him since the last frame. sentBack: it was his wave you met, not his blade. clean: perfectly.</summary>
        public void Feel(Foe e, bool sentBack, bool clean)
        {
            bool parried = e.Recoil > recoil + 1e-6;
            struck = !parried && e.Flinch > flinch + 1e-6;
            sent = parried && sentBack;
            recoil = e.Recoil;
            flinch = e.Flinch;
            if (!parried || sent)
                return;
            clash = 0;
            rang = false;
            Clean = clean;
            reel = after = struckFor = 0;
            Moves.Start(Act.Clash);
        }

        public void Sink(in Bout b, double dt) => Sunk = Ease(Sunk, b.Aside && !Locked ? 1 : 0, 14, dt);

        /// <summary>aimed: your next cut is for him. cutsIn: he comes at you from the side.</summary>
        public void Shine(bool aimed, bool cutsIn, double dt)
        {
            Lit = Ease(Lit, aimed ? 1 : 0, 12, dt);
            if (cutsIn && Ablaze < 0.1 && dt > 0)
                Ablaze = Flares;
            Ablaze = cutsIn ? Ease(Ablaze, 1, 5, dt) : Ease(Ablaze, 0, 18, dt);
        }

        /// <summary>It shakes him, and locked blades come apart. side: the one your blade came from. clean: you met his wave perfectly.</summary>
        public void Shake(in Bout b, FrameTime time, int side, bool clean)
        {
            if (struck)
            {
                struckFor = 0.2;
                guarded = b.Guards;
                Jolt = guarded ? 0.45 : 1;
                JoltSide = side;
            }
            if (Locked)
            {
                clash += clash < Clash.HoldFor(Clean) ? time.Beat : time.Tick;
                if (clash > Clash.HoldFor(Clean) + 0.01)
                {
                    clash = -1;
                    Jolt = 1;
                    JoltSide = Hand;
                    reel =
                        b.Next.Blow != null ? 0
                        : b.Broken ? 0.26
                        : 0.4;
                }
            }
            if (sent)
            {
                Clean = clean;
                Jolt = 1;
                JoltSide = -Hand;
                reel = b.Next.Blow != null ? 0 : 0.4;
            }
        }

        /// <summary>What he does now, and how far along he is.</summary>
        public void Pass(in Bout b, FrameTime time, double lead)
        {
            var m = Moves;
            var blow = b.Next.Blow;
            double dt = time.Tick,
                left = b.Next.Left,
                go = b.Next.Go;
            reel = Math.Max(0, reel - dt);
            struckFor = Math.Max(0, struckFor - dt);
            if (m.Act == Act.Strike && (blow != Blow || go == 0) && m.At > 1.2)
            {
                after = Blow.Kind.Look.Stays;
                m.Act = Act.Follow;
            }
            after = blow != null && left < lead ? 0 : Math.Max(0, after - dt);
            var act = ActIn(b);
            if (act != m.Act || blow != Blow && (act == Act.Wind || act == Act.Strike))
            {
                bool on = act == Act.Strike && m.Act == Act.Wind && blow == Blow; // the same clip goes on
                if (blow != null && blow != Blow)
                {
                    Swing = b.Foe.Body.SwingOf(blow.Kind, b.Next.Nth, blow.Far);
                    Hand = Swing.From;
                    Blow = blow;
                }
                if (on)
                {
                    m.Act = act;
                    m.Since = 0;
                }
                else
                    m.Start(act);
                if (act == Act.Wind)
                    Winding = Math.Max(0.1, (left - lead) * 0.75);
            }
            else
                m.Since += act == Act.Clash || Caught > 0 ? time.Beat : dt;
            // He draws back, hangs there a moment and creeps back a little further, and then it comes, faster and faster
            if (act == Act.Wind)
                m.At = 0.94 * Smooth(m.Since / Winding) + 0.06 * Clamp((m.Since - Winding) / 0.25, 0, 1);
            else if (act == Act.Strike)
                m.At = left > 0 ? 1 + (Swing.Springs ? Math.Pow(go, 0.55) : go) : Swing.Along(2, -left, 0.09);
            else if (act == Act.Follow)
                m.Follow(dt);
            else if (act == Act.Clash)
                m.At = 1.86;

            // the long one is in the air exactly as long as the rules have him there
            if (Swing.Springs && blow != null && blow == Blow && blow.Far && left > 0)
                m.At = left > LeapTime ? Math.Min(1, m.At) : 2 - left / LeapTime;
        }

        Act ActIn(in Bout b) =>
            Locked ? Act.Clash
            : Caught > 0 ? Act.Block
            : reel > 0 || b.Foe.Thrown > 0 ? Act.Stagger
            : b.Broken ? Act.Broken
            : b.Next.Go > 0 ? Act.Strike
            : after > 0 ? Act.Follow
            : b.Next.Blow != null ? Act.Wind
            : struckFor > 0
                ? guarded ? Act.Block
                    : Act.Hurt
            : b.Open ? Act.Open
            : b.Fight == null || !b.Front ? Act.Wait
            : Act.Guard;

        /// <summary>Where he stands. He steps into a swing, and a parry sends him back. d: where the rules have him down the hall. gapX, gapD: how far he is from you.</summary>
        public void Go(in Bout b, FrameTime time, double d, double gapX, double gapD)
        {
            var act = Moves.Act;
            double dt = time.Tick,
                k = b.Foe.Size,
                apart = Hypot(gapX, gapD);
            if (act == Act.Clash)
                step = Ease(step, Clamp(apart - 1 - b.Foe.Body.Locks(k), -0.5, 0.9), 60, time.Beat);
            else
                step =
                    act == Act.Strike
                        ? Math.Max(step, b.Next.Go * Swing.Reach)
                        : Ease(step, act == Act.Follow ? Swing.Reach : 0, act == Act.Stagger ? 14 : 7, dt);
            shove = Ease(
                shove,
                act == Act.Stagger || act == Act.Broken && b.Foe.Open == 0 && Moves.Since < 0.3 ? throwsBack[Clean ? 1 : 0] : 0,
                act == Act.Stagger ? 13 : 4,
                dt
            );
            Jolt = Ease(Jolt, 0, 11, dt);
            double move = shove - step + (act == Act.Clash ? 0 : Jolt * 0.14);
            X = b.Foe.X + gapX / apart * move * (act == Act.Clash ? 1 : 0.6);
            D = d + move;
            GoTo(X, D, k, dt);
            if (dt > 0)
                Face = Ease(Face, b.Fight == null ? 0 : Clamp(Math.Atan2(-gapX, gapD), -0.95, 0.95), 12, dt);
        }

        /// <summary>He goes on holding your blade off, and it rings once. True in the frame it does.</summary>
        public bool HoldOn(double beat)
        {
            Caught -= beat;
            return RingsAt(Moves.Since);
        }

        /// <summary>Your blades meet, and it rings once. True in the frame it does.</summary>
        public bool RingsAsLocked() => RingsAt(clash);

        bool RingsAt(double since)
        {
            if (rang || since < Snap - 0.002)
                return false;
            return rang = true;
        }

        /// <summary>His blade is on its way through the air, and leaves a streak.</summary>
        public bool Cuts(in Bout b) =>
            Moves.Act == Act.Clash && !rang || Moves.Act == Act.Strike && b.Next.Go > 0.12 || Moves.Act == Act.Follow && Moves.At < 3;

        /// <summary>He is beaten, and from here on he only falls, out of whatever he was doing. d: where the rules have him down the hall.</summary>
        public void GoDown(Foe e, Downfall fall, double aside, double d)
        {
            if (Fall != null)
                return;
            if (Moves.Act != Act.None)
                Moves.Start(Act.None);
            Fall = new FoeFall(e, this, fall, aside, e.X, d + shove - step);
        }
    }
}
