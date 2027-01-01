namespace RealmRun
{
    /// <summary>The pages: what changed since the last frame.</summary>
    public sealed partial class Ears
    {
        // ---------- The pages: what changed since the last frame ----------
        int coins,
            points,
            gate,
            count,
            locked;
        Weapon weapon;
        string refused;
        bool wasGoing;
        Page page;
        int moves;

        void Remember()
        {
            var s = session.Save;
            coins = s.Coins;
            points = s.Points;
            weapon = s.Weapon;
            gate = s.Gate;
            refused = session.Room?.Refused;
            page = session.Page;
            locked = session.Locked;
            moves = s.carried.Count;
        }

        void Screens(double going)
        {
            var s = session.Save;
            if (going > 0 && !wasGoing)
                Say(Cues.Portal, skip: 0.35);
            wasGoing = going > 0; // he is through 0.55 seconds after the tap, as it lets go
            if (session.Paused && session.CountDown != count && session.CountDown > 0)
                Say(Cues.Count, higher: session.CountDown == 1 ? 3 : 0);
            count = session.CountDown;
            if (s.Coins < coins)
                Say(Cues.Buy);
            else if (s.Coins > coins)
                Say(Cues.Bank);
            else if (session.Room?.Refused != null && session.Room.Refused != refused || session.Locked >= 0 && session.Locked != locked)
                Say(Cues.Locked);
            else if (s.Weapon != weapon)
                Say(
                    s.Weapon == Weapon.Hammer ? Cues.TakeHammer
                    : s.Weapon == Weapon.Hook ? Cues.TakeHook
                    : Cues.TakeSword
                );
            else if (session.Page == Page.Hunter && page == Page.Hunter && s.Points < points)
                Say(Cues.Raise);
            else if ((s.Gate != gate || session.Locked < 0 && locked >= 0) && session.Page == Page.Menu || s.carried.Count != moves)
                Say(Cues.Choose);
            Remember();
        }

        /// <summary>Any button.</summary>
        public void Tapped() => Say(Cues.Tap);
    }
}
