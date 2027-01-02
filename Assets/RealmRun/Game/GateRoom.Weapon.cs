using System;
using UnityEngine;

namespace RealmRun
{
    /// <summary>His weapon, next to him: a blade or a hammer stands in the floor, the hook hangs on its chain.</summary>
    public sealed partial class GateRoom
    {
        // ---------- His weapon, next to him: a blade or a hammer stands in the floor, the hook hangs on its chain ----------
        const double Falls = 0.26,
            Pulls = 0.29,
            Back = -0.78,
            Top = 6.2,
            Hangs = 1.27; // seconds a new one falls, when on his way in he has hold of it, the spot where it is, how high the chain comes from and how high the hook is
        double Side => OnChain ? 0.69 : 0.66;
        bool OnChain => (Weapon)weapon == Weapon.Hook;
        HeldModel InHand =>
            (Weapon)weapon == Weapon.Hammer ? Parts.Hammer
            : OnChain ? Parts.Hook
            : Parts.Sword;

        // Where its grip is and which way it points from there. lean: how far from straight down
        (Vec grip, Vec way, double lean, double turn) Waits()
        {
            double left = Maths.Clamp(-landed / Falls, 0, 1),
                since = Math.Max(0, landed),
                high = left * (2 - left) * 4.2,
                turn = (Weapon)weapon == Weapon.Hammer ? 0.5 : Math.PI / 2,
                lean;
            // it swings from the top, and the chain gives when it is taut
            if (OnChain)
            {
                lean = Math.Sin(time * 1.25) * 0.014 + Math.Sin(since * 3.1) * Math.Exp(-since * 1.1) * 0.05;
                double n = Top - Hangs - high + Math.Sin(since * 17) * Math.Exp(-since * 6) * 0.16;
                var down = new Vec(Math.Sin(lean), -Math.Cos(lean), 0);
                return (new Vec(Side, Top, Back) + down * n, down, lean, turn);
            }
            bool heavy = (Weapon)weapon == Weapon.Hammer;
            lean =
                (heavy ? 0.05 : 0.11)
                + Math.Sin(since * 46)
                    * Math.Exp(-since * 9)
                    * (
                        landed > 0
                            ? heavy
                                ? 0.04
                                : 0.09
                            : 0
                    ); // it hits the stone and shivers
            var way = new Vec(Math.Sin(lean) * Math.Sin(turn), -Math.Cos(lean), Math.Sin(lean) * Math.Cos(turn));
            return (new Vec(Side, high, Back) + way * (heavy ? -1.30 : -1.20), way, lean, turn);
        }

        void Chain(Vec grip, double up) // from the ring at the end of its handle to somewhere over the picture, all of it this much higher
        {
            var way = (new Vec(Side, Top, Back) - grip).Normal;
            var from = grip + way * 0.25;
            const double link = 0.5;
            for (double n = link / 2; from.Y + n < Top; n += link)
            {
                var at = from + way * n;
                Pen.Put(Parts.Chain, at.X, at.Y + up, at.Z, 0.75, 0.75, link, -Math.Asin(way.Y), Math.Atan2(way.X, way.Z), 0, Hex(Light));
            }
        }

        void Broken() // the stone gave where it came down, and it stays like that when he has pulled it out
        {
            if (OnChain || landed < 0 || !Armed)
                return;
            bool heavy = (Weapon)weapon == Weapon.Hammer;
            double up = Smooth(landed / 0.07) * (Mirrored ? 1 - mirror.Here : 1);
            int n = heavy ? 13 : 8;
            var (grip, way, _, _) = Waits();
            var hit = grip + way * (grip.Y / -way.Y);
            for (int i = 0; i < n; i++)
            {
                double a = (i + 0.5 * Drift(i, 3.3)) * Math.PI * 2 / n,
                    far = heavy ? 0.27 + 0.10 * Drift(i, 5.1) : 0.055 + 0.055 * Drift(i, 5.1),
                    s = (heavy ? 0.12 : 0.065) * (0.6 + 0.8 * Drift(i, 7.9)) * up;
                Pen.Put(
                    StoneParts.Ground,
                    hit.X + Math.Sin(a) * far,
                    s * 0.05,
                    hit.Z + Math.Cos(a) * far,
                    s * (0.9 + 0.5 * Drift(i, 2.2)),
                    s * 0.5,
                    s,
                    0.25 + 0.45 * Drift(i, 9.4),
                    a + (Drift(i, 6.6) - 0.5) * 0.9,
                    (Drift(i, 4.4) - 0.5) * 0.5,
                    i % 3 == 0 ? 0xc4c4d4 : 0xffffff
                );
            }
        }

        void Waiting()
        {
            if (!Armed)
                return;
            var (grip, _, lean, turn) = Waits();
            Pen.Put(InHand, grip.X, grip.Y + Lifted, grip.Z, 1, 1, 1, Math.PI / 2 - lean, turn);
            if (OnChain)
            {
                Chain(grip, Lifted);
                return;
            }
            if (landed < 0 || landed > 0.55)
                return;
            int light = Hex(Light);
            double k = landed / 0.55,
                wide = 1 - (1 - k) * (1 - k) * (1 - k),
                rest = (1 - k) * (1 - k); // a ring and dust where it hit
            Pen.Put(Parts.Ring, Side, 0.04, Back, 0.4 + wide * 2.4, 0.4 + wide * 2.4, 1, -Math.PI / 2, 0, 0, light, rest * 0.16);
            for (int n = 0; n < 14; n++)
            {
                double a = n * 0.45 + Drift(n, 2.7),
                    go = wide * (0.30 + 0.60 * Drift(n, 4.1)),
                    s = (0.5 + 0.7 * Drift(n, 8.3)) * (0.5 + wide);
                Pen.Put(
                    Parts.Puff,
                    Side + Math.Cos(a) * go,
                    0.08 + wide * 0.40 * Drift(n, 6.1),
                    Back + Math.Sin(a) * go,
                    s,
                    s,
                    1,
                    0,
                    0,
                    0,
                    0xd8dcec,
                    rest * 0.9
                );
            }
        }

