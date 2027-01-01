namespace RealmRun
{
    public enum Role
    {
        Hero,
        Grunt,
        Shieldman,
        Lancer,
        Climber,
        Blade,
        Twin,
        Brute,
        King,
    }

    public enum Part
    {
        None,
        Sword,
        Hammer,
        Hook,
        Saber,
        Lance,
        Greatsword,
        TwinBlade,
        Cleaver,
        KingSword,
        Shield,
        Chain, // held
        Wall,
        Pillar,
        Cornice,
        Skirting,
        Torch,
        Flame,
        Statue,
        Beast,
        Banner,
        Crystals,
        Archway,
        Lip,
        Portal, // the hall
        Barrier,
        Beam,
        Post,
        MonolithFace,
        Saw,
        Track, // in the way
        Ground,
        Dressed,
        Void, // plain blocks of stone, cut to size. Their pattern follows the hall, so it never stretches
        Slash,
        Wave,
        Glint,
        Burst,
        Ring,
        Reticle,
        Sigil,
        Strip,
        Alert,
        Bar,
        Puff,
        Gem,
        Veil, // light: flat pictures the shader draws
    }

    /// <summary>A model in a spot. Glow means something else for each: how full a Bar is, how far a Slash has come, how bright a Wave burns.</summary>
    public struct Placed
    {
        public Part Part;
        public Mat Place;
        public int Color;
        public double Glow;
    }

    /// <summary>
    /// What somebody is doing this frame, in the hall's own space: where he is, which clip he plays and how far he is in it. The rules decide
    /// that, so a blow always lands on the frame they say it does. Puppet does the rest: it bends the skeleton, eases from one clip to the next,
    /// keeps his feet on the floor and puts his hands where they have to be.
    /// </summary>
    public sealed class Figure
    {
        public object Who;
        public Role Role;
        public double Size = 1;
        public Mat Body; // the spot he stands on. It looks down the hall if Away, else towards you
        public bool Away;

        // what all of him does and, if there is any, what his upper half does instead. Seconds into the clip
        public Clip Move,
            Arms;
        public double At,
            ArmsAt;

        // a new Cue, or another clip, starts from however he stood and takes this many seconds to get there. ArmsEase: the same for what Arms does, if that is faster or slower than his legs
        public int Cue;
        public double Ease = 0.15,
            ArmsEase;

        // Planted: a foot on the floor stays where it is. Aloft: he is in the air or on a wall, so his feet have nothing to do with the floor. Floor: how high it is under him, and Rise: how much higher it gets with every metre down the hall. Sink: how far his hips drop
        public bool Planted,
            Aloft;
        public double Floor = -99,
            Rise,
            Sink;
        public double Twist,
            Bow,
            Side,
            Nod,
            Gaze; // on top of the clip: the chest turned to his left, forward and to his right, the head down, and how much he keeps looking ahead
        public Part Left,
            Right; // what is in each hand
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

        // 1: his blade passes through this spot, wherever the clip has it. Other: the one in his left hand
        public Vec Through;
        public double Aimed;
        public double Raised; // how far he points what is in his right hand at the sky, as far as his wrist goes. The clip he cheers with has an empty hand
        public bool Other;
        public double Long = 1; // stretches what he holds

        // whether each blade leaves a streak, its colour, and the seconds that pass for him this frame
        public bool TrailLeft,
            TrailRight;
        public int Trail;
        public double Beat;

        // a colour over all of him, how red his weapon glows, and how far he has crumbled away
        public int Tint;
        public double Tinted,
            Heat,
            Gone;
        public bool Hidden; // he is there, but not to be seen this frame

        internal void Play(Clip clip, double at, double ease)
        {
            Move = clip;
            At = Maths.Clamp(at, 0, Clips.LengthOf(clip));
            Ease = ease;
        }

        internal void Loop(Clip clip, double time, double ease) => Play(clip, time % Clips.LengthOf(clip), ease);
    }
}
