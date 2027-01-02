namespace RealmRun
{
    /// <summary>What you hear on the pages, by what changed on them since the last frame.</summary>
    sealed class ScreenSounds
    {
        readonly Session session;
        readonly Ears ears;
        int coins,
            points,
            gate,
            count,
            locked;
        Weapon weapon;
        string refused;
        bool wasGoing,
            fell;
        Page page;
        int moves;

        public ScreenSounds(Session session, Ears ears)
        {
            this.session = session;
            this.ears = ears;
            Remember();
        }

        void Remember()
        {
            var s = session.Save;
            coins = s.Coins;
            points = s.Points;
            weapon = s.Weapon;
            gate = s.Gate;
            refused = session.Room?.Refused;
            page = session.Page;
            locked = session.Choice.Locked;
            moves = s.carried.Count;
        }

        /// <summary>going: 0 to 1 while he runs into the gate on the menu.</summary>
        public void Frame(double going)
        {
            var s = session.Save;
            if (going > 0 && !wasGoing)
                ears.Say(Cues.Portal, skip: 0.35);
            if (fell && session.Page == Page.Playing)
                ears.Say(Cues.Portal, skip: Cues.Portal.Peak); // he is through at once
            fell = session.Defeat != null;
            wasGoing = going > 0; // he is through 0.55 seconds after the tap, as it lets go
            if (session.Paused && session.CountDown != count && session.CountDown > 0)
                ears.Say(Cues.Count, higher: session.CountDown == 1 ? 3 : 0);
            count = session.CountDown;
            if (s.Coins < coins)
                ears.Say(Cues.Buy);
            else if (s.Coins > coins)
                ears.Say(Cues.Bank);
            else if (
                session.Room?.Refused != null && session.Room.Refused != refused
                || session.Choice.Locked >= 0 && session.Choice.Locked != locked
            )
                ears.Say(Cues.Locked);
            else if (s.Weapon != weapon)
                ears.Say(WeaponSound.Of(s.Weapon).Take);
            else if (session.Page == Page.Hunter && page == Page.Hunter && s.Points < points)
                ears.Say(Cues.Raise);
            else if ((s.Gate != gate || session.Choice.Locked < 0 && locked >= 0) && session.Page == Page.Menu || s.carried.Count != moves)
                ears.Say(Cues.Choose);
            Remember();
        }
    }
}
