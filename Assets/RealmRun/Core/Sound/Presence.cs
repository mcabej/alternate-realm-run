using System;

namespace RealmRun
{
    /// <summary>The one in front of you in a fight, whatever he is doing: his tread if he is heavy, and his breath when no blow is near.</summary>
    sealed class Presence
    {
        readonly Ears ears;
        double walked,
            wasX,
            wasZ;

        public Presence(Ears ears) => this.ears = ears;

        public void Frame(Fight fight)
        {
            var foe = fight.Front;
            if (foe == null || foe.Dead)
                return;
            if (foe.Voice.Treads)
                Tread(foe);
            if (fight.Attack == null || fight.Attack.Left > 1.2)
                foe.Voice.Breathes(ears, foe.X);
        }

        void Tread(Foe foe)
        {
            if (foe.Y < 0.05 && foe.Thrown <= 0)
                walked += Math.Min(0.5, Math.Abs(foe.X - wasX) + Math.Abs(foe.Z - wasZ));
            wasX = foe.X;
            wasZ = foe.Z;
            if (walked <= 1.25)
                return;
            walked = 0;
            foe.Voice.Steps(ears, foe.X);
        }
    }
}
