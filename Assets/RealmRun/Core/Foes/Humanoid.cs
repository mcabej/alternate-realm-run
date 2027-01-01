using System;
using static RealmRun.Moves;

namespace RealmRun
{
    /// <summary>On two legs, with a weapon in his hands.</summary>
    abstract class Humanoid : Body
    {
        /// <summary>Both hands on one weapon.</summary>
        protected virtual bool TwoHanded => false;

        /// <summary>He has it ready even while he waits.</summary>
        protected virtual bool Watchful => false;

        protected virtual void Broken(Figure f, double since) => f.Loop(Clips.Dazed, since * 1.2, 0.22);

        public override void Pose(Figure f, Foe e, Fighter o, double time)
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
            else
                f.Loop(m.Act == Act.Guard ? Clips.Ready : Clips.AtEase, t, ease);
        }
    }
}
