using System;
using System.Collections.Generic;
using System.Linq;
using RealmRun;

/// <summary>Whatever shoots out, as it is drawn, never goes back on its way out, and it is there to be seen when it strikes. At full speed you would only see it flicker.</summary>
sealed class Strikes
{
    const double Shiver = 0.04; // it may tremble this much as it waits

    readonly Dictionary<Item, double> shown = new Dictionary<Item, double>();
    readonly HashSet<Item> struck = new HashSet<Item>(); // these have been all the way out, and may draw back

    /// <summary>Looks at the next frame, and gives back what is wrong with it.</summary>
    public IEnumerable<string> See(Run run, Look look)
    {
        foreach (var item in run.Course.Items.Where(i => !struck.Contains(i)))
        {
            if (!(Far(item, look) is double far))
                continue;
            if (shown.TryGetValue(item, out double before) && far < before - Shiver)
                yield return $"a {item.GetType().Name} goes back from {before:0.00} to {far:0.00} in the middle of its strike";
            shown[item] = far;
            if (!Out(item))
                continue;
            struck.Add(item);
            if (double.IsInfinity(far))
                yield return $"a {item.GetType().Name} strikes and is not drawn";
        }
    }

    static bool Out(Item item) =>
        item switch
        {
            Ram ram => ram.Out == 1,
            Spikes bed => bed.Out == 1,
            FireJets jets => jets.Out == 1,
            Darts darts => darts.Flying,
            Portcullis gate => gate.Shut && gate.Up == 0,
            WeakFloor floor => floor.Falling >= 0,
            _ => false,
        };

    // How far out it is drawn, or nothing if it is not one of these
    static double? Far(Item item, Look look) =>
        item switch
        {
            Ram ram => Most(Drawn(look, TrapParts.Ram, ram.D, 0.1), m => -ram.Side * m.Place.M03),
            Spikes bed => Most(Drawn(look, TrapParts.SpikeBed, bed.D + bed.Len / 2, bed.Len / 2), m => m.Place.M13),
            FireJets jets => Most(
                Drawn(look, Parts.Jet, jets.D, 0.1).Where(m => m.Place.M03 > jets.From - 1 && m.Place.M03 < jets.To + 1),
                m => m.Glow
            ),
            Darts darts => Most(Drawn(look, TrapParts.Dart, darts.D + darts.Len / 2, 1.5), m => 0),
            Portcullis gate => Most(Drawn(look, TrapParts.Portcullis, gate.D, 0.1), m => -m.Place.M13),
            WeakFloor floor => Most(Drawn(look, TrapParts.WeakSlab, floor.D + floor.Len / 2, floor.Len / 2), m => 0),
            _ => null,
        };

    static double Most(IEnumerable<Placed> drawn, Func<Placed, double> far) =>
        drawn.Select(far).DefaultIfEmpty(double.NegativeInfinity).Max();

    static IEnumerable<Placed> Drawn(Look look, Part part, double d, double near) =>
        look.Pen.Models.Where(m => m.Part == part && Math.Abs(m.Place.M23 + d) <= near);
}
