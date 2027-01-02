using System;
using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>Where you choose how you look. Everything you touch is kept at once, and can be taken back one step at a time.</summary>
    public sealed class Mirror : Room
    {
        const int MostSteps = 60;
        readonly List<Looks> before = new List<Looks>();
        readonly HashSet<Pair> parted = new HashSet<Pair>();
        readonly Whim whim;
        Slide held;

        public Mirror(SaveData save, Action changed, Func<double> chance)
            : base(save, changed)
        {
            whim = new Whim(chance);
        }

        /// <summary>How you look now.</summary>
        public Looks Looks => Save.Looks;

        /// <summary>One more each time you look different.</summary>
        public int Version { get; private set; }

        /// <summary>You have not made your own hero yet. Until you have, this comes before the menu.</summary>
        public bool First => !Save.made;

        public bool CanUndo => before.Count > 0;

        public override void Enter()
        {
            base.Enter();
            before.Clear();
            parted.Clear();
            held = null;
        }

        /// <summary>The save is another one now, and so is who is in it.</summary>
        public void Anew()
        {
            before.Clear();
            parted.Clear();
            held = null;
            Version++;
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

        /// <summary>Dips it and whatever goes along with it: the other half of its pair, and brows that are the colour of the hair.</summary>
        public void Colour(Dye dye, int colour)
        {
            var with = new List<Dye> { dye };
            foreach (var p in Pairs.All)
                if (p.Has(dye) && !Apart(p))
                    with.Add(dye == p.One ? p.Other : p.One);
            if (with.Contains(Dyes.Hair) && Looks[Dyes.Brows] == Looks[Dyes.Hair])
                with.Add(Dyes.Brows);
            if (with.Exists(d => Looks[d] != colour))
                Change(l => with.ForEach(d => l[d] = colour));
        }

        /// <summary>Whether each half has a colour of its own.</summary>
        public bool Apart(Pair pair) => parted.Contains(pair) || Looks[pair.One] != Looks[pair.Other];

        /// <summary>From here on each half is dyed by itself.</summary>
        public void Split(Pair pair)
        {
            if (parted.Add(pair))
                Changed();
        }

        /// <summary>Both halves get the colour of the first again.</summary>
        public void Join(Pair pair)
        {
            parted.Remove(pair);
            if (Looks[pair.One] != Looks[pair.Other])
                Change(l => l[pair.Other] = l[pair.One]);
            else
                Changed();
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
            if (Looks.Same(before[before.Count - 1])) // back where it was
                before.RemoveAt(before.Count - 1);
            else
                Left(before[before.Count - 1]);
            Changed();
        }

        /// <summary>Become one of those you can start from.</summary>
        public void Become(Start start) => Be(start.Looks.Copy());

        /// <summary>Your first hero is a woman or a man from now on: the one you were making before, or else the first there is to start from. Once you have a hero, this changes nobody.</summary>
        public void Turn(bool feminine)
        {
            if (!First || Looks.Feminine == feminine)
                return;
            var kept = Save.waiting;
            Be(!kept.Untouched && kept.Feminine == feminine ? kept : (feminine ? Starts.Women : Starts.Men)[0].Looks.Copy());
        }

        // Whoever goes over to the other side while you make your first hero leaves the one you were making there to wait
        void Left(Looks was)
        {
            if (First && was.Feminine != Looks.Feminine)
                Save.waiting = was.Copy();
        }

        /// <summary>Somebody nobody thought of, as much of a woman or a man as you are now.</summary>
        public void Surprise() => Surprise(Looks.Feminine);

        public void Surprise(bool feminine) => Be(whim.Make(feminine));

        /// <summary>This is your hero. It can all be changed later, but nobody asks for it again.</summary>
        public void Settle()
        {
            if (!First)
                return;
            Save.looks = Looks.Copy();
            Save.made = true;
            Save.waiting = new Looks();
            Changed();
        }

        public void Undo()
        {
            if (!CanUndo)
                return;
            var was = Looks;
            Save.looks = before[before.Count - 1];
            before.RemoveAt(before.Count - 1);
            Left(was);
            held = null;
            Version++;
            Changed();
        }

        void Be(Looks somebody)
        {
            parted.Clear();
            Put(somebody);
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
            Left(before[before.Count - 1]);
            Version++;
            Changed();
        }

        void Remember()
        {
            before.Add(Looks.Copy());
            if (before.Count > MostSteps)
                before.RemoveAt(0);
        }
    }
}
