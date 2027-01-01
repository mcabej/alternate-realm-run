namespace RealmRun
{
    /// <summary>Your blade on the run: what happens when it cuts somebody down.</summary>
    public sealed class Cutter
    {
        readonly Course course;
        readonly Runner you;
        readonly Gear gear;
        readonly Tally tally;
        readonly Health health;
        readonly Moment moment;
        int ricochet;

        internal Cutter(Course course, Runner you, Gear gear, Tally tally, Health health, Moment moment)
        {
            this.course = course;
            this.you = you;
            this.gear = gear;
            this.tally = tally;
            this.health = health;
            this.moment = moment;
        }

        /// <summary>free: nobody feels it, and it does not ricochet.</summary>
        internal void Cut(Mob i, bool free = false)
        {
            i.Done = true;
            i.Coming = false;
            tally.AddCut();
            if (!free)
                moment.Freeze = 0.028;
            moment.Add(
                new GameEvent
                {
                    Kind = EventKind.Cut,
                    X = i.X,
                    Y = i.Y,
                    Z = i.D,
                    Mob = i,
                    Flag = i.Swung > 0,
                }
            );
            if (gear.Has(Power.Blood) && tally.Chain % 25 == 0)
                health.Heal();
            if (free || !gear.Has(Power.Bounce) || ++ricochet % 3 != 0)
                return;
            foreach (var o in course.Items)
                if (o is Mob m && !m.Done && m.D > you.D + 1 && m.D < you.D + 16)
                {
                    Cut(m, true);
                    break;
                }
        }
    }
}