        float Jolt =>
            OnChain || landed < 0 || landed > 0.4
                ? 0
                : (float)(Math.Sin(landed * 60) * Math.Exp(-landed * 14)) * ((Weapon)weapon == Weapon.Hammer ? 0.035f : 0.014f);

        // He waits with his arms folded, or at ease in the mirror, the way the clip has it, and nothing is done to that. Press Run and he turns, sprints, and pulls his weapon out of the floor as he passes it
        void Stand()
        {
            const double Spin = 0.24,
                Off = 0.10,
                Push = 36,
                Stride = 5; // seconds to turn and until he gets going, how hard he sets off, and metres for two steps
            var f = hero;
            f.Clear();
            f.Who = this;
            f.Role = Roles.Hero;
            f.Away = true;
            f.Floor = 0;
            f.Beat = step;
            f.Gaze = 0.4;
            f.Planted = going < 0 && !Mirrored; // in the mirror a finger turns him, feet and all
            if (going < 0)
            {
                f.Body = Mat.Of(0, 0, 0, 0, Facing, 0, 1, 1, 1);
                f.Move = Mirrored ? Clips.AtEase : Clips.Folded; // folded arms would hide half of what he has on
                f.At = time % f.Move.Length;
                f.Ease = 0.3;
                shine.On(f, HeadHeight, Light);
                Waiting();
            }
            else
            {
                landed = Math.Max(0, landed); // he cannot take it while it is still on its way down
                double k = Smooth(going / Spin),
                    t = Math.Max(0, going - Off),
                    on = Push / 2 * t * t,
                    steps = on / Stride;
                f.Body = Mat.Of(0, 0, -on, 0, Maths.Lerp(Facing, Math.PI * 2, k), 0, 1, 1, 1);
                f.Move = Clips.Run;
                f.At = Clips.RunAt(0.05 + Math.Max(going * 1.1, steps), Stride);
                f.Ease = 0.2;
                var (grip, way, lean, turn) = Waits();
                if (going < Pulls)
                {
                    Waiting();
                    f.Stuck = true;
                    f.HandRight = (Weapon)weapon == Weapon.Sword ? grip + way * Puppet.Under : grip;
                    f.AimRight = way;
                    f.EdgeRight = EdgeOf(lean, turn);
                    f.HoldRight = Smooth((going - 0.06) / (Pulls - 0.08));
                } // his hand goes to it
                else
                {
                    f.Right = InHand;
                    Wielding.Carry(f, (Weapon)weapon, time);
                    if (OnChain)
                        Chain(grip, (going - Pulls) * (going - Pulls) * 90);
                } // he has it, and brings it up to how he carries it on the run. The chain goes back up
            }
            Cast.Clear();
            Cast.Add(f);
        }

        static double Smooth(double k)
        {
            k = Maths.Clamp(k, 0, 1);
            return k * k * (3 - 2 * k);
        }

        static Vec EdgeOf(double lean, double turn) =>
            new Vec(Math.Sin(turn) * Math.Cos(lean), Math.Sin(lean), Math.Cos(turn) * Math.Cos(lean)); // which way the edge of the one next to him faces, so it does not spin in his fist when he has it

        // Pictures from here on are in Unity's space, where the hall runs along +Z
        // the gate over his head and the floor under his feet, clear of the name and the buttons
        public static Vector3 Eye = new Vector3(0.05f, 1.75f, -4.6f),
            Aim = new Vector3(0, 1.2f, 0);
        public static float Fov = 50;

        /// <summary>How far down the screen the middle of the gate is, from 0 to 1.</summary>
        public const float Middle = 0.272f;

        public void See(Camera camera)
        {
            float t = (float)time,
                k = Going;
            k = k * k * k;
            var eye =
                Eye + new Vector3(Mathf.Sin(t * 0.31f) * 0.10f, Mathf.Sin(t * 0.43f) * 0.04f + Jolt, 0) + Vector3.right * (swing * 0.9f);
            var at = Aim; // it swings in from the side you turn to
            eye = Vector3.Lerp(eye, new Vector3(0, 3.0f, (float)Gate - 0.6f), k) + Vector3.up * (0.25f * Mathf.Sin(k * Mathf.PI)); /* behind him all the way */
            at = Vector3.Lerp(at, new Vector3(0, 3.1f, (float)Gate + 4), Mathf.Clamp01(k * 3));
            var turn = Quaternion.LookRotation(at - eye);
            float fov = Mathf.Lerp(Fov, 78, k);
            mirror.See(1 - Mathf.SmoothStep(0, 1, Going * 2.5f), HeadHeight, camera.aspect, t, ref eye, ref turn, ref fov);
            camera.transform.SetPositionAndRotation(eye, turn);
            camera.fieldOfView = fov;
        }
    }
}
