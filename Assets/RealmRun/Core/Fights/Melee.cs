using System.Linq;

namespace RealmRun
{
    /// <summary>One fight from the first strike to the last one down. It puts the parts together and says whose turn it is.</summary>
    sealed class Melee
    {
        public readonly Fight Fight;
        readonly Swordplay swordplay;
        readonly Combos combos;
        readonly Assault assault;
        readonly Runner you;

        public bool Over { get; private set; }

        public Melee(
            Fight fight,
            GateTuning gate,
            double pace,
            Runner you,
            Gear gear,
            Reflexes reflexes,
            Tally tally,
            Health health,
            Moment moment,
            Chance chance
        )
        {
            Fight = fight;
            var damage = new Damage(fight, gate, you, gear, tally, moment);
            var attacks = new Attacks(fight, gate, pace, you, moment, chance);
            swordplay = new Swordplay(fight, you, gear, reflexes, attacks, damage, tally, moment);
            combos = new Combos(fight, gate, gear, reflexes, damage, tally, health, moment);
            assault = new Assault(fight, gate, you, attacks, swordplay, tally, health, moment, chance);
            this.you = you;
        }

        public void Tap() => swordplay.Tap();

        public void Flick(char way) => combos.Flick(way);

        public void Step(double dt)
        {
            swordplay.Pass(dt);
            Fight.Pass(dt);
            if (Fight.Done != 0)
                Over = (Fight.Done -= dt) <= 0;
            else if (Fight.Combo != null)
            {
                foreach (var e in Fight.Alive.Where(e => e != Fight.Combo.Foe))
                    e.Step(Fight, you, dt);
                combos.Step(dt);
            }
            else
            {
                foreach (var e in Fight.Alive)
                {
                    e.Step(Fight, you, dt);
                    e.Recover(dt, Fight.IsAway(e));
                }
                assault.Step(dt);
            }
        }
    }
}
