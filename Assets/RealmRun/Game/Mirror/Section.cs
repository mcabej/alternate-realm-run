using System;
using System.Collections.Generic;
using UnityEngine;

namespace RealmRun
{
    /// <summary>One word of the mirror's page, and what lies open under it.</summary>
    sealed class Section
    {
        static readonly Func<Looks, bool> always = _ => true;
        readonly Func<Mirror, Transform, Drawer> open;
        Func<Looks, bool> wanted = always,
            about = always;
        Action<Mirror> chosen = _ => { };

        public readonly string Name;

        /// <summary>The colour this is about, if it is about one.</summary>
        public Dye Dye { get; private set; }
        public MirrorView View { get; private set; }

        /// <summary>How far he turns to show it, in degrees.</summary>
        public float Turn { get; private set; }

        Section(string name, MirrorView view, Func<Mirror, Transform, Drawer> open)
        {
            Name = name;
            View = view;
            this.open = open;
        }

        /// <summary>The women or the men you can start from.</summary>
        public static Section Starts(bool feminine) =>
            new Section(feminine ? "Woman" : "Man", MirrorView.Whole, (m, at) => TileDrawer.OfStarts(m, feminine, at))
            {
                about = l => l.Feminine == feminine,
                chosen = m => m.Turn(feminine),
            };

        public static Section Of(Slot slot, MirrorView view, string name = null, float turn = 0) =>
            new Section(name ?? slot.Name, view, (m, at) => TileDrawer.Of(m, slot, at)) { Turn = turn };

        /// <param name="of">It is only there while what is in this slot is dyed with it.</param>
        public static Section Of(Dye dye, MirrorView view, string name = null, float turn = 0, Slot of = null) =>
            new Section(name ?? dye.Name, view, (m, at) => new DyeDrawer(m, dye, at))
            {
                Dye = dye,
                Turn = turn,
                wanted = of == null ? always : l => l[of].Dye == dye,
            };

        public static Section Of(string name, IReadOnlyList<Slide> slides, MirrorView view) =>
            new Section(name, view, (m, at) => new SlideDrawer(m, name, slides, at));

        /// <summary>Whether it does anything for somebody who looks like this. Without a cape there is no cape to dye.</summary>
        public bool Wanted(Looks looks) => wanted(looks);

        /// <summary>Whether it is the one to open first for somebody who looks like this.</summary>
        public bool About(Looks looks) => wanted(looks) && about(looks);

        /// <summary>A finger chose its word.</summary>
        public void Choose(Mirror mirror) => chosen(mirror);

        public Drawer Open(Mirror mirror, Transform parent) => open(mirror, parent);
    }
}
