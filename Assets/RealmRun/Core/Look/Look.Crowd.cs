namespace RealmRun
{
    /// <summary>How those met on the run hold themselves.</summary>
    public sealed partial class Look
    {
        // ---------- How those met on the run hold themselves. The base is where they stand ----------
        internal Person Stand(object who, PersonRole role, double floor)
        {
            var f = Enter(who, role, Pen.Base);
            f.Floor = floor;
            f.Planted = true;
            return f;
        }

        internal static void Hold(Person f, Vec hand, Vec aim, Vec edge, double weight = 1)
        {
            Hold(f, false, hand, aim, weight);
            f.EdgeRight = Turned(f.Body, edge);
        }

        internal static void Hold(Person f, bool left, Vec hand, Vec aim, double weight = 1) // takes one hand out of the clip. All in his own space: +X is his left
        {
            var m = f.Body;
            hand = m.Apply(hand.X, hand.Y, hand.Z);
            if (aim.X != 0 || aim.Y != 0 || aim.Z != 0)
                aim = Turned(m, aim);
            if (left)
            {
                f.HandLeft = hand;
                f.AimLeft = aim;
                f.HoldLeft = weight;
            }
            else
            {
                f.HandRight = hand;
                f.AimRight = aim;
                f.HoldRight = weight;
            }
        }
    }
}
