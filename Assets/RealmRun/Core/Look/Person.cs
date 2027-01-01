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
        public double ArmsAt,
            ArmsEase; // the same as Ease, if it is faster or slower than his legs

        // Planted: a foot on the floor stays where it is. Sink: how far his hips drop
        public bool Planted;
        public double Sink;
        public double Twist,
            Bow,
            Side,
            Nod,
            Gaze; // on top of the clip: the chest turned to his left, forward and to his right, the head down, and how much he keeps looking ahead

        // what is in each hand
        public HeldModel Left,
            Right;
        public double Grip; // 1: both hands are on it

        // EdgeRight: which way the knuckles of his right hand face, and with them the edge of what it holds. Nothing: however the clip has it. Hold: 1 takes a hand out of the clip and puts it in this spot, with what it holds pointing that way
        public Vec HandLeft,
            HandRight,
            AimLeft,
            AimRight,
            EdgeRight;
        public double HoldLeft,
            HoldRight;
        public bool Stuck; // that spot stays where it is while he goes past, so his hand follows it at once

        // 1: his blade passes through this spot, wherever the clip has it. Other: the one in his left hand
        public Vec Through;
        public double Aimed;
        public double Raised; // how far he points what is in his right hand at the sky, as far as his wrist goes. The clip he cheers with has an empty hand
        public bool Other;
        public double Long; // stretches what he holds

        // whether each blade leaves a streak, and its colour
        public bool TrailLeft,
            TrailRight;
        public int Trail;

        public override void Clear()
        {
            base.Clear();
            Arms = null;
            Left = Right = null;
            HandLeft = HandRight = AimLeft = AimRight = EdgeRight = Through = default;
            ArmsAt = Sink = Twist = Bow = Side = Nod = Gaze = Grip = HoldLeft = HoldRight = Aimed = Raised = ArmsEase = 0;
            Long = 1;
            Planted = Stuck = Other = TrailLeft = TrailRight = false;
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
