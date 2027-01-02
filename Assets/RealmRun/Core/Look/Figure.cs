namespace RealmRun
{
    /// <summary>
    /// What somebody is doing this frame, in the hall's own space: where he is, which clip he plays and how far he is in it. The rules decide
    /// that, so a blow always lands on the frame they say it does. His Actor does the rest.
    /// </summary>
    public class Figure
    {
        public object Who;
        public Role Role;
        public double Size;
        public Mat Body; // the spot he stands on. It looks down the hall if Away, else towards you
        public bool Away;

        public Clip Move;
        public double At; // seconds into it

        // a new Cue, or another clip, starts from however he stood and takes this many seconds to get there
        public int Cue;
        public double Ease;

        // Aloft: he is in the air or on a wall, so his feet have nothing to do with the floor. Floor: how high it is under him, and Rise: how much higher it gets with every metre down the hall
        public bool Aloft;
        public double Floor,
            Rise;

        public double Beat; // the seconds that pass for him this frame

        // a colour over all of him, how far his weapon has gone black and drinks the light, how far it blazes because it comes at you from where you may not be looking,
        // how much of the light you carry falls on him, which is how you know your next cut is for him, and how far he has crumbled away
        public int Tint;
        public double Tinted,
            Eclipsed,
            Ablaze,
            Lit,
            Gone;
        public bool Hidden, // he is there, but not to be seen this frame
            Beaten; // he goes down for good

        /// <summary>There is light in his eyes.</summary>
        public bool Awake => !Hidden && !Beaten && Gone <= 0;

        public Figure() => Clear();

        /// <summary>As if he were new, and about to come into sight.</summary>
        public virtual void Clear()
        {
            Who = Role = null;
            Size = 1;
            Body = default;
            Move = null;
            At = Rise = Beat = Tinted = Eclipsed = Ablaze = Lit = Gone = 0;
            Cue = Tint = 0;
            Ease = 0.15;
            Floor = -99;
            Away = Aloft = Hidden = Beaten = false;
        }

        internal Figure Copy() => (Figure)MemberwiseClone();

        /// <summary>He goes down the way he was a moment ago: on the same floor and in the same colours.</summary>
        internal virtual void Follow(Figure was)
        {
            Floor = was.Floor;
            Tint = was.Tint;
            Tinted = was.Tinted;
        }

        internal void Play(Clip clip, double at, double ease)
        {
            Move = clip;
            At = Maths.Clamp(at, 0, clip.Length);
            Ease = ease;
        }

        internal void Loop(Clip clip, double time, double ease) => Play(clip, time % clip.Length, ease);
    }
}
