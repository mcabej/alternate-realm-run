using System;

namespace RealmRun
{
    /// <summary>Somebody who works at your base, as far as the save cares. Who they are and what their job is goes in a table of its own, by this name. They never fight.</summary>
    [Serializable]
    public sealed class Recruit
    {
        public static readonly string[] Tiers = { "E", "D", "C", "B", "A", "S" };

        // tier: a place in Tiers. xp: towards what they learn on the job. closeness: how well you know each other
        public string who;
        public int tier,
            xp,
            closeness;

        public void Repair()
        {
            tier = Math.Max(0, Math.Min(Tiers.Length - 1, tier));
            xp = Math.Max(0, xp);
            closeness = Math.Max(0, closeness);
        }
    }
}
