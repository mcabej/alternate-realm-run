using System;
using System.Linq;
using static RealmRun.FightTuning;

namespace RealmRun
{
    /// <summary>Your taps: a parry if a blow is about to land, otherwise a strike.</summary>
    sealed class Swordplay
    {
        const double Never = 9;

        readonly Fight fight;
        readonly Runner you;
        readonly Gear gear;
        readonly Reflexes reflexes;
        readonly Attacks attacks;
        readonly Damage damage;
        readonly Tally tally;
        readonly Moment moment;
        double tapLock,
            commit,
            wantParry,
            quiet,
            late;

        public Swordplay(Fight fight, Runner you, Gear gear, Reflexes reflexes, Attacks attacks, Damage damage, Tally tally, Moment moment)
        {
            this.fight = fight;
            this.you = you;
            this.gear = gear;
            this.reflexes = reflexes;
            this.attacks = attacks;
            this.damage = damage;
            this.tally = tally;
            this.moment = moment;
        }

        public void Pass(double dt)
        {
            tapLock = Math.Max(0, tapLock - dt);
            commit = Math.Max(0, commit - dt);
            quiet = Math.Max(0, quiet - dt);
            late = Math.Max(0, late - dt);
            wantParry = Math.Max(0, wantParry - dt);
        }

        public void Tap()
        {
            // quiet: a second tap right after a parry is a nervous thumb, not a choice
            if (fight.Done != 0 || fight.Combo != null || quiet > 0)
                return;
            double left = Coming();
            if (left < Never && InTime())
            {
                if (commit > 0)
                    wantParry = 0.2;
                else
                    Parry(Math.Abs(left) < reflexes.Perfect);
                return;
            }
            if (late > 0)
            {
                late = 0;
                moment.Say(EventKind.Late);
                return;
            }
            var e = fight.Target();
            bool press = fight.CanPress(e);
            if (left < Spoil)
            {
                fight.Attack.Early++;
                moment.Say(EventKind.Early);
            }
            if (tapLock > 0 || !you.Grounded || e == null || e.Z > 5)
                return;
            Strike(e, press);
        }

        /// <summary>You tapped in time but your last swing was still going. Now it is done.</summary>
        public void ParryIfWanted()
        {
            if (wantParry > 0 && commit <= 0 && InTime())
                Parry(false);
        }

        /// <summary>A blow got through. A tap right after it was meant to parry.</summary>
        public void Hurt(BlowKind blow) => late = blow == BlowKind.Cut ? 0.16 : 0;

        // Seconds until a blow you could parry
        double Coming()
        {
            var a = fight.Attack;
            return a != null && a.Now.Kind == BlowKind.Cut && !a.Parried && (a.Now.Far || Math.Abs(you.X - a.Aim) < 1.15) ? a.Left : Never;
        }

        bool InTime() =>
            Coming() <= reflexes.Parry * (fight.Attack != null && fight.Attack.Early > 0 ? 0.45 : 1)
            && fight.Attack != null
            && fight.Attack.Early < 2;

        void Strike(Foe e, bool press)
        {
            var w = gear.Hand;
            tapLock = w.Beat;
            commit = w.Commit;
            you.StandUp();
            moment.OtherSide();
            fight.Lunge = new Lunge { Foe = e, Length = w.Beat };
            e.Flinch = 0.12;
            moment.Add(
                new GameEvent
                {
                    Kind = EventKind.Hit,
                    X = e.X,
                    Z = e.Z,
                    Flag = e.Open > 0,
                    Pressed = press && e.Open <= 0,
                }
            );
            moment.FreezeAtLeast(e.Open > 0 ? 0.035 : 0.02);
            if (e.Kind == FoeKind.Goon)
            {
                StrikeGoon(e);
                return;
            }
            if (!e.Big || e.Open <= 0)
                e.Heat += w.Hit;
            e.Rest = 2;
            damage.Wear(e, w.Hit * Share(e, w, press) * (gear.Has(Power.Smash) ? 1.5 : 1));
            if (e.Dead || fight.Combo != null || e.Open > 0 || e.Heat < e.Patience)
                return;
            if (e.Big && (fight.Attack == null || press && fight.Attack.Index == 0))
                attacks.Clash(e);
            if (!e.Big && fight.Attack == null)
                attacks.Retort(e);
        }

        static double Share(Foe e, WeaponTuning w, bool press) =>
            e.Open > 0
                ? e.OpenByDodge
                    ? w.Dodged
                    : w.Parried
                : press
                    ? Pressed
                    : w.Guarded;

        void StrikeGoon(Foe e)
        {
            e.Hp -= 1;
            if (fight.Attack != null && fight.Attack.Foe == e)
            {
                fight.Attack = null;
                fight.Wait = 0.45;
            }
            if (e.Hp <= 0)
                damage.Kill(e);
        }

        void Parry(bool perfect)
        {
            var a = fight.Attack;
            var e = a.Foe;
            a.Parried = true;
            tapLock = commit = wantParry = 0;
            quiet = 0.16;
            fight.Lunge = null;
            moment.OtherSide();
            e.Recoil = 0.34;
            e.Rest = 2.4;
            moment.Freeze = perfect ? 0.13 : 0.07;
            tally.AddChain();
            moment.Add(
                new GameEvent
                {
                    Kind = EventKind.Parry,
                    X = e.X,
                    Z = e.Z,
                    Flag = perfect,
                    Far = a.Now.Far,
                }
            );
            tally.AddBlow(true);
            if (a.Flurry > 0 && ++a.Caught >= a.Flurry)
            {
                moment.Say(EventKind.Flurry);
                damage.Break(e);
                return;
            }
            // his own wave goes back at him. It cannot break him while he is out of reach
            if (a.Now.Far)
            {
                e.Guard = Math.Max(1, e.Guard - (perfect ? 5 : 3));
                return;
            }
            // a perfect one stops the rest of his attack
            if (perfect && a.Flurry == 0)
                a.Blows = a.Blows.Where((b, i) => i <= a.Index || b.Foe != e).ToList();
            // a parried goon is finished
            if (e.Kind == FoeKind.Goon)
            {
                damage.Kill(e);
                return;
            }
            e.Open = perfect ? OpenPerfect : OpenGood;
            e.OpenByDodge = false;
            damage.Wear(e, perfect ? 5 : 3);
        }
    }
}
