using System;

namespace RealmRun
{
    /// <summary>Your lives at one gate, and what being hurt does to you.</summary>
    public sealed class Health
    {
        public int Lives;

        /// <summary>Seconds nothing can hurt you.</summary>
        public double Safe { get; private set; }

        /// <summary>You have lost your last life.</summary>
        public bool Dead { get; private set; }

        /// <summary>What took your last life has to say this about it.</summary>
        public string Why { get; private set; }

        readonly GateTuning gate;
        readonly Gear gear;
        readonly Runner you;
        readonly Tally tally;
        readonly Moment moment;
        double slowed;

        internal Health(int lives, GateTuning gate, Gear gear, Runner you, Tally tally, Moment moment)
        {
            this.gate = gate;
            this.gear = gear;
            this.you = you;
            this.tally = tally;
            this.moment = moment;
            Lives = Math.Min(lives, Max);
        }

        public int Max => Math.Max(1, gate.Lives + gear.Hunter.ExtraLives - (gear.Has(Power.Greed) ? 1 : 0));

        /// <summary>1, or less while you are still reeling from a hit.</summary>
        public double Pace => 1 - slowed * 0.45;

        internal void Pass(double dt)
        {
            Safe = Math.Max(0, Safe - dt);
            slowed = Math.Max(0, slowed - dt * 0.8);
        }

        internal void Protect(double seconds) => Safe = seconds;

        /// <summary>A life back, if you have lost any.</summary>
        internal bool Heal()
        {
            if (Lives >= Max)
                return false;
            Lives++;
            moment.Say(EventKind.Life);
            return true;
        }

        /// <summary>No more lives than you can have now.</summary>
        internal void Limit() => Lives = Math.Min(Lives, Max);

        // in the order of BlowKind
        static readonly string[] byBlow =
        {
            "You were cut. Tap just as the blow lands to parry it.",
            "A low red blow caught you. Flick up to jump it.",
            "A high red blow caught you. Flick down to slide under it.",
            "A slam caught you. Drag off the red floor.",
        };

        internal bool Hurt(BlowKind blow) => Hurt(byBlow[(int)blow]);

        /// <summary>You lose a life, unless you have only just lost one. why: what the end screen says if it was the last.</summary>
        internal bool Hurt(string why)
        {
            if (Safe > 0 || you.Carried)
                return false;
            LoseLife(why);
            return true;
        }

        internal void LoseLife(string why)
        {
            Lives--;
            tally.AddHit();
            Safe = gate.Mercy;
            slowed = 1;
            moment.Freeze = 0.09;
            moment.Add(new GameEvent { Kind = EventKind.Hurt, Why = why });
            if (Lives > 0)
                return;
            Dead = true;
            Why = why;
            moment.Say(EventKind.Lose);
        }
    }
}
