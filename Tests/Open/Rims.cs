using System;
using System.Collections.Generic;
using System.Linq;
using RealmRun;

/// <summary>The lip along both sides of an open road: everywhere the floor ends there and is level, once, and nowhere else.</summary>
static class Rims
{
    const double near = 0.03; // metres beside the end of a gap or a platform that are not looked at

    public static void Check(Findings findings, Course course, double from)
    {
        double to = from + 90;
        var pen = new Pen();
        new LedgeScenery(course).Draw(pen, from, to, 0);
        var ends = course
            .Pits.SelectMany(p => new[] { p.D, p.D + p.Len })
            .Concat(course.Decks.SelectMany(k => new[] { k.D, k.D + k.Ramp, k.D + k.Len }))
            .ToList();
        for (int side = -1; side < 2; side += 2)
        {
            var laid = Laid(pen, side);
            for (double d = from + 0.005; d < to; d += 0.05)
            {
                if (ends.Exists(e => Math.Abs(e - d) < near))
                    continue;
                double floor = course.FloorWithin(side * Edges.Room, d);
                bool level = floor > Course.Bottomless && course.FloorWithin(side * Edges.Room, d + near / 2) == floor;
                var here = laid.Where(l => d > l.From && d < l.To).ToList();
                if (here.Count > (level ? 1 : 0))
                    findings.Wrong(level ? "the edge of the road is laid twice" : "the edge of the road goes on where there is no road");
                else if (here.Count == 0 && level)
                    findings.Wrong("a piece of the edge of the road is missing");
                else if (level && Math.Abs(here[0].Y - floor) > 0.1)
                    findings.Wrong("the edge of the road is not as high as the road");
                else if (level)
                    findings.Saw("edge of the road");
            }
            foreach (var l in laid.Where(l => l.To - l.From > 1.5))
                findings.Wrong($"a piece of the edge is pulled out to {l.To - l.From:0.0} metres");
        }
    }

    static List<(double From, double To, double Y)> Laid(Pen pen, int side) =>
        (
            from m in pen.Models
            where m.Part == StoneParts.Lip
            let a = m.Place.Apply(-0.5, 0, 0)
            let b = m.Place.Apply(0.5, 0, 0)
            where a.X * side > Edges.Room
            select (Math.Min(-a.Z, -b.Z), Math.Max(-a.Z, -b.Z), a.Y)
        ).ToList();
}
