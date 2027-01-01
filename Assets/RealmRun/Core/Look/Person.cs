namespace RealmRun
{
    /// <summary>
    /// A figure on two legs with something in his hands. Puppet bends his skeleton, keeps his feet on the floor and puts his hands where they have
    /// to be.
    /// </summary>
    public sealed class Person : Figure
    {
        // what his upper half does instead, if there is any. Seconds into the clip
        public Clip Arms;
        public double ArmsAt;

        // Planted: a foot on the floor stays where it is. Sink: how far his hips drop
        public bool Planted;
        public double Sink;
        public double Twist,
            Bow,
            Side,
            Nod,
            Gaze; // on top of the clip: the chest turned to his left, forward and to his right, the head down, and how much he keeps looking ahead

        // what is in each hand. Lefty: the clip is a mirror, so his left hand leads on a weapon for two
        public HeldModel Left,
            Right;
        public bool Lefty;
        public double Grip; // 1: both hands are on it

        // EdgeRight: which way the knuckles of his right hand face, and with them the edge of what it holds. Nothing: however the clip has it. Hold: 1 takes a hand out of the clip and puts it in this spot, with what it holds pointing that way
        public Vec HandLeft,
            HandRight,
            AimLeft,
            AimRight,
            EdgeRight;
        public double HoldLeft,
            HoldRight;
        public bool Near; // that spot for his right hand is measured from his chest instead of from the floor he stands on, so it dips and leans along with him
        public bool Stuck; // that spot stays where it is while he goes past, so his hand follows it at once
        public double Rest; // 1: what is in his right hand lies on that shoulder, and goes wherever the shoulder goes

        // 1: his blade passes through this spot, wherever the clip has it. Other: the one in his left hand
        public Vec Through;
        public double Aimed;
        public bool Other;
        public double Long; // stretches what he holds

        // whether each blade leaves a streak, and its colour
        public bool TrailLeft,
            TrailRight;
        public int Trail;

        internal override void Clear()
        {
            base.Clear();
            Arms = null;
            Left = Right = null;
            HandLeft = HandRight = AimLeft = AimRight = EdgeRight = Through = default;
            ArmsAt = Sink = Twist = Bow = Side = Nod = Gaze = Grip = HoldLeft = HoldRight = Rest = Aimed = 0;
            Long = 1;
            Planted = Lefty = Near = Stuck = Other = TrailLeft = TrailRight = false;
            Trail = Palette.Steel;
        }

        /// <summary>And with the same things in his hands.</summary>
        internal override void Follow(Figure was)
        {
            base.Follow(was);
            var p = (Person)was;
            Left = p.Left;
            Right = p.Right;
            Long = p.Long;
        }
    }
}
