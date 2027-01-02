using System;
using static RealmRun.FightTuning;

namespace RealmRun
{
    /// <summary>Somebody you stop to fight. What only his kind does is in his own class.</summary>
    public abstract class Foe
    {
        public double X,
            Y,
            Z; // across the hall, off the floor, and how far in front of you
        public readonly double HomeX; // where he stood at the start, which keeps their swaying out of step
        public readonly double Size;
        public readonly double Flies; // how many metres over the floor. 0: he walks
        public double Hp, // what combos take off once he is broken
            Guard; // how much it takes to break him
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
            Patience; // hits on a closed guard add heat. At this much he swings back at once
        public readonly double Temper; // his patience at the start
        public int Stage; // from 0
        public bool Dead;

        protected Foe(double x, double z, double size, double hp, double guard, double temper, double flies = 0)
        {
            X = HomeX = x;
            Y = Flies = flies;
            Z = z;
            Size = size;
            Hp = MaxHp = hp;
            Guard = MaxGuard = guard;
            Patience = Temper = temper;
            Side = Math.Sign(x);
        }

        internal abstract Body Body { get; }
        internal abstract Voice Voice { get; }
        internal virtual Poise Poise => Poise.Usual;

        /// <summary>Hits and a single parry end him. There is no guard to break first.</summary>
        public virtual bool Frail => false;

        /// <summary>He hardly rests and never takes turns, so hits count while he winds up.</summary>
        public virtual bool Presses => false;

        /// <summary>Nobody follows straight on from his attacks.</summary>
        internal virtual bool Alone => false;
        public virtual int Stages => 1;
        public bool LastStage => Stages > 1 && Stage == Stages - 1;

        /// <summary>What the game calls him.</summary>
        public virtual string Name => "";

        /// <summary>What the game says as he reaches the stage he is in now.</summary>
        public virtual string StageWords => "";

        /// <summary>What he has left at the end of this stage. However hard you hit, no stage can be skipped.</summary>
        public double Floor => Stage < Stages - 1 ? MaxHp * (Stages - 1 - Stage) / Stages : 0;

        /// <summary>Beat him and you win a life back, on the beat or not, and one more for every stage before that which you end on the beat.</summary>
        internal virtual bool PaysInLives => false;

        /// <summary>Seconds before the first attack of a fight he leads.</summary>
        internal virtual double FirstWait => 1.1;

        /// <summary>Seconds you have to start a combo once he is broken.</summary>
        internal virtual double BrokenFor => BrokenTime;

        /// <summary>His next attack when he is the one in front.</summary>
        internal abstract Move Next(GateTuning gate, Chance chance);

        // Always one blow, and you can always parry it
        static readonly Move cutIn = new Move((BlowKind.Cut, 1.15));

        /// <summary>His attack when he cuts in from the side.</summary>
        internal virtual Move FromTheSide => cutIn;

        /// <summary>Seconds to the next attack. beaten: you got the better of his last blow.</summary>
        internal virtual double RestAfter(bool beaten, GateTuning gate, Chance chance) =>
            Math.Max(chance.Between(0.3, 0.8) * gate.Rest, beaten ? 0.5 * gate.Rest + 0.3 : 0);

        /// <summary>You hit his closed guard once too often.</summary>
        internal virtual void StrikeBack(Attacks attacks) => attacks.Retort(this);

        /// <summary>He strikes back in the middle of a move of his own.</summary>
        internal virtual void CutShort() { }

        /// <summary>He is still standing after a combo.</summary>
        internal virtual void Survive(Fight fight) => Heat = 0;

        internal virtual void NextStage() => Stage++;

        /// <summary>A step to where he wants to stand.</summary>
        internal virtual void Step(Fight fight, Runner you, double dt) => Footwork.TakeTurns(this, fight, you, dt);

        internal void Pass(double dt)
        {
            Flinch = Math.Max(0, Flinch - dt);
            Open = Math.Max(0, Open - dt);
            Recoil = Math.Max(0, Recoil - dt);
            Thrown = Math.Max(0, Thrown - dt);
        }

        /// <summary>Leave him alone and he gets his guard back, unless he is away down the hall.</summary>
        internal void Recover(double dt, bool away)
        {
            if ((Rest -= dt) < 0 && MaxGuard > 0 && !away)
                Guard = Math.Min(MaxGuard, Guard + 1.8 * dt);
        }
    }
}
