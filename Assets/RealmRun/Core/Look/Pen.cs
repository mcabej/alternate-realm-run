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

    // Plain: only a stand-in, a model is drawn there instead
    public struct Shape
    {
        public Mat Place;
        public int Color;
        public bool Plain;
    }

    /// <summary>
    /// Collects one frame of boxes and discs. Here X goes across, Y up and Z towards the camera, so something D metres down the
    /// hall sits at Z = -D. Whoever puts it on screen flips Z.
    /// </summary>
    public sealed class Pen
    {
        public readonly List<Shape> Boxes = new List<Shape>(1600),
            Discs = new List<Shape>(320);
        public readonly List<Placed> Models = new List<Placed>(800);

        /// <summary>While this is on, boxes and discs are only stand-ins: they keep the measure, but models are what you see.</summary>
        public bool Plain;
        public Mat Base = Mat.Identity;

        public void Clear()
        {
            Boxes.Clear();
            Discs.Clear();
            Models.Clear();
            Plain = false;
            Base = Mat.Identity;
        }

        /// <summary>Everything after this is placed inside this spot, D metres down the hall.</summary>
        public void At(double x, double y, double d, double rx = 0, double ry = 0, double rz = 0, double k = 1) =>
            Base = Mat.Of(x, y, -d, rx, ry, rz, k, k, k);

        public void Home() => Base = Mat.Identity;

        /// <summary>x, y and z are the middle. w, h and l are the size across, up and along.</summary>
        public void Box(
            int color,
            double x,
            double y,
            double z,
            double w,
            double h,
            double l,
            double rx = 0,
            double ry = 0,
            double rz = 0
        ) =>
            Boxes.Add(
                new Shape
                {
                    Color = color,
                    Plain = Plain,
                    Place = Base * Mat.Of(x, y, z, rx, ry, rz, w, h, l),
                }
            );

        public void Box(int color, Vec at, double w, double h, double l) => Box(color, at.X, at.Y, at.Z, w, h, l);

        /// <summary>A disc faces the camera until turned. l is how thick it is.</summary>
        public void Disc(int color, double x, double y, double z, double w, double h, double l, double rx = 0) =>
            Discs.Add(
                new Shape
                {
                    Color = color,
                    Plain = Plain,
                    Place = Base * Mat.Of(x, y, z, rx, 0, 0, w, h, l),
                }
            );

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

        /// <summary>The same model side by side across w metres, each stretched a little so they fill it.</summary>
        public void Row(Part part, double x, double w, double y, double z)
        {
            int n = Math.Max(1, (int)Math.Round(w));
            double one = w / n;
            for (int i = 0; i < n; i++)
                Put(part, x - w / 2 + (i + 0.5) * one, y, z, one);
        }
    }

    /// <summary>Grey is the world, red hurts and cannot be parried, yellow is a guard and the chance you get when it breaks.</summary>
    public static class Palette
    {
        public const int Mist = 0x6b78a4, // what the hall fades into
            Sky = 0xd5d8db,
            Floor = 0xc3c7cb,
            Line = 0xb3b8bd,
            Deck = 0xe2e4e7,
            DeckSide = 0x9ba1a8,
            Wall = 0xaeb3b9,
            Seam = 0x9fa5ac,
            Abyss = 0x2c2f34,
            Man = 0x666c75,
            ManDark = 0x4d535b,
            Hero = 0x17191d,
            Limb = 0x3f454d,
            Blade = 0xffffff,
            Plate = 0x8d939b,
            Red = 0xd3291f,
            Pale = 0xdb9f9b,
            Gold = 0xf2b705,
            Dim = 0x7d6a2a,
            Steel = 0x9fd8ff,
            Fire = 0xff3a22, // what a blade leaves in the air
            Open = 0xb09a55,
            Dust = 0xf1f2f4,
            White = 0xffffff,
            Shaded = 0x9aa0b4, // the side of a stone, next to a top in White
            Shade = 0xa6abb1,
            Boss = 0x3c4148,
            BossDark = 0x2b2f35,
            Block = 0x858b93,
            Far = 0xa3a8af,
            FarDark = 0x8f959d;
    }
}
