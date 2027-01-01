#if UNITY_EDITOR || REALMRUN_STAGING
using System;

namespace RealmRun
{
    // How hard they make it
    sealed partial class Dev
    {
        void EnemiesPart()
        {
            Head("Enemies");
            Switch("Weak", "One hit breaks a guard, then one combo ends it", () => weak, on => weak = on);
            Switch(
                "Peaceful",
                "Nobody strikes. Traps and shields still hurt",
                () => quiet,
                on =>
                {
                    quiet = on;
                    if (!on)
                        Rouse();
                }
            );
        }

        static void Weaken(Fight f)
        {
            foreach (var e in f.Alive)
            {
                double floor = e.Kind == FoeKind.King && f.Stage < 2 ? e.MaxHp * (2 - f.Stage) / 3 + 0.5 : 1;
                e.Hp = Math.Min(e.Hp, floor);
                e.Guard = Math.Min(e.Guard, 0.01);
            }
        }

        void Quieten()
        {
            Tuning.Lively = false; // the crowd only stands there. After() wakes it, so the next hall is still built with a crowd in it
            for (int n = Run.First; n < Run.Items.Count; n++)
            {
                var i = Run.Items[n];
                if (i.D - Run.D > 60)
                    break;
                // he aims and aims
                if (i is Lancer l && l.Charge > 0)
                {
                    l.Charge = 1;
                    l.Aimed = -1;
                }
                if (!(i is Grunt g))
                    continue;
                if (g.Beaten > 0)
                    g.Done = true;
                g.Mood = Mood.None;
                g.Coming = false;
            }
            var f = Run.Fight;
            if (f == null)
                return;
            f.Attack = null;
            f.Far = false;
            f.Wait = Math.Max(f.Wait, 1);
            // or hits on his guard would provoke him
            foreach (var e in f.Alive)
            {
                e.Heat = 0;
                e.Patience = 99;
                calmed.Add(e);
            }
        }

        void Rouse()
        {
            foreach (var e in calmed)
                e.Patience = e.Kind >= FoeKind.Brute ? 3 : 5;
            calmed.Clear();
        }
    }
}
#endif
