using System;

namespace RealmRun
{
    /// <summary>How far you got at a gate as one number, which the save keeps: up to King on the road to him, and from there on what he has lost, out of a hundred.</summary>
    public static class Reach
    {
        public const int King = 100,
            All = 200;

        public static int Of(Run run)
        {
            if (run.Mode == Mode.Win)
                return All;
            var boss = run.Fight?.Boss;
            return boss != null
                ? All - Math.Max(1, (int)Math.Ceiling(boss.Hp / boss.MaxHp * 100))
                : Math.Min(King - 1, (int)(run.You.D / run.Course.End * 100));
        }
    }
}
