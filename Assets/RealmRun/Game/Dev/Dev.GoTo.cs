#if UNITY_EDITOR || REALMRUN_STAGING
namespace RealmRun
{
    // Straight to a fight
    sealed partial class Dev
    {
        void GoToPart()
        {
            Head("Go to");
            var gates = Row(50);
            for (int i = 0; i < Tuning.Gates.Length; i++)
            {
                int n = i;
                var c = Ui.Choice(
                    "Gate " + Tuning.Gates[i].Name,
                    gates,
                    Tuning.Gates[i].Name,
                    26,
                    GateRoom.ColorOf(i),
                    null,
                    () =>
                    {
                        gate = n;
                        Show();
                    }
                );
                rows.Add(() => c.Mark(n == gate));
            }
            var realms = Row(50);
            foreach (var realm in Realms.All)
            {
                var c = Ui.Choice(
                    "Realm " + realm.GetType().Name,
                    realms,
                    realm.GetType().Name,
                    20,
                    Ui.Gold,
                    null,
                    () =>
                    {
                        session.OnlyRealm = session.OnlyRealm == realm ? null : realm;
                        Show();
                    }
                );
                rows.Add(() => c.Mark(session.OnlyRealm == realm));
            }
            var first = Row(50);
            Chip(first, "The start", () => Go(-1));
            Chip(first, "Traps", GoToTraps);
            Chip(first, "Fight 1", () => Go(0));
            Chip(first, "Fight 2", () => Go(1));
            var king = Row(50);
            Chip(king, "King", () => Go(2));
            Chip(king, "King stage 2", () => Go(2, 1));
            Chip(king, "King stage 3", () => Go(2, 2));
        }

        void GoToTraps()
        {
            var was = session.OnlyRealm;
            session.OnlyRealm = new TrapHall();
            Go(-1);
            session.OnlyRealm = was;
        }

        // stop: 0 and 1 for the fights on the way, 2 for the king, less for the start
        void Go(int stop, int stage = 0)
        {
            Save.Gate = gate;
            session.StartRun();
            kingStage = stage;
            frozen = bare = false;
            Close();
            if (stop < 0)
                return;
            var at = Run.Course.Items.FindAll(i => i is Arena)[stop];
            Run.You.D = at.D - 12;
            // there is nothing in the last stretch before a fight
            foreach (var i in Run.Course.Items)
                if (i.D < at.D)
                    i.Done = true;
        }

        void ToStage(Foe boss, int stage)
        {
            if (stage >= boss.Stages)
                return;
            boss.Stage = stage;
            boss.Hp = boss.MaxHp * (boss.Stages - stage) / boss.Stages;
            Run.Moment.Events.Add(new GameEvent { Kind = EventKind.Stage, Foe = boss });
        }
    }
}
#endif
