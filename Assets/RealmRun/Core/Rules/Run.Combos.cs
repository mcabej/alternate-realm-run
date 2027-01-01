using System;
using System.Linq;
using static RealmRun.FightTuning;

namespace RealmRun
{
    /// <summary>Your flicks once his guard is broken.</summary>
    public sealed partial class Run
    {
        // ---------- Combos ----------
        public static string SwapSides(string keys) => keys.Replace('l', '*').Replace('r', 'l').Replace('*', 'r');

        /// <summary>Whether these flicks could still turn into this combo.</summary>
        public static bool Fits(ComboKind k, string keys)
        {
            string all = FightTuning.Of(k).Keys;
            return all.StartsWith(keys, StringComparison.Ordinal) || SwapSides(all).StartsWith(keys, StringComparison.Ordinal);
        }

        /// <summary>A flick of a combo: l, r, u or d.</summary>
        public void Flick(char way)
        {
            var c = Fight?.Combo;
            if (c == null || Mode != Mode.Fight)
                return;
            if (c.Keys != "")
            {
                if (c.Time < 0.09)
                    return;
                if (Math.Abs(c.Time - BeatTime) > Gate.Beat * Gear.Hunter.Eye)
                    c.Sharp = false;
            }
            bool onBeat = c.Sharp;
            c.Keys += way;
            c.Time = 0;
            c.Left = 1.15;
            c.Foe.Flinch = 0.14;
            SwingSide = way == 'r' ? 1 : -1;
            Lunge = new Lunge { Foe = c.Foe, Length = 0.3 };
            Freeze = 0.04;
            Events.Add(
                new GameEvent
                {
                    Kind = EventKind.Slash,
                    X = c.Foe.X,
                    Z = c.Foe.Z,
                    Flag = onBeat,
                    Way = way,
                }
            );
            bool any = false;
            foreach (var k in Gear.Hunter.Moves)
                if (Fits(k, c.Keys))
                {
                    any = true;
                    if (FightTuning.Of(k).Keys.Length == c.Keys.Length)
                    {
                        FinishCombo(k);
                        return;
                    }
                }
            if (!any)
                FinishCombo(null);
        }

        void FinishCombo(ComboKind? kind)
        {
            var f = Fight;
            var c = f.Combo;
            var e = c.Foe;
            bool sharp = kind != null && c.Sharp;
            double more = Gear.Has(Power.Heavy) ? 1.5 : 1,
                damage = 1;
            if (kind != null)
            {
                var t = FightTuning.Of(kind.Value);
                damage = sharp ? t.Sharp : t.Damage;
                Combos++;
            }
            damage *= more * Gear.Hunter.Might;
            f.Combo = null;
            f.Wait = 0.75;
            Freeze = kind != null ? 0.13 : 0.05;
            Events.Add(
                new GameEvent
                {
                    Kind = EventKind.Combo,
                    Combo = kind,
                    Flag = sharp,
                    X = e.X,
                    Z = e.Z,
                }
            );
            var others = f.Alive.Where(o => o != e).ToList();
            if (kind == ComboKind.Sweep)
                foreach (var o in others)
                {
                    o.Flinch = 0.2;
                    if (o.Kind == FoeKind.Goon)
                        Kill(o);
                    else
                    {
                        o.Rest = 2;
                        o.Guard = Math.Max(1, o.Guard - (sharp ? 7 : 4));
                    }
                }
            double floor = e.Kind == FoeKind.King && f.Stage < 2 ? e.MaxHp * (2 - f.Stage) / 3 : 0; // no stage of the king can be skipped
            e.Hp = Math.Max(floor, e.Hp - damage);
            if (e.Hp <= 0)
            {
                Kill(e);
                if (sharp && !Gate.NoHeal && Lives < MaxLives)
                {
                    Lives++;
                    Say(EventKind.Life);
                }
            }
            else
            {
                e.Guard =
                    e.MaxGuard
                    * (
                        kind == null ? 0.6
                        : kind == ComboKind.Sunder
                            ? sharp ? 0.35
                                : 0.55
                        : 1
                    );
                if (!Big(e))
                    e.Heat = 0;
                if (floor > 0 && e.Hp <= floor)
                {
                    f.Stage++;
                    f.KingStep = 0;
                    Events.Add(new GameEvent { Kind = EventKind.Stage, Number = f.Stage });
                }
                if (Big(e))
                    ThrowBack(e);
            }
            if (kind == ComboKind.Drain && sharp && !f.Drained && Lives < MaxLives)
            {
                f.Drained = true;
                Lives++;
                Say(EventKind.Life);
            }
            if (kind != ComboKind.Shove)
                return;
            var next = others.Where(o => !o.Dead).OrderBy(o => Math.Abs(o.X - e.X)).FirstOrDefault();
            if (next != null)
            {
                if (next.Kind == FoeKind.Goon)
                    Kill(next);
                else
                    BreakGuard(next);
            }
        }
    }
}
