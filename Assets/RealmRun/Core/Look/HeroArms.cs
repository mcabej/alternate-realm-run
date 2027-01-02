using static RealmRun.Moves;

namespace RealmRun
{
    /// <summary>What your arms are doing: a cut, or your blade against his. Otherwise they do what your legs do.</summary>
    sealed class HeroArms
    {
        const double quick = 0.05; // seconds from a tap to his blade being on them

        readonly Moves moves = new Moves();

        // seconds since each began, or -1
        double cut = -1,
            parry = -1;
        char way;
        int cuts;
        bool fresh, // a cut nobody has seen yet
            clean,
            caught;

        /// <summary>His arms go on while everything else stands still for a hit.</summary>
        public bool Keen { get; private set; }

        /// <summary>Metres the blow pushed him back, in the frame the blades part. Otherwise 0.</summary>
        public double Pushed { get; private set; }

        public int Cue => moves.Cue;

        /// <summary>They are busy with a blade.</summary>
        public bool Busy => moves.Act == Act.Strike || moves.Act == Act.Follow || moves.Act == Act.Clash;

        /// <summary>way: l, r, u or d.</summary>
        public void Slice(char way)
        {
            cut = 0;
            fresh = true;
            this.way = way;
            parry = -1;
        }

        /// <summary>Whatever they were at, it is over.</summary>
        public void Drop() => cut = parry = -1;

        /// <summary>Steel on steel. caught: it was your cut that was stopped.</summary>
        public void Meet(bool clean, bool caught)
        {
            parry = 0;
            cut = -1;
            this.clean = clean;
            this.caught = caught;
        }

        /// <summary>legs: what the rest of him is at. hand: the side the blow you meet comes from.</summary>
        public void Pass(FrameTime time, Act legs, int hand, Weapon weapon, bool fight)
        {
            Keen = false;
            Pushed = 0;
            double hold = Clash.HoldFor(clean);
            if (parry >= 0)
            {
                bool locked = parry <= hold;
                parry += locked ? time.Beat : time.Tick;
                Keen = locked;
                if (locked && parry > hold)
                    Pushed = clean ? 0.06 : 0.26;
                if (parry > hold + 0.34)
                    parry = -1;
            }
            if (cut >= 0)
            {
                Keen = cut < quick;
                cut += cut < quick ? time.Beat : time.Tick;
                if (cut > quick + (fight ? 0.36 : 0.24))
                    cut = -1;
            }
            var act =
                parry >= 0
                    ? parry <= hold
                        ? Act.Clash
                        : Act.Follow
                    : cut >= 0
                        ? Act.Strike
                        : legs;
            bool parried = parry >= 0 && parry <= time.Beat && (time.Beat > 0 || moves.Act != Act.Clash);
            if (parried)
                moves.Swing = Wielding.ParryOf(caught || hand > 0, weapon);
            if (act == Act.Strike && fresh)
                moves.Swing = Wielding.CutOf(way, cuts++, weapon);
            if (act != moves.Act && !(act == Act.Follow && moves.Act == Act.Clash) || fresh || parried)
                moves.Start(act);
            else
            {
                moves.Act = act;
                moves.Since += time.Tick;
            }
            fresh = false;
            if (act == Act.Clash)
                moves.At = 1.86;
            else if (act == Act.Follow)
                moves.At = Swing.Along(1.86, parry - hold, 0.09);
            else if (act == Act.Strike)
                moves.At = cut < quick ? 1.3 + cut / quick * 0.7 : Swing.Along(2, cut - quick, 0.1);
        }

        /// <summary>The whole of him is in it. His blade is there at once, and his legs follow.</summary>
        public void Play(Person f) => f.Play(moves.Swing.Clip, moves.Swing.Time(moves.At), 0.12);

        /// <summary>His arms do it over whatever clip he plays. met: where the blades are against each other.</summary>
        public void Lead(Person f, Vec met)
        {
            var swing = moves.Swing;
            if (f.Move != swing.Clip)
                f.Above(swing.Clip, swing.Time(moves.At));
            f.ArmsEase = moves.Act == Act.Clash ? Snap : quick;
            f.Grip = swing.Two ? 1 : 0;
            f.Gaze = 0.6;
            f.Aimed = moves.Act == Act.Clash ? 1 : 0;
            f.Through = met;
            f.TrailRight = moves.Act == Act.Strike && moves.At > 1 && moves.At < 3;
        }
    }
}
