using System;
using static RealmRun.BlowKind;

namespace RealmRun
{
    /// <summary>The king of the stone hall. He has three stages and goes through the moves of each in order, so you can learn him.</summary>
    public sealed class King : Relentless
    {
        static readonly Move[][] moves =
        {
            new[]
            {
                new Move((Cut, 0.95), (Cut, 0.55)),
                new Move((Low, 0.95), (Cut, 0.8)),
                new Move((Cut, 0.9), (Cut, 0.5), (Cut, 0.5)),
                new Move((Slam, 1), (Cut, 0.75)),
            },
            new[]
            {
                new Move((Low, 1.35), (Cut, 0.7), (Low, 0.75), (Slam, 1.1)) { Far = true },
                new Move((Cut, 0.85), (Cut, 0.46), (High, 0.8)),
                new Move((Cut, 1.25), (Cut, 0.44), (Cut, 0.44)),
                new Move((Cut, 1.3), (High, 0.75), (Cut, 0.7), (Slam, 1.1)) { Far = true },
                new Move((Slam, 0.95), (Cut, 0.7), (Cut, 0.46)),
            },
            new[]
            {
                new Move((Cut, 1.1), (Cut, 0.46), (Cut, 0.46), (Cut, 0.46), (Cut, 0.75)) { Flurry = true },
                new Move((High, 0.85), (Low, 0.75), (Cut, 0.7)),
                new Move((High, 1.3), (Cut, 0.65), (Low, 0.75), (Slam, 1.1)) { Far = true },
                new Move((Slam, 0.9), (Slam, 0.8), (Cut, 0.65)),
                new Move((Cut, 0.8), (Cut, 0.44), (Low, 0.75), (Cut, 0.7)),
            },
        };

        int step;

        public King(double x, double z, double tough, double hardy = 1)
            : base(x, z, size: 1.55, hp: 18 * hardy, guard: 23 * tough) { }

        internal override bool Alone => true;
        public override int Stages => 3;
        public override string Name => "King";
        public override string StageWords => LastStage ? "Last stage: he goes wild" : "Stage 2: he jumps away";

        internal override Body Body { get; } = new KingBody();
        internal override Voice Voice { get; } = new KingVoice();

        internal override Move Next(GateTuning gate, Chance chance)
        {
            var list = moves[Stage];
            return list[step++ % list.Length];
        }

        // He does it again next
        internal override void CutShort() => step = Math.Max(0, step - 1);

        internal override void NextStage()
        {
            base.NextStage();
            step = 0;
        }

        internal override void Step(Fight fight, Runner you, double dt)
        {
            if (fight.IsAway(this))
                Footwork.LeapIn(this, fight, you, dt);
            else
                base.Step(fight, you, dt);
        }
    }
}
