using System;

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

        /// <summary>He presses you and never takes turns.</summary>
        public bool Big => Kind == FoeKind.Brute || Kind == FoeKind.King;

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
