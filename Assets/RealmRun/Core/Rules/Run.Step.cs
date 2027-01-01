using System;
using static RealmRun.Maths;
using static RealmRun.Tuning;

namespace RealmRun
{
    /// <summary>One tick: moving, falling, and whatever he runs into.</summary>
    public sealed partial class Run
    {
        // ---------- One tick ----------
        public void Step(double dt)
        {
            if (Freeze > 0)
            {
                Freeze -= dt;
                return;
            }
            if (!Active)
                return;
            Time += dt;
            Safe = Math.Max(0, Safe - dt);
            Slowed = Math.Max(0, Slowed - dt * 0.8);
            lateTap = Math.Max(0, lateTap - dt);
            calm = Math.Max(0, calm - dt);
            if (Mode == Mode.Fight)
            {
                Land(You.Stand(Course, dt));
                StepFight(dt);
                return;
            }
            if (Chain > 0 && (ChainLeft -= dt) <= 0)
            {
                Say(EventKind.Drop);
                Chain = 0;
            }
            Land(You.Run(Course, You.TopSpeed * (1 + Math.Min(1, Chain / 40.0) * 0.28) * (1 - Slowed * 0.45), dt));
            Meet(dt);
        }

        void Land(Footing footing)
        {
            if (footing == Footing.Fell)
                LoseLife("You fell down a pit.");
            if (footing == Footing.Lifted)
                Safe = 0.7;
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
            Lives = Math.Min(Lives, MaxLives);
            Events.Add(new GameEvent { Kind = EventKind.Power, Power = p });
        }
    }
}
