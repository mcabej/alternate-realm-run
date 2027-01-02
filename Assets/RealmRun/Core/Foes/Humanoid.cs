using System;
using static RealmRun.Moves;

namespace RealmRun
{
    /// <summary>On two legs, with a weapon in his hands.</summary>
    abstract class Humanoid : Body
    {
        protected Humanoid(PersonRole role)
            : base(role) { }

        protected abstract HeldModel Right { get; }
        protected virtual HeldModel Left => null;

        /// <summary>A weapon in each hand.</summary>
        protected virtual bool Pair => false;

        /// <summary>Both hands on one weapon.</summary>
        protected virtual bool TwoHanded => false;

        /// <summary>He has it ready even while he waits.</summary>
        protected virtual bool Watchful => false;

        protected virtual void Broken(Person f, double since) => f.Loop(Clips.Dazed, since * 1.2, 0.22);

        public override double Tall => 2.35;
        public override double Middle => 1.1;
        public override Vec Shield => new Vec(0, 1.38, 0.5);
        public override Downfall Downfall => Downfall.Flat;
        public override Downfall Flung => Downfall.Flung;

        public sealed override void Arm(Figure f)
        {
            var person = (Person)f;
            person.Right = Right;
            person.Left = Left;
        }

        public sealed override void Lock(Figure f, Fighter o, Vec at)
        {
            var person = (Person)f;
            person.Through = at;
            person.Aimed = 1;
            person.Other = Pair && o.Hand < 0;
        }

        public sealed override void Ward(Figure f, Vec at) => ((Person)f).Through = at;

        public sealed override void Streak(Figure f, Fighter o, bool cuts, bool dark)
        {
            var person = (Person)f;
            bool lefty = Pair && o.Hand < 0,
                both = o.Swing == Swings.Cross;
            person.TrailRight = cuts && (!lefty || both);
            person.TrailLeft = cuts && (lefty || both);
            person.Trail = dark && o.Moves.Act != Act.Clash ? Palette.Void : Palette.Steel;
        }

        public sealed override void Pose(Figure f, Foe e, Fighter o, double time)
        {
            var person = (Person)f;
            person.Planted = !person.Aloft;
            Move(person, e, o, time);
            person.Bow -= o.Jolt * 0.35;
            person.Twist += o.Jolt * o.JoltSide * -0.35;
            person.Nod -= o.Jolt * 0.3;
        }

        void Move(Person f, Foe e, Fighter o, double time)
        {
            var m = o.Moves;
            double t = time * (TwoHanded ? 0.8 : 1) + e.HomeX * 2;
            switch (m.Act)
            {
                case Act.Wind:
                case Act.Strike:
                case Act.Follow:
                case Act.Clash:
                    f.Play(
                        o.Swing.Clip,
                        o.Swing.Time(m.At),
                        m.Act == Act.Clash ? Snap
                            : m.Act == Act.Wind ? Math.Min(0.22, o.Winding * 0.8)
                            : 0.12
                    );
                    f.Grip = o.Swing.Two ? 1 : 0;
                    return;
                case Act.Stagger:
                    f.Play(Clips.Recoil, 0.05 + m.Since * (o.Clean ? 0.75 : 1), 0.07);
                    if (e.Thrown > 0)
                        f.Planted = false;
                    return; // thrown back by a combo, his heels drag
                case Act.Block:
                    if (TwoHanded)
                    {
                        f.Play(Clips.Chudan, 0.3 + m.Since, o.Caught > 0 ? Snap : 0.05);
                        f.Grip = 1;
                        if (o.Caught > 0)
                            f.Aimed = 1;
                    }
                    else
                        f.Play(Clips.Block, 0.15 + m.Since * 0.5, o.Caught > 0 ? Snap : 0.05);
                    return;
                case Act.Hurt:
                    f.Play(Clips.Hurt, m.Since * 1.2, 0.04);
                    return;
                case Act.Broken:
                    Broken(f, m.Since);
                    return;
                case Act.Open:
                    f.Loop(Clips.Dazed, m.Since, 0.25);
                    return;
            }
            f.Gaze = 0.5;
            double ease = m.Act == Act.Guard ? 0.28 : 0.36;
            bool walks = o.Pace > 1.1 && e.Y <= 0.05;
            if (walks)
            {
                o.Walk(f);
                if (!TwoHanded)
                    return;
                f.Arms = Clips.ReadyTwo;
                f.ArmsAt = 0.03;
                f.Grip = 1;
                return;
            }
            if (TwoHanded && (m.Act == Act.Guard || Watchful))
            {
                f.Play(Clips.ReadyTwo, 0.04 + Math.Sin(t * 2.4) * 0.03, ease);
                f.Grip = 1;
                f.Bow = 0.05 + Math.Sin(t * 2.4) * 0.02;
            }
            else if (m.Act == Act.Guard)
            {
                f.OnGuard(t, ease);
                if (Pair) // one out to either side, before they cross: the other guard has the second blade in front of his face
                    f.Above(Clips.Cross, 0.03 + Math.Sin(t * 2.4) * 0.02);
            }
            else
                f.Wait(t, ease);
        }
    }
}
