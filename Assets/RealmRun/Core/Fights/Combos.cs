using System;
using System.Linq;
using static RealmRun.FightTuning;

namespace RealmRun
{
    /// <summary>Your flicks once his guard is broken.</summary>
    public sealed class Combos
    {
        readonly Fight fight;
        readonly GateTuning gate;
        readonly Gear gear;
        readonly Reflexes reflexes;
        readonly Damage damage;
        readonly Tally tally;
        readonly Health health;
        readonly Moment moment;
        bool drained; // a life has been won back with Drain

        internal Combos(
            Fight fight,
            GateTuning gate,
            Gear gear,
            Reflexes reflexes,
            Damage damage,
            Tally tally,
            Health health,
            Moment moment
        )
        {
            this.fight = fight;
            this.gate = gate;
            this.gear = gear;
            this.reflexes = reflexes;
            this.damage = damage;
            this.tally = tally;
            this.health = health;
            this.moment = moment;
        }

        public static string SwapSides(string keys) => keys.Replace('l', '*').Replace('r', 'l').Replace('*', 'r');

        /// <summary>Whether these flicks could still turn into this combo.</summary>
        public static bool Fits(ComboKind k, string keys)
        {
            string all = FightTuning.Of(k).Keys;
            return all.StartsWith(keys, StringComparison.Ordinal) || SwapSides(all).StartsWith(keys, StringComparison.Ordinal);
        }

        /// <summary>A flick: l, r, u or d.</summary>
        internal void Flick(char way)
        {
            var c = fight.Combo;
            if (c == null)
                return;
            if (c.Keys != "")
            {
                if (c.Time < 0.09)
                    return;
                if (Math.Abs(c.Time - BeatTime) > reflexes.Beat)
                    c.Sharp = false;
            }
            c.Keys += way;
            c.Time = 0;
            c.Left = 1.15;
            c.Foe.Flinch = 0.14;
            moment.SwingSide = way == 'r' ? 1 : -1;
            fight.Lunge = new Lunge { Foe = c.Foe, Length = 0.3 };
            moment.Freeze = 0.04;
            moment.Add(
                new GameEvent
                {
                    Kind = EventKind.Slash,
                    X = c.Foe.X,
                    Z = c.Foe.Z,
                    Flag = c.Sharp,
                    Way = way,
                }
            );
            var fits = gear.Hunter.Moves.Where(k => Fits(k, c.Keys)).ToList();
            var done = fits.Where(k => FightTuning.Of(k).Keys.Length == c.Keys.Length).ToList();
            if (done.Count > 0)
                Finish(done[0]);
            else if (fits.Count == 0)
                Finish(null);
        }

        internal void Step(double dt)
        {
            var c = fight.Combo;
            c.Time += dt;
            if ((c.Left -= dt) > 0)
                return;
            if (c.Keys != "")
            {
                Finish(null);
                return;
            }
            c.Foe.Guard = c.Foe.MaxGuard * 0.5;
            fight.Combo = null;
            fight.Wait = 0.5;
            moment.Say(EventKind.Missed);
        }

        // kind: null for flicks that came to nothing
        void Finish(ComboKind? kind)
        {
            var e = fight.Combo.Foe;
            bool sharp = kind != null && fight.Combo.Sharp;
            double hit = 1;
            if (kind != null)
            {
                var t = FightTuning.Of(kind.Value);
                hit = sharp ? t.Sharp : t.Damage;
                tally.AddCombo();
            }
            hit *= (gear.Has(Power.Heavy) ? 1.5 : 1) * gear.Hunter.Might;
            fight.Combo = null;
            fight.Wait = 0.75;
            moment.Freeze = kind != null ? 0.13 : 0.05;
            moment.Add(
                new GameEvent
                {
                    Kind = EventKind.Combo,
                    Combo = kind,
                    Flag = sharp,
                    X = e.X,
                    Z = e.Z,
                }
            );
            var others = fight.Alive.Where(o => o != e).ToList();
            if (kind == ComboKind.Sweep)
                foreach (var o in others)
                    Sweep(o, sharp);
            Hit(e, hit, kind, sharp);
            if (kind == ComboKind.Drain && sharp && !drained)
                drained = health.Heal();
            if (kind == ComboKind.Shove)
                ShoveInto(others.Where(o => !o.Dead).OrderBy(o => Math.Abs(o.X - e.X)).FirstOrDefault());
        }

        void Hit(Foe e, double hit, ComboKind? kind, bool sharp)
        {
            double floor = e.Kind == FoeKind.King && fight.Stage < 2 ? e.MaxHp * (2 - fight.Stage) / 3 : 0; // no stage of the king can be skipped
            e.Hp = Math.Max(floor, e.Hp - hit);
            if (e.Hp <= 0)
            {
                damage.Kill(e);
                if (sharp && !gate.NoHeal)
                    health.Heal();
                return;
            }
            e.Guard = e.MaxGuard * GuardLeft(kind, sharp);
            if (floor > 0 && e.Hp <= floor)
            {
                fight.Stage++;
                fight.KingStep = 0;
                moment.Add(new GameEvent { Kind = EventKind.Stage, Number = fight.Stage });
            }
            if (!e.Big)
            {
                e.Heat = 0;
                return;
            }
            // thrown back, then straight at you again
            e.Thrown = 0.3;
            fight.Wait = 0.12;
        }

        static double GuardLeft(ComboKind? kind, bool sharp) =>
            kind == null ? 0.6
            : kind != ComboKind.Sunder ? 1
            : sharp ? 0.35
            : 0.55;

        void Sweep(Foe o, bool sharp)
        {
            o.Flinch = 0.2;
            if (o.Kind == FoeKind.Goon)
            {
                damage.Kill(o);
                return;
            }
            o.Rest = 2;
            o.Guard = Math.Max(1, o.Guard - (sharp ? 7 : 4));
        }

        void ShoveInto(Foe next)
        {
            if (next == null)
                return;
            if (next.Kind == FoeKind.Goon)
                damage.Kill(next);
            else
                damage.Break(next);
        }
    }
}
