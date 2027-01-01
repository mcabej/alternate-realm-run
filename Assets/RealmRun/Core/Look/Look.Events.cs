using System;
using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>What flies about and shakes when something happens: dust, sparks, pieces.</summary>
    public sealed partial class Look
    {
        // ---------- Things that just happened ----------
        double Off(double by) => (random() - 0.5) * by;

        void Dust(double x, double y, double d, int n, double up = 2, double back = 0, double size = 0.13)
        {
            for (int i = 0; i < n; i++)
            {
                double w = size * (0.6 + random() * 0.8);
                bits.Add(
                    new Bit
                    {
                        X = x + Off(0.4),
                        Y = y + 0.08,
                        Low = y + w / 2,
                        D = d + Off(0.3),
                        W = w,
                        H = w,
                        L = w,
                        Color = Palette.Dust,
                        Part = Part.Puff,
                        Vx = Off(5),
                        Vy = random() * up,
                        Vd = back + Off(3),
                        R = random(),
                        Vr = 5,
                        T = 0.25 + random() * 0.2,
                    }
                );
            }
        }

        void Chips(Run s, int n, double x, double z, int color, double up, double w = 0.16)
        {
            for (int i = 0; i < n; i++)
                bits.Add(
                    new Bit
                    {
                        X = x + Off(0.5),
                        Y = 1.2 + random() * 0.5,
                        D = s.You.D + z - 0.3,
                        W = w,
                        H = w,
                        L = w,
                        Color = color,
                        Part = Part.Gem,
                        Vx = Off(9),
                        Vy = up * random() + 1,
                        Vd = Off(6),
                        Vr = Off(20),
                        T = 0.35 + random() * 0.25,
                    }
                );
        }

        void Shard(Run s, double x, double y, double d, double w, double h, double l, int color, double up) =>
            bits.Add(
                new Bit
                {
                    X = x,
                    Y = y,
                    D = d,
                    W = w,
                    H = h,
                    L = l,
                    Color = color,
                    Vx = Off(5) + (x - s.You.X) * 1.5,
                    Vy = up + random() * 2,
                    Vd = s.You.Speed * 0.7 + random() * 5,
                    Vr = Off(14),
                    T = 0.8,
                }
            );

        // steel on steel. caught: it was your cut that was stopped
        void Meet(bool good, bool caught)
        {
            clean = good;
            if (me != null)
            {
                me.Parry = 0;
                me.Cut = -1;
                me.Clean = good;
                me.Caught = caught;
            }
        }

        // way: l, r, u or d
        void Slice(char way)
        {
            if (me != null)
            {
                me.Cut = 0;
                me.Fresh = true;
                me.Way = way;
                me.Parry = -1;
            }
        }

        bool cutLeft;

        void Shake(double by) => shake = Math.Max(shake, by);

        public void Seen(Run s, GameEvent e)
        {
            switch (e.Kind)
            {
                case EventKind.Cut:
                    Shard(s, e.X, e.Y + 1.25, e.Z, 0.62, 0.8, 0.36, Palette.Man, 5);
                    Shard(s, e.X, e.Y + 0.45, e.Z, 0.5, 0.75, 0.3, Palette.ManDark, 2);
                    Fell(e.X, e.Z, (e.X - s.You.X) * 1.6 + (e.X < s.You.X ? -1.2 : 1.2), 4.5, s.You.Speed * 0.75, 0.75);
                    if (e.Mob is Shieldman)
                        Shard(s, e.X, e.Y + 0.9, e.Z, 1.2, 1.3, 0.12, Palette.Plate, 4);
                    // sparks, if you caught him mid-swing
                    if (e.Flag)
                        Chips(s, 6, e.X, e.Z - s.You.D, Palette.White, 6, 0.18);
                    Slice((cutLeft = !cutLeft) ? 'l' : 'r');
                    if (s.Gear.Weapon == Weapon.Hook)
                    {
                        hook = 0.12;
                        hookAt = new Vec(e.X, e.Y + 1, e.Z);
                    }
                    break;
                case EventKind.Jump:
                    if (me != null)
                    {
                        me.Push = 0.12;
                        me.Land = 0;
                        Dust(s.You.X, Math.Max(0, s.You.Y - 0.1), s.You.D, 7, 3, s.You.Speed * 0.4);
                    }
                    break;
                case EventKind.Kick:
                    if (me != null)
                        Dust(Math.Sign(s.You.X) * Room * 0.97, s.You.Y + 0.4, s.You.D, 7, 3, s.You.Speed * 0.5);
                    break;
                case EventKind.Land:
                    double hard = Clamp((e.X - 0.12) * 2.4, 0, 1);
                    if (me != null && hard > 0)
                    {
                        me.Land = 0.2;
                        me.Hard = hard;
                        Dust(s.You.X, s.You.Y, s.You.D, (int)Math.Floor(4 + hard * 8 + 0.5), 3, s.You.Speed * 0.55);
                        Shake(hard * 0.07);
                    }
                    break;
                case EventKind.Fight:
                    if (me != null)
                    {
                        me.Brake = 0.4;
                        Dust(s.You.X, 0, s.You.D + 0.4, 14, 3, 3);
                    }
                    if (e.Number > 5)
                    {
                        shake = 0.2;
                        punch = 0.2;
                    }
                    break;
                case EventKind.Hurt:
                    shake = 0.35;
                    break;
                case EventKind.Hit:
                    Slice(s.Moment.SwingSide > 0 ? 'r' : 'l');
                    Chips(s, e.Flag ? 7 : 2, e.X, e.Z, e.Flag ? Palette.Gold : Palette.Plate, e.Flag ? 5 : 3);
                    if (e.Flag)
                        punch = Math.Max(punch, 0.06);
                    if (e.Pressed)
                        Chips(s, 4, e.X, e.Z, Palette.White, 4);
                    break;
                case EventKind.Slash:
                    Slice(e.Way);
                    punch = 0.1;
                    Chips(s, e.Flag ? 9 : 5, e.X, e.Z, e.Flag ? Palette.Gold : Palette.Man, 5);
                    break;
                case EventKind.Parry: // Ring makes the sparks, once the blades have met
                    Meet(e.Flag, false);
                    returned = e.Far;
                    if (!returned)
                        break;
                    clashHand = s.Moment.SwingSide;
                    clashAt = new Vec(s.You.X + (me?.Ox ?? 0), s.You.Y + 1.2, -(s.You.D + (me?.Oz ?? 0) + 0.8));
                    Ring(e.Flag, 0); // only his wave met your blade, and it flies back at him
                    for (int i = -3; i < 4; i++)
                        bits.Add(
                            new Bit
                            {
                                X = s.You.X + i * 0.5,
                                Y = 1.2,
                                D = s.You.D + 1,
                                W = 0.45,
                                H = 0.3,
                                L = 0.24,
                                Color = Palette.White,
                                Part = Part.Gem,
                                Vx = (e.X - s.You.X - i * 0.5) * 3,
                                Vy = 3,
                                Vd = 26,
                                T = 0.3,
                            }
                        );
                    break;
                case EventKind.Clash:
                    Meet(false, true);
                    blocker = s.Fight?.Attack?.Foe;
                    punch = 0.16;
                    Shake(0.18);
                    Dust(e.X, e.Y, s.You.D + e.Z, 8, 3, s.You.Speed * 0.7);
                    break;
                case EventKind.Stage:
                    shake = 0.4;
                    punch = 0.15;
                    var q = s.Fight.Front;
                    if (q != null)
                    {
                        Dust(q.X, 0, s.You.D + q.Z, 30, 5, -3, 0.2);
                        Chips(s, 18, q.X, q.Z, Palette.Red, 9, 0.2);
                    }
                    break;
                case EventKind.Swing:
                    if (e.Blow == BlowKind.Slam)
                    {
                        Shake(0.2);
                        if (!e.Flag && s.Fight?.Front != null)
                            Dust(s.Fight.Front.X, 0, s.You.D + 0.7, 10, 3, 0, 0.16);
                    }
                    if (e.Flag)
                    {
                        Shake(0.32);
                        var f = s.Fight;
                        Dust(
                            f == null ? 0
                                : f.Attack != null ? f.Attack.Aim
                                : f.Front != null ? f.Front.X
                                : 0,
                            0,
                            s.You.D + 1.6,
                            18,
                            4,
                            0,
                            0.2
                        );
                    }
                    break;
                case EventKind.Break:
                    punch = 0.2;
                    Chips(s, 16, e.X, e.Z, Palette.Gold, 7);
                    break;
                case EventKind.Combo:
                    if (e.Combo != null)
                    {
                        Shake(0.18);
                        Chips(s, 10, e.X, e.Z, e.Flag ? Palette.Gold : Palette.Man, 7, 0.22);
                    }
                    break;
                case EventKind.Kill:
                    bool big = e.Foe.Body.Downfall.Heavy;
                    Chips(s, big ? 16 : 5, e.X, e.Z, Palette.Man, big ? 8 : 5, big ? 0.22 : 0.14);
                    if (big)
                        Shake(0.3);
                    break;
            }
        }
    }
}
