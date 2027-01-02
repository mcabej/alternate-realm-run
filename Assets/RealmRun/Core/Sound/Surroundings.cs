using System;
using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>What goes on all round you for as long as it is needed: the air of the place, the wind, what hums, the gate and your heart.</summary>
    public sealed class Surroundings
    {
        /// <summary>The air where the gate stands: a file in Resources/Sounds that loops.</summary>
        public const string Menu = "loop_hall";

        /// <summary>How many loops there are.</summary>
        internal static readonly int Many = Enum.GetValues(typeof(Loop)).Length;

        /// <summary>The file Loop.Around plays.</summary>
        public string Around { get; private set; } = Menu;

        readonly Session session;
        readonly Hums hums = new Hums();
        readonly double[] loudness = new double[Many];

        internal Surroundings(Session session) => this.session = session;

        /// <summary>0 to 1, and for a few a little over.</summary>
        internal double Loudness(Loop loop) => loudness[(int)loop];

        /// <summary>From which side it comes: -1 to 1.</summary>
        public double Pan(Loop loop) => hums.Pan(loop);

        /// <summary>live: a run is on the screen and it is not paused. going: 0 to 1 while he runs into the gate on the menu.</summary>
        internal void Frame(bool live, double going, double dt)
        {
            var run = session.Run;
            if (live && run.Active && run.Fight == null)
                hums.Frame(run);
            else
                hums.Silence();
            // from one realm into another the old air goes before the new one comes
            string around = run?.Realm.Sound.Around ?? Menu;
            if (around != Around && Loudness(Loop.Around) < 0.01)
                Around = around;
            bool leaving = around != Around;
            for (var loop = (Loop)0; (int)loop < Many; loop++)
            {
                double to = loop switch
                {
                    Loop.Around => leaving ? 0 : Air(run, live),
                    Loop.Wind => live && run.Fight == null ? Wind(run) : 0,
                    Loop.Portal => run == null ? Portal(going) : 0,
                    Loop.Heart => live && run.Active && run.Health.Lives == 1 && run.Health.Max > 1 ? 1 : 0,
                    _ => hums.Loudness(loop),
                };
                double slow = loop switch
                {
                    Loop.Around => leaving ? 0.1 : 0.5,
                    Loop.Wind => 0.3,
                    Loop.Portal => 0.4,
                    Loop.Heart => 0.3,
                    _ => 0.08,
                };
                loudness[(int)loop] += (to - loudness[(int)loop]) * (1 - Math.Exp(-dt / slow));
            }
        }

        static double Air(Run run, bool live) =>
            run == null ? 0.5
            : !live ? 0.35
            : run.Fight != null ? 0.8
            : 1;

        static double Wind(Run run)
        {
            double fast = run.Active ? Clamp((run.You.Speed - 9) / 13, 0, 1) : 0;
            return (0.15 + 0.85 * fast * fast) * (run.You.Grounded ? 1 : 1.25);
        }

        double Portal(double going) => session.Page == Page.Menu ? 0.8 + going : 0.35;
    }
}
