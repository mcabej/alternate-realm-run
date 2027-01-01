using System;
using System.Linq;
using static RealmRun.FightTuning;

namespace RealmRun
{
    /// <summary>What you do to them: wear a guard down, break it, kill.</summary>
    sealed class Damage
    {
        readonly Fight fight;
        readonly GateTuning gate;
        readonly Runner you;
        readonly Gear gear;
        readonly Tally tally;
        readonly Moment moment;

        public Damage(Fight fight, GateTuning gate, Runner you, Gear gear, Tally tally, Moment moment)
        {
            this.fight = fight;
            this.gate = gate;
            this.you = you;
            this.gear = gear;
            this.tally = tally;
            this.moment = moment;
        }

        public void Wear(Foe e, double n)
        {
            e.Guard -= n * gear.Hunter.Might;
            if (e.Guard <= 0)
                Break(e);
        }

        /// <summary>His guard is gone, and your combo starts.</summary>
        public void Break(Foe e)
        {
            e.Guard = 0;
            fight.StepUp(e);
            fight.Attack = null;
            fight.Far = false;
            fight.Combo = new Combo { Foe = e, Left = e.Big ? BigBrokenTime : BrokenTime };
            you.StandUp();
            moment.Freeze = 0.12;
            fight.Lunge = null;
            moment.Add(
                new GameEvent
                {
                    Kind = EventKind.Break,
                    X = e.X,
                    Z = e.Z,
                }
            );
        }

        /// <summary>The next one steps up, and whoever was still to come joins.</summary>
        public void Kill(Foe e)
        {
            e.Dead = true;
            e.Hp = 0;
            tally.AddChain();
            moment.Add(
                new GameEvent
                {
                    Kind = EventKind.Kill,
                    X = e.X,
                    Z = e.Z,
                    Foe = e.Kind,
                }
            );
            if (fight.Attack != null && fight.Attack.Foe == e)
                fight.Attack = null;
            if (fight.Attack == null)
                fight.Wait = Math.Max(fight.Wait, 0.45 + 0.4 * gate.Rest);
            if (fight.Front == e)
                fight.NextUp();
            if (fight.More.Count > 0)
                Join(fight.More.Dequeue());
            if (!fight.Alive.Any())
            {
                fight.Done = fight.Boss ? 0.7 : 0.75;
                fight.Combo = null;
            }
        }

        void Join(FoeKind kind)
        {
            var e = new Foe(kind, (fight.Alive.Any(o => o.Side == -1) ? 1 : -1) * 2.5, 3, gate.Tough) { Z = 9 };
            e.Guard *= 1 - fight.FirstStrike;
            fight.Foes.Add(e);
            moment.Add(new GameEvent { Kind = EventKind.Join, Foe = e.Kind });
            if (fight.Front == null || fight.Front.Dead)
                fight.StepUp(e);
        }
    }
}
