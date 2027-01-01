using System;
using System.Collections.Generic;
using System.Linq;
using static RealmRun.FightTuning;

namespace RealmRun
{
    /// <summary>Which blows they throw at you, and how quick.</summary>
    sealed class Attacks
    {
        readonly Fight fight;
        readonly GateTuning gate;
        readonly double pace;
        readonly Runner you;
        readonly Moment moment;
        readonly Chance chance;

        /// <summary>again: times you have gone past the last gate.</summary>
        public Attacks(Fight fight, GateTuning gate, int again, Runner you, Moment moment, Chance chance)
        {
            this.fight = fight;
            this.gate = gate;
            pace = gate.Pace * (1 - Math.Min(0.2, again * 0.05));
            this.you = you;
            this.moment = moment;
            this.chance = chance;
        }

        /// <summary>His next attack.</summary>
        public void Start(Foe e, double quick = 1)
        {
            if (e.Kind == FoeKind.King)
            {
                var list = FightTuning.King[fight.Stage];
                var plan = list[fight.KingStep++ % list.Length];
                Throw(e, Blows(e, plan.Blows, quick, plan.Far), plan.Far, plan.Flurry);
                return;
            }
            bool front = e == fight.Front;
            var moves = !front ? FromTheSide : chance.Pick(gate.Level < 1.5 && e.Kind == FoeKind.Blade ? EasyBlade : MovesOf(e.Kind));
            var blows = Blows(e, moves, quick);
            Join(e, blows);
            Throw(e, blows);
        }

        /// <summary>You hit his guard once too often, and he swings back.</summary>
        public void Retort(Foe e)
        {
            e.Patience = 3 + Math.Floor(chance.Next() * 3);
            Start(e, 0.8);
        }

        /// <summary>You hit a big one's guard once too often: he knocks your blade aside and cuts straight back.</summary>
        public void Clash(Foe e)
        {
            // he cuts his own move short, and does it again next
            if (fight.Attack != null && e.Kind == FoeKind.King)
                fight.KingStep = Math.Max(0, fight.KingStep - 1);
            e.Heat = 0;
            e.Patience = 2 + Math.Floor(chance.Next() * 2);
            moment.OtherSide();
            moment.FreezeAtLeast(0.05);
            Throw(e, Blows(e, chance.Pick(Ripostes)));
            moment.Add(
                new GameEvent
                {
                    Kind = EventKind.Clash,
                    X = e.X,
                    Z = e.Z,
                    Foe = e.Kind,
                }
            );
        }

        double Vary() => 1 + (chance.Next() - 0.35) * gate.Twist;

        List<Blow> Blows(Foe e, BlowPlan[] moves, double quick = 1, bool far = false)
        {
            var blows = new List<Blow>();
            for (int i = 0; i < moves.Length; i++)
                blows.Add(
                    new Blow
                    {
                        Kind = moves[i].Kind,
                        Foe = e,
                        Far = far,
                        After = moves[i].After * (far ? Math.Max(0.8, pace) : pace) * (i > 0 ? 1 : quick) * Vary(),
                    }
                );
            return blows;
        }

        // Sometimes others follow straight on
        void Join(Foe e, List<Blow> blows)
        {
            for (double joint = gate.Joint; joint > 0 || joint == gate.Joint; joint--)
                if (chance.Next() < joint)
                {
                    var mates = fight.Alive.Where(o => o != e && o.Z < 5.8).ToList();
                    if (mates.Count == 0)
                        chance.Next();
                    else
                    {
                        var mate = chance.Pick(mates);
                        blows.Add(
                            new Blow
                            {
                                Kind = BlowKind.Cut,
                                Foe = mate,
                                After = Math.Max(0.5, 0.95 * pace * Vary()),
                            }
                        );
                    }
                }
        }

        void Throw(Foe e, List<Blow> blows, bool far = false, bool flurry = false)
        {
            for (int i = 0; i < blows.Count; i++)
                blows[i].After = Math.Max(Least(blows[i], i > 0 ? blows[i - 1] : null), blows[i].After);
            fight.Far = far;
            fight.Attack = new Attack
            {
                Foe = e,
                Aim = you.X,
                Blows = blows,
                Flurry = flurry ? blows.Count : 0,
            };
            if (!e.Big)
                e.Heat = 0;
            moment.Add(
                new GameEvent
                {
                    Kind = EventKind.Wind,
                    Foe = e.Kind,
                    Flag = e != fight.Front,
                    Far = far,
                    IsFlurry = flurry,
                }
            );
        }

        // Never too quick to read. Two jumps in a row need time to land
        double Least(Blow b, Blow before)
        {
            double least = gate.Lead + 0.04;
            if (b.Far && before == null)
                least = Math.Max(least, WaveTime + 0.45);
            if (b.Far && b.Kind == BlowKind.Slam)
                least = Math.Max(least, LeapTime + 0.45);
            if (before != null && b.Kind == BlowKind.Low && before.Kind == BlowKind.Low)
                least = Math.Max(least, 0.76);
            return least;
        }
    }
}
