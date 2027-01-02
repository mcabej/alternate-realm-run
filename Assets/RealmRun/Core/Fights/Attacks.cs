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

        /// <summary>pace: scales the seconds between blows.</summary>
        public Attacks(Fight fight, GateTuning gate, double pace, Runner you, Moment moment, Chance chance)
        {
            this.fight = fight;
            this.gate = gate;
            this.pace = pace;
            this.you = you;
            this.moment = moment;
            this.chance = chance;
        }

        /// <summary>His next attack.</summary>
        public void Start(Foe e, double quick = 1)
        {
            var move = e == fight.Front ? e.Next(gate, chance) : e.FromTheSide;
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

        /// <summary>He knocks your blade aside and cuts straight back with one of these.</summary>
        public void Clash(Foe e, IReadOnlyList<Move> ripostes)
        {
            if (fight.Attack?.Foe == e)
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
                    Y = e.Y,
                    Z = e.Z,
                    Foe = e,
                }
            );
        }

        /// <summary>The blow he has on its way, if it is his turn.</summary>
        public BlowKind Coming(Foe e) => fight.Attack?.Foe == e ? fight.Attack.Now.Kind : null;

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
                                Kind = mate.FromTheSide.Blows[0].Kind,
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
                Flurry = move.Flurry ? blows.Count : 0,
            };
            moment.Add(
                new GameEvent
                {
                    Kind = EventKind.Wind,
                    Foe = e,
                    Number = blows.Count,
                    Flag = e != fight.Front,
                    Far = move.Far,
                    IsFlurry = move.Flurry,
                }
            );
        }

        // Never too quick to read, or to answer after the one before
        double Least(Blow b, Blow before)
        {
            double least = gate.Lead + 0.04;
            if (b.Far && before == null)
                least = Math.Max(least, WaveTime + 0.45);
            if (b.Leaps)
                least = Math.Max(least, LeapTime + (before != null && before.Leaps ? Footwork.Between(b.Foe) : 0.45));
            if (before != null)
                least = Math.Max(least, b.Kind.LeastAfter(before.Kind));
            return least;
        }
    }
}
