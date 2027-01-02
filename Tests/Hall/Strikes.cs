using System;
using System.Collections.Generic;
using System.Linq;
using RealmRun;

/// <summary>A ram or a bed of spikes, as it is drawn, never goes back on its way out. At full speed you would only see it flicker.</summary>
sealed class Strikes
{
    readonly Dictionary<Item, double> shown = new Dictionary<Item, double>();
    readonly HashSet<Item> struck = new HashSet<Item>(); // these have been all the way out, and may draw back

    /// <summary>Looks at the next frame, and gives back what is wrong with it.</summary>
    public IEnumerable<string> See(Run run, Look look)
    {
        foreach (var item in run.Course.Items.Where(i => (i is Ram || i is Spikes) && !struck.Contains(i)))
        {
            double far = item is Ram ram ? Far(ram, look) : Far((Spikes)item, look);
            if (shown.TryGetValue(item, out double before) && far < before - 0.001)
                yield return $"a {item.GetType().Name} goes back from {before:0.00} to {far:0.00} in the middle of its strike";
            shown[item] = far;
            if (item is Ram { Out: 1 } || item is Spikes { Out: 1 })
            {
                struck.Add(item);
                if (double.IsInfinity(far))
                    yield return $"a {item.GetType().Name} strikes and is not drawn";
            }
        }
    }

    static double Far(Ram ram, Look look) =>
        Drawn(look, TrapParts.Ram, ram.D, 0.1).Select(m => -ram.Side * m.M03).DefaultIfEmpty(double.NegativeInfinity).First();

    static double Far(Spikes bed, Look look) =>
        Drawn(look, TrapParts.SpikeBed, bed.D + bed.Len / 2, bed.Len / 2)
            .Select(m => m.M13)
            .DefaultIfEmpty(double.NegativeInfinity)
            .First();

    static IEnumerable<Mat> Drawn(Look look, Model part, double d, double near) =>
        look.Pen.Models.Where(m => m.Part == part && Math.Abs(m.Place.M23 + d) <= near).Select(m => m.Place);
}
