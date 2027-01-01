using System;
using static RealmRun.FightTuning;
using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>When they attack, who does, and what happens as each blow lands.</summary>
    sealed class Assault
    {
        readonly Fight fight;
        readonly GateTuning gate;
        readonly Runner you;
        readonly Attacks attacks;
        readonly Swordplay swordplay;
        readonly Tally tally;
        readonly Health health;
        readonly Moment moment;
        readonly Chance chance;
        int turn;
        double push;

        public Assault(
            Fight fight,
            GateTuning gate,
            Runner you,
            Attacks attacks,
            Swordplay swordplay,
            Tally tally,
            Health health,
            Moment moment,
            Chance chance
        )
        {
            this.fight = fight;
            this.gate = gate;
            this.you = you;
            this.attacks = attacks;
            this.swordplay = swordplay;
            this.tally = tally;
            this.health = health;
            this.moment = moment;
            this.chance = chance;
        }

        public void Step(double dt)
        {
            if (fight.Attack == null)
                Wait(dt);
            else
                Come(fight.Attack, dt);
        }

        void Wait(double dt)
        {
            CallOut(dt);
            if ((fight.Wait -= dt) > 0)
                return;
            var near = fight.Waiting;
            int often = gate.Level < 2 ? 3 : 2;
            turn++;
            if (fight.Front.Z > 4.4 && near.Count == 0)
                return;
            attacks.Start(near.Count > 0 && (turn % often == 0 || fight.Front.Z > 4.4) ? chance.Pick(near) : fight.Front);
        }

        // Push against an edge to call out whoever is waiting there
        void CallOut(double dt)
        {
            push = Math.Abs(you.TargetX) > 2.9 ? push + dt : 0;
            if (push <= 0.15)
                return;
            var e = fight.Waiting.Find(o => o.Side == Math.Sign(you.TargetX));
            if (e == null)
                return;
            fight.StepUp(e);
            push = -1;
        }

        void Come(Attack a, double dt)
        {
            a.Time += dt;
            var b = a.Now;
            // he follows you until he commits
            if (a.Left > (b.Kind == BlowKind.Slam ? 0.5 : 0.16))
                a.Aim += Clamp(you.X - a.Aim, -8.5 * dt, 8.5 * dt);
            swordplay.ParryIfWanted();
            if (fight.Attack != a)
                return;
            if (a.Left < 0.03 && Beats(a, b))
                b.Beaten = true;
            if (a.Left > -LateBy)
                return;
            if (b.Beaten)
                Dodged(a, b);
            else if (health.Hurt(b.Kind))
            {
                tally.AddBlow(false);
                swordplay.Hurt(b.Kind);
                if (health.Dead)
                    return;
            }
            Next(a, b);
        }

        bool Beats(Attack a, Blow b)
        {
            bool inLine = b.Far && b.Kind == BlowKind.Cut || Math.Abs(you.X - a.Aim) < (b.Kind == BlowKind.Slam ? 0.95 : 1.15);
            return b.Kind == BlowKind.Cut ? a.Parried || !inLine
                : b.Kind == BlowKind.Low ? you.Y > 0.35
                : b.Kind == BlowKind.High ? you.SlideLeft > 0
                : !inLine;
        }

        void Dodged(Attack a, Blow b)
        {
            if (a.Parried)
                return;
            bool wave = b.Far && b.Kind != BlowKind.Slam;
            tally.AddBlow(true);
            moment.Add(
                new GameEvent
                {
                    Kind = EventKind.Dodge,
                    Blow = b.Kind,
                    Flag = !wave,
                }
            );
            if (b.Kind == BlowKind.Cut)
                return;
            a.Foe.Open = wave ? 0 : OpenDodge * (b.Far ? 1.6 : 1);
            a.Foe.OpenByDodge = true;
            a.Foe.Rest = 1.5;
        }

        void Next(Attack a, Blow b)
        {
            a.Index++;
            a.Time -= b.After;
            a.Early = 0;
            a.Parried = false;
            while (a.Index < a.Blows.Count && a.Now.Foe.Dead)
                a.Index++;
            moment.Add(
                new GameEvent
                {
                    Kind = EventKind.Swing,
                    Blow = b.Kind,
                    Flag = b.Far && b.Kind == BlowKind.Slam,
                }
            );
            if (a.Index < a.Blows.Count)
            {
                a.Foe = a.Now.Foe;
                return;
            }
            fight.Attack = null;
            fight.Far = false;
            foreach (var e in fight.Foes)
                e.Y = 0;
            fight.Wait = Rest(b.Beaten);
        }

        double Rest(bool beaten)
        {
            if (fight.Front != null && fight.Front.Big) // the wind-up of his next one comes on top
                return beaten ? chance.Between(0.2, 0.35) : chance.Between(0.05, 0.25);
            return Math.Max(chance.Between(0.3, 0.8) * gate.Rest, beaten ? 0.5 * gate.Rest + 0.3 : 0);
        }
    }
}
