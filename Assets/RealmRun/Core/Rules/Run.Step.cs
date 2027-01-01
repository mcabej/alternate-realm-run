using System;

namespace RealmRun
{
    /// <summary>One tick: moving, falling, and whatever he runs into.</summary>
    public sealed partial class Run
    {
        // ---------- One tick ----------
        public void Step(double dt)
        {
            if (Moment.Freeze > 0)
            {
                Moment.Freeze -= dt;
                return;
            }
            if (!Active)
                return;
            Time += dt;
            Health.Pass(dt);
            lateTap = Math.Max(0, lateTap - dt);
            calm = Math.Max(0, calm - dt);
            if (Mode == Mode.Fight)
            {
                Land(You.Stand(Course, dt));
                StepFight(dt);
                return;
            }
            if (Tally.DropsChain(dt))
                Moment.Say(EventKind.Drop);
            Land(You.Run(Course, You.TopSpeed * Tally.Haste * Health.Pace, dt));
            Meet(dt);
        }

        void Land(Footing footing)
        {
            if (footing == Footing.Fell)
                Health.LoseLife("You fell down a pit.");
            if (footing == Footing.Lifted)
                Health.Protect(0.7);
        }

        void Meet(double dt)
        {
            while (First < Course.Items.Count && Course.Items[First].D + Course.Items[First].Len < You.D - 6)
                First++;
            for (int n = First; n < Course.Items.Count; n++)
            {
                var i = Course.Items[n];
                if (i.D - You.D > 60)
                    break;
                if (i.Done)
                    continue;
                if (!Course.Asleep && i is Mob m)
                {
                    Act(m, dt);
                    if (m.Done || m.Coming || m.Beaten > 0 || m.Past)
                    {
                        if (Mode != Mode.Run)
                            return;
                        continue;
                    }
                }
                i.Meet(this, i.D - You.D, Math.Abs(i.X - You.X), dt);
                if (Mode != Mode.Run)
                    return;
            }
        }

        internal void Gain(Power p)
        {
            Gear.Powers.Add(p);
            Health.Limit();
            Moment.Add(new GameEvent { Kind = EventKind.Power, Power = p });
        }
    }
}
