using System;
using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>Where you choose how you look. Everything you touch is kept at once, and can be taken back one step at a time.</summary>
    public sealed class Mirror : Room
    {
        const int MostSteps = 60;
        readonly List<Looks> before = new List<Looks>();
        readonly Whim whim;
        Slide held;

        public Mirror(Session session, Func<double> chance)
            : base(session)
        {
            whim = new Whim(chance);
        }

        /// <summary>How you look now.</summary>
        public Looks Looks => Save.Looks;

        /// <summary>One more each time you look different.</summary>
        public int Version { get; private set; }

        public bool CanUndo => before.Count > 0;

        public override void Enter()
        {
            base.Enter();
            before.Clear();
        }

        public void Wear(Slot slot, Choice choice)
        {
            if (Looks[slot] != choice)
                Change(l => l[slot] = choice);
        }

        public void Dip(Dye dye, int colour)
        {
            if (Looks[dye] != colour)
                Change(l => l[dye] = colour);
        }

        /// <summary>For as long as a finger drags it. All of that is one step, and it is written down when he lets go.</summary>
        public void Drag(Slide slide, int to)
        {
            if (Looks[slide] == to)
                return;
            if (held != slide)
                Remember();
            held = slide;
            Save.looks = Looks.Copy();
            Save.looks[slide] = to;
            Version++;
        }

        public void LetGo()
        {
            if (held == null)
                return;
            held = null;
            Session.Changed();
        }

        /// <summary>Become one of those you can start from.</summary>
        public void Become(Start start) => Put(start.Looks.Copy());

        /// <summary>Somebody nobody thought of.</summary>
        public void Surprise() => Put(whim.Make());

        public void Undo()
        {
            if (!CanUndo)
                return;
            Save.looks = before[before.Count - 1];
            before.RemoveAt(before.Count - 1);
            held = null;
            Version++;
            Session.Changed();
        }

        void Change(Action<Looks> how)
        {
            var l = Looks.Copy();
            how(l);
            Put(l);
        }

        void Put(Looks l)
        {
            Remember();
            held = null;
            Save.looks = l;
            Version++;
            Session.Changed();
        }

        void Remember()
        {
            before.Add(Looks.Copy());
            if (before.Count > MostSteps)
                before.RemoveAt(0);
        }
    }
}
