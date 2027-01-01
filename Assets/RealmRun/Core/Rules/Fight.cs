using System;
using System.Collections.Generic;
using System.Linq;
using static RealmRun.FightTuning;

namespace RealmRun
{
    public sealed class Foe
    {
        public readonly FoeKind Kind;
        public double X,
            Y,
            Z; // across the hall, off the floor, and how far in front of you
        public readonly double HomeX; // where he stood at the start, which keeps their swaying out of step
        public double Hp,
            Guard;
        public readonly double MaxHp,
            MaxGuard;
        public double Side; // which side he waits on. 0 for the one in front
        public double Rest; // seconds until his guard starts to come back

        // seconds he is still open, and whether a dodge or a parry did it
        public double Open;
        public bool OpenByDodge;
        public double Recoil,
            Flinch,
            Thrown; // Thrown: seconds left of being thrown back by a combo
        public double Heat,
            Patience = 5; // hits on a closed guard add heat. At this much he swings back at once
        public bool Dead;

        public Foe(FoeKind kind, double x, double z, double tough = 1, double more = 1)
        {
            var t = FightTuning.Of(kind);
            Kind = kind;
            X = HomeX = x;
            Z = z;
            Hp = MaxHp = t.Hp * more;
            Guard = MaxGuard = t.Guard * tough;
            Side = Math.Sign(x);
            if (kind >= FoeKind.Brute)
                Patience = 3;
        }
    }

    // Beaten: you were out of its way as it landed
    public sealed class Blow
    {
        public BlowKind Kind;
        public Foe Foe;
        public bool Far,
            Beaten;
        public double After;
    }

    public sealed class Attack
    {
        // the blow on its way
        public Foe Foe;
        public List<Blow> Blows;
        public int Index;
        public double Time; // seconds since the last one landed
        public double Aim; // where across the hall it will land
        public int Early; // taps that came too soon
        public bool Parried;
        public int Flurry,
            Caught; // cuts in the king's flurry, and how many you have parried
        public Blow Now => Blows[Index];
        public double Left => Now.After - Time;
    }

    // Sharp: every flick on the beat so far
    public sealed class Combo
    {
        public Foe Foe;
        public string Keys = "";
        public double Time,
            Left = BrokenTime;
        public bool Sharp = true;
    }

    public sealed class Lunge
    {
        public Foe Foe;
        public double Time,
            Length;
    }

    public sealed class Fight
    {
        // the one who has stepped up to you
        public List<Foe> Foes;
        public Foe Front;
        public bool Boss;
        public Queue<FoeKind> More;
        public double FirstStrike;
        public Attack Attack;
        public Combo Combo;
        public double Time,
            Wait = 1.1,
            Done; // Wait: seconds to the next attack. Done: seconds left once the last one falls
        public int Stage; // the king's, from 0
        public bool Far; // the king is away down the hall

        // Drained: a life has been won back with Drain
        internal int Turn,
            KingStep;
        internal double Push;
        internal bool Drained;
        public IEnumerable<Foe> Alive => Foes.Where(e => !e.Dead);
    }
}
