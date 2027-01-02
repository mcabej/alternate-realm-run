using System;

namespace RealmRun
{
    /// <summary>
    /// One room of your base: what you can do there, with no drawing. To add one, write it, list it in Home, and give it a RoomPage on the
    /// Unity side. A run knows nothing about rooms. They hear how it went, and they hear how much time went by.
    /// </summary>
    public abstract class Room
    {
        protected readonly SaveData Save;

        /// <summary>Call it when something was bought, chosen or moved: it is written down and shown.</summary>
        protected readonly Action Changed;

        protected Room(SaveData save, Action changed)
        {
            Save = save;
            Changed = changed;
        }

        /// <summary>Why the last thing you tapped did not work.</summary>
        public string Refused { get; protected set; }

        /// <summary>You walk in.</summary>
        public virtual void Enter()
        {
            Refused = null;
        }

        /// <summary>A gate is over, won or lost. The save is written down right after this.</summary>
        public virtual void Hear(Report report) { }

        /// <summary>Time went by, with the game open or shut. It can be a second or a year, so put a limit on what it earns.</summary>
        public virtual void Pass(long seconds) { }

        protected bool Pay(int price, string name)
        {
            if (Save.wallet.Take(Goods.Coins, price))
                return true;
            Refused = $"{name} costs {price} coins. You need {price - Save.Coins} more.";
            return false;
        }
    }
}
