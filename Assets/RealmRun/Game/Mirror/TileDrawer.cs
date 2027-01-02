using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace RealmRun
{
    /// <summary>A row of pictures: everything that goes in one slot, or everybody to start from.</summary>
    sealed class TileDrawer : Drawer
    {
        const float Gap = 9,
            Tallest = 158,
            Shape = 0.8f, // how wide a tile is for its height
            Slimmest = 0.66f;
        readonly SideRow row;
        readonly List<Tile> tiles = new List<Tile>();
        readonly List<Func<bool>> has = new List<Func<bool>>();
        float wide,
            first;

        TileDrawer(Mirror mirror, string name, Transform parent)
            : base(mirror, name, parent)
        {
            row = SideRow.Make("Tiles", Box);
            row.Fill();
        }

        public static TileDrawer Of(Mirror mirror, Slot slot, Transform parent)
        {
            var d = new TileDrawer(mirror, slot.Name, parent);
            foreach (var choice in slot.Choices)
                d.Add(
                    choice.Name,
                    choice.Id,
                    false,
                    choice.None ? Glyphs.None : null,
                    Ui.Blade,
                    () => mirror.Wear(slot, choice),
                    () => mirror.Looks[slot] == choice
                );
            return d;
        }

        public static TileDrawer OfStarts(Mirror mirror, bool feminine, Transform parent)
        {
            var d = new TileDrawer(mirror, feminine ? "Women" : "Men", parent);
            foreach (var start in feminine ? Starts.Women : Starts.Men)
                d.Add(
                    start.Name,
                    "Start " + start.Name,
                    true,
                    null,
                    Ui.Blade,
                    () => mirror.Become(start),
                    () => mirror.Looks.Same(start.Looks)
                );
            d.Add("Surprise me", null, true, Glyphs.Surprise, Ui.Gold, () => mirror.Surprise(feminine), () => false);
            return d;
        }

        void Add(string name, string picture, bool named, Glyph sign, Color light, UnityAction click, Func<bool> has)
        {
            tiles.Add(new Tile(name, row.Content, picture, named, sign, light, click));
            this.has.Add(has);
        }

        public override void Fit(float high)
        {
            float h = Mathf.Min(Tallest, high);
            wide = SideRow.Peeking(Mathf.Round(h * Shape), Gap, h * Slimmest, tiles.Count);
            first = row.Fit(tiles.Count * (wide + Gap) - Gap);
            for (int i = 0; i < tiles.Count; i++)
                tiles[i].Put(first + i * (wide + Gap), (high - h) / 2, wide, h);
        }

        public override void Show(bool fresh)
        {
            for (int i = 0; i < tiles.Count; i++)
            {
                bool on = has[i]();
                tiles[i].Mark(on);
                float x = first + i * (wide + Gap);
                if (on)
                    row.Reach(x, x + wide, !fresh);
            }
        }
    }
}
