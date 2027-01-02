using System;
using System.Collections.Generic;

namespace RealmRun
{
    public struct Vec
    {
        public double X,
            Y,
            Z;

        public Vec(double x, double y, double z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public static Vec operator -(Vec a, Vec b) => new Vec(a.X - b.X, a.Y - b.Y, a.Z - b.Z);

        public static Vec operator +(Vec a, Vec b) => new Vec(a.X + b.X, a.Y + b.Y, a.Z + b.Z);

        public static Vec operator *(Vec a, double k) => new Vec(a.X * k, a.Y * k, a.Z * k);

        public static double Dot(Vec a, Vec b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;

        public static Vec Cross(Vec a, Vec b) => new Vec(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);

        public Vec Normal
        {
            get
            {
                double n = Math.Sqrt(Dot(this, this));
                return this * (1 / n);
            }
        }
    }

    /// <summary>Position, turn and size as three rows of four. Turns go round Y, then X, then Z, like Unity's.</summary>
    public struct Mat
    {
        public double M00,
            M01,
            M02,
            M03,
            M10,
            M11,
            M12,
            M13,
            M20,
            M21,
            M22,
            M23;
        public static readonly Mat Identity = new Mat
        {
            M00 = 1,
            M11 = 1,
            M22 = 1,
        };

        public static Mat Of(double x, double y, double z, double rx, double ry, double rz, double w, double h, double l)
        {
            double sx = 0,
                cx = 1,
                sy = 0,
                cy = 1,
                sz = 0,
                cz = 1;
            if (rx != 0)
            {
                sx = Math.Sin(rx);
                cx = Math.Cos(rx);
            }
            if (ry != 0)
            {
                sy = Math.Sin(ry);
                cy = Math.Cos(ry);
            }
            if (rz != 0)
            {
                sz = Math.Sin(rz);
                cz = Math.Cos(rz);
            }
            return new Mat
            {
                M00 = (cy * cz + sy * sx * sz) * w,
                M01 = (sy * sx * cz - cy * sz) * h,
                M02 = sy * cx * l,
                M03 = x,
                M10 = cx * sz * w,
                M11 = cx * cz * h,
                M12 = -sx * l,
                M13 = y,
                M20 = (cy * sx * sz - sy * cz) * w,
                M21 = (sy * sz + cy * sx * cz) * h,
                M22 = cy * cx * l,
                M23 = z,
            };
        }

        public static Mat operator *(Mat a, Mat b) =>
            new Mat
            {
                M00 = a.M00 * b.M00 + a.M01 * b.M10 + a.M02 * b.M20,
                M01 = a.M00 * b.M01 + a.M01 * b.M11 + a.M02 * b.M21,
                M02 = a.M00 * b.M02 + a.M01 * b.M12 + a.M02 * b.M22,
                M03 = a.M00 * b.M03 + a.M01 * b.M13 + a.M02 * b.M23 + a.M03,
                M10 = a.M10 * b.M00 + a.M11 * b.M10 + a.M12 * b.M20,
                M11 = a.M10 * b.M01 + a.M11 * b.M11 + a.M12 * b.M21,
                M12 = a.M10 * b.M02 + a.M11 * b.M12 + a.M12 * b.M22,
                M13 = a.M10 * b.M03 + a.M11 * b.M13 + a.M12 * b.M23 + a.M13,
                M20 = a.M20 * b.M00 + a.M21 * b.M10 + a.M22 * b.M20,
                M21 = a.M20 * b.M01 + a.M21 * b.M11 + a.M22 * b.M21,
                M22 = a.M20 * b.M02 + a.M21 * b.M12 + a.M22 * b.M22,
                M23 = a.M20 * b.M03 + a.M21 * b.M13 + a.M22 * b.M23 + a.M23,
            };

        public Vec Apply(double x, double y, double z) =>
            new Vec(M00 * x + M01 * y + M02 * z + M03, M10 * x + M11 * y + M12 * z + M13, M20 * x + M21 * y + M22 * z + M23);

        /// <summary>Which way something points out here that points along v in there.</summary>
        internal Vec Turn(Vec v)
        {
            var o = Apply(0, 0, 0);
            return (Apply(v.X, v.Y, v.Z) - o).Normal;
        }

        /// <summary>The opposite of Apply, for a place that is the same size all ways.</summary>
        public Vec Undo(Vec v)
        {
            v -= new Vec(M03, M13, M23);
            double k = 1 / (M00 * M00 + M10 * M10 + M20 * M20);
            return new Vec(
                (M00 * v.X + M10 * v.Y + M20 * v.Z) * k,
                (M01 * v.X + M11 * v.Y + M21 * v.Z) * k,
                (M02 * v.X + M12 * v.Y + M22 * v.Z) * k
            );
        }
    }

    /// <summary>
    /// Collects one frame of models. Here X goes across, Y up and Z towards the camera, so something D metres down the
    /// hall sits at Z = -D. Whoever puts it on screen flips Z.
    /// </summary>
    public sealed class Pen
    {
        public readonly List<Placed> Models = new List<Placed>(800);
        public readonly List<Lamp> Lamps = new List<Lamp>();
        internal Mat Base = Mat.Identity;

        /// <summary>Where you look from, for what always turns its flat side to you.</summary>
        internal Vec Eye;

        public void Clear()
        {
            Models.Clear();
            Lamps.Clear();
            Base = Mat.Identity;
        }

        /// <summary>Everything after this is placed inside this spot, D metres down the hall.</summary>
        public void At(double x, double y, double d, double rx = 0, double ry = 0, double rz = 0, double k = 1) =>
            Base = Mat.Of(x, y, -d, rx, ry, rz, k, k, k);

        public void Home() => Base = Mat.Identity;

        /// <summary>A model with its own origin at x, y, z, stretched by w, h and l. The colour multiplies its own.</summary>
        public void Put(
            Part part,
            double x,
            double y,
            double z,
            double w = 1,
            double h = 1,
            double l = 1,
            double rx = 0,
            double ry = 0,
            double rz = 0,
            int color = 0xffffff,
            double glow = 0
        ) =>
            Models.Add(
                new Placed
                {
                    Part = part,
                    Color = color,
                    Glow = glow,
                    Place = Base * Mat.Of(x, y, z, rx, ry, rz, w, h, l),
                }
            );

        /// <summary>It lights whatever is round it for this frame, and there is nothing to see of it itself. reach: in metres.</summary>
        internal void Shine(Vec at, double reach, int color, double strength) =>
            Lamps.Add(
                new Lamp
                {
                    At = at,
                    Reach = reach,
                    Color = color,
                    Strength = strength,
                }
            );

        /// <summary>A picture on the floor, d metres down the hall: w wide and l long.</summary>
        public void Flat(Part part, double x, double y, double d, double w, double l, int color, double glow = 1) =>
            Put(part, x, y, -d, w, l, 1, -Math.PI / 2, 0, 0, color, glow);

        /// <summary>A thread of light, brightest at its head. However it lies, its flat side is to the camera.</summary>
        internal void Needle(Vec tail, Vec head, double wide, int color, double glow)
        {
            Vec way = head - tail,
                to = Eye - head,
                side = Vec.Cross(to, way);
            double broad = Math.Sqrt(Vec.Dot(side, side)),
                seen = broad / Math.Sqrt(Vec.Dot(to, to)); // how long it looks, which is next to nothing when it points at the camera
            if (glow <= 0.01 || broad < 1e-6)
                return;
            side *= Math.Min(wide, seen * 0.25) / broad;
            var mid = (tail + head) * 0.5;
            Models.Add(
                new Placed
                {
                    Part = Parts.Pull,
                    Color = color,
                    Glow = glow,
                    Place = new Mat
                    {
                        M00 = way.X,
                        M10 = way.Y,
                        M20 = way.Z,
                        M01 = side.X,
                        M11 = side.Y,
                        M21 = side.Z,
                        M03 = mid.X,
                        M13 = mid.Y,
                        M23 = mid.Z,
                    },
                }
            );
        }

        /// <summary>The same model side by side across w metres, each stretched a little so they fill it.</summary>
        public void Row(Part part, double x, double w, double y, double z)
        {
            int n = Math.Max(1, (int)Math.Round(w));
            double one = w / n;
            for (int i = 0; i < n; i++)
                Put(part, x - w / 2 + (i + 0.5) * one, y, z, one);
        }
    }

    /// <summary>Grey is the world. What you cannot parry is black with a burning rim, and never just a colour. Yellow is a guard and the chance you get when it breaks.</summary>
    public static class Palette
    {
        public const int Mist = 0x6b78a4, // what the hall fades into
            Man = 0x666c75,
            Plate = 0x8d939b,
            Red = 0xd3291f,
            Gold = 0xf2b705,
            Steel = 0x9fd8ff,
            Void = 0x0a0706, // a blade that drinks the light
            Corona = 0xffe3bd, // and the rim that burns round it
            Dust = 0xf1f2f4,
            White = 0xffffff,
            Shaded = 0x9aa0b4; // the side of a stone, next to a top in White
    }
}
