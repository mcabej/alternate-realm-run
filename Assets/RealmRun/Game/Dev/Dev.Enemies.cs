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
                e.Hp = Math.Min(e.Hp, e.Floor > 0 ? e.Floor + 0.5 : 1);
                e.Guard = Math.Min(e.Guard, 0.01);
            }
        }

        void Quieten()
        {
            Run.Course.Asleep = true;
            for (int n = Run.Course.First; n < Run.Course.Items.Count; n++)
            {
                var i = Run.Course.Items[n];
                if (i.D - Run.You.D > 60)
                    break;
                (i as Mob)?.Calm();
            }
            var f = Run.Fight;
            if (f == null)
                return;
            f.Attack = null;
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
                e.Patience = e.Temper;
            calmed.Clear();
            if (Run != null)
                Run.Course.Asleep = false;
        }
    }
}
#endif
