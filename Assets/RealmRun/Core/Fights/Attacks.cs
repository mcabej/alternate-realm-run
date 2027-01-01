using System;
using System.Collections.Generic;
using System.Linq;
using static RealmRun.FightTuning;

namespace RealmRun
{
    /// <summary>Which blows they throw at you, and how quick.</summary>
    sealed class Attacks
    {
        // Whoever cuts in from the side: always one blow, and you can always parry it
        static readonly Move fromTheSide = new Move((BlowKind.Cut, 1.15));
        static readonly Move[] ripostes = { new Move((BlowKind.Cut, 0.62)), new Move((BlowKind.Cut, 0.62), (BlowKind.Cut, 0.5)) };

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
            var move = e == fight.Front ? e.Next(gate, chance) : fromTheSide;
            var blows = Blows(e, move, quick);
            if (!e.Alone)
                Join(e, blows);
            if (!e.Presses)
                e.Heat = 0;
            Throw(e, blows, move);
        }

        /// <summary>He swings back.</summary>
        public void Retort(Foe e)
        {
            e.Patience = 3 + Math.Floor(chance.Next() * 3);
            Start(e, 0.8);
        }

        /// <summary>He knocks your blade aside and cuts straight back.</summary>
        public void Clash(Foe e)
        {
            if (fight.Attack != null)
                e.CutShort();
            e.Heat = 0;
            e.Patience = 2 + Math.Floor(chance.Next() * 2);
            moment.OtherSide();
            moment.FreezeAtLeast(0.05);
            var move = chance.Pick(ripostes);
            Throw(e, Blows(e, move), move);
            moment.Add(
                new GameEvent
                {
                    Kind = EventKind.Clash,
                    X = e.X,
                    Z = e.Z,
                    Foe = e,
                }
            );
        }

        double Vary() => 1 + (chance.Next() - 0.35) * gate.Twist;

        List<Blow> Blows(Foe e, Move move, double quick = 1)
        {
            var blows = new List<Blow>();
            for (int i = 0; i < move.Blows.Count; i++)
                blows.Add(
                    new Blow
                    {
                        Kind = move.Blows[i].Kind,
                        Foe = e,
                        Far = move.Far,
                        After = move.Blows[i].After * (move.Far ? Math.Max(0.8, pace) : pace) * (i > 0 ? 1 : quick) * Vary(),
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

        void Throw(Foe e, List<Blow> blows, Move move)
        {
            for (int i = 0; i < blows.Count; i++)
                blows[i].After = Math.Max(Least(blows[i], i > 0 ? blows[i - 1] : null), blows[i].After);
            fight.Attack = new Attack
            {
                Foe = e,
                Aim = you.X,
                Blows = blows,
                Far = move.Far,
                Flurry = move.Flurry ? blows.Count : 0,
            };
            moment.Add(
                new GameEvent
                {
                    Kind = EventKind.Wind,
                    Foe = e,
                    Flag = e != fight.Front,
                    Far = move.Far,
                    IsFlurry = move.Flurry,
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
