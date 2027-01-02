using System;

namespace RealmRun
{
    /// <summary>The blow on its way in a fight: its warning, his voice, the swing and where it hits the floor. What they are comes from the kind of blow and from the foe.</summary>
    sealed class FightThreats
    {
        sealed class Threat
        {
            public readonly Blow Blow;
            public double Left = 9;
            public bool Warned,
                Called,
                Swung,
                Landed;

            public Threat(Blow blow) => Blow = blow;
        }

        readonly Ears ears;
        Threat threat;

        public FightThreats(Ears ears) => this.ears = ears;

        public void Forget() => threat = null;

        /// <summary>pace: how fast the rules run against the clock.</summary>
        public void Frame(Fight fight, double pace, double dt)
        {
            var attack = fight.Attack;
            var blow = attack?.Now;
            if (blow != threat?.Blow)
            {
                if (threat != null && threat.Swung && threat.Left > 0.08)
                    ears.Hush = true;
                threat = blow != null ? new Threat(blow) : null;
            }
            if (blow == null || attack.Parried)
                return;
            double left = attack.Left / pace;
            if (left > threat.Left + 0.1 && threat.Left < 9) // a lesson has just slowed time down, so his swing starts again
            {
                ears.Hush |= threat.Swung || threat.Warned;
                threat = new Threat(blow);
            }
            threat.Left = left;
            Come(attack, left, dt);
        }

        void Come(Attack attack, double left, double dt)
        {
            var blow = threat.Blow;
            var sound = blow.Kind.Sound;
            double x = blow.Foe.X;
            if (sound.Warning != null && !threat.Warned)
                threat.Warned = ears.SayAhead(sound.Warning, left, 0, 0);
            if (!threat.Called && left < 0.46)
            {
                threat.Called = true;
                blow.Foe.Voice.Strains(ears, x, attack.Flurry > 0 ? 0.6 : 1);
            }
            if (!threat.Swung)
                threat.Swung = ears.SayAhead(sound.Swing(blow), left, sound.SwingLouder(blow), x);
            if (!threat.Landed && left < dt)
            {
                threat.Landed = true;
                var lands = sound.Landing(blow);
                if (lands != null)
                    ears.Say(lands, 0, x, delay: Math.Max(0, left));
            }
        }
    }
}
