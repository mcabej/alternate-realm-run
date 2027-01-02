using System;
using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>
    /// How somebody looks: what he is put together from, how he is built and what colours he has. It is kept in the save by name, so things
    /// can be added and moved about. What is not in here stands at its default.
    /// </summary>
    [Serializable]
    public sealed class Looks
    {
        [Serializable]
        public sealed class Worn
        {
            public string slot,
                id;
        }

        [Serializable]
        public sealed class Set
        {
            public string name;
            public int value;
        }

        public List<Worn> worn = new List<Worn>();
        public List<Set> slides = new List<Set>(),
            dyes = new List<Set>();

        public Choice this[Slot slot]
        {
            get => slot.Find(worn.Find(w => w.slot == slot.Id)?.id);
            set
            {
                var w = worn.Find(x => x.slot == slot.Id);
                if (w == null)
                    worn.Add(w = new Worn { slot = slot.Id });
                w.id = value.Id;
            }
        }

        /// <summary>From -100 to 100.</summary>
        public int this[Slide slide]
        {
            get => slides.Find(s => s.name == slide.Id)?.value ?? 0;
            set => Put(slides, slide.Id, Math.Max(-Slide.Most, Math.Min(Slide.Most, value)));
        }

        /// <summary>0xRRGGBB.</summary>
        public int this[Dye dye]
        {
            get => dyes.Find(s => s.name == dye.Id)?.value ?? dye.Colours[0];
            set => Put(dyes, dye.Id, value & 0xffffff);
        }

        static void Put(List<Set> list, string name, int value)
        {
            var s = list.Find(x => x.name == name);
            if (s == null)
                list.Add(s = new Set { name = name });
            s.value = value;
        }

        /// <summary>A woman, or next to one. How she is built and how she stands follow from it, and nothing about what she can wear.</summary>
        public bool Feminine => this[Slides.Frame] > 0;

        /// <summary>Nobody ever chose anything here.</summary>
        public bool Untouched => worn.Count + slides.Count + dyes.Count == 0;

        public Looks Copy()
        {
            var c = new Looks();
            foreach (var w in worn)
                c.worn.Add(new Worn { slot = w.slot, id = w.id });
            foreach (var s in slides)
                c.slides.Add(new Set { name = s.name, value = s.value });
            foreach (var s in dyes)
                c.dyes.Add(new Set { name = s.name, value = s.value });
            return c;
        }

        /// <summary>Whether somebody who looks like this cannot be told from the other.</summary>
        public bool Same(Looks other)
        {
            foreach (var slot in Wardrobe.Slots)
                if (this[slot] != other[slot])
                    return false;
            foreach (var slide in Slides.All)
                if (this[slide] != other[slide])
                    return false;
            foreach (var dye in Dyes.All)
                if (this[dye] != other[dye])
                    return false;
            return true;
        }

        /// <summary>Puts right what is out of range or damaged. What this version of the game does not know stays as it is.</summary>
        public void Repair()
        {
            worn = worn ?? new List<Worn>();
            worn.RemoveAll(w => w == null || string.IsNullOrEmpty(w.slot));
            slides = slides ?? new List<Set>();
            dyes = dyes ?? new List<Set>();
            slides.RemoveAll(s => s == null || string.IsNullOrEmpty(s.name));
            dyes.RemoveAll(s => s == null || string.IsNullOrEmpty(s.name));
            foreach (var s in slides)
                s.value = Math.Max(-Slide.Most, Math.Min(Slide.Most, s.value));
            foreach (var s in dyes)
                s.value &= 0xffffff;
        }
    }
}
