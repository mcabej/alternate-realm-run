using UnityEngine;
using UnityEngine.UI;

namespace RealmRun
{
    /// <summary>Two stones on a chain. While the chain holds, both are dyed at once. Tap the chain to cut it, or the second stone to dye only that.</summary>
    sealed class PairSwitch
    {
        public const float High = 38;
        readonly Mirror mirror;
        readonly Pair pair;
        readonly Jewel[] gems = new Jewel[2];
        readonly Text[] words = new Text[2];
        readonly Image chain;
        readonly System.Action changed;
        bool other;

        public PairSwitch(Mirror mirror, Pair pair, Transform parent, System.Action changed)
        {
            this.mirror = mirror;
            this.pair = pair;
            this.changed = changed;
            var box = Ui.Group("Pair", parent);
            box.anchorMin = box.anchorMax = box.pivot = new Vector2(0.5f, 1);
            box.sizeDelta = new Vector2(330, High);
            for (int i = 0; i < 2; i++)
            {
                bool second = i == 1;
                var dye = second ? pair.Other : pair.One;
                var side = Ui.Bare(dye.Name, box, () => Pick(second));
                side.Put(second ? 190 : 0, 0, 140, High);
                gems[i] = Ui.Group("Stone", side.transform).gameObject.AddComponent<Jewel>();
                gems[i].raycastTarget = false;
                gems[i].Put(second ? 2 : 112, 6, 26, 26);
                words[i] = Ui.Words(
                        "Name",
                        side.transform,
                        16,
                        Ui.Ink,
                        true,
                        second ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight,
                        dye.Name
                    )
                    .Fill(second ? 38 : 0, 0, second ? 0 : 38);
            }
            var link = Ui.Bare("Chain", box, Link);
            link.Put(140, -3, 50, High + 6);
            chain = Ui.Picture("Sign", link.transform, Ui.Ink, Glyphs.Joined.Sprite).Fill(8, 5, 8, 5);
        }

        /// <summary>The one the next colour is for.</summary>
        public Dye Dye => other && mirror.Apart(pair) ? pair.Other : pair.One;

        void Pick(bool second)
        {
            other = second;
            if (second && !mirror.Apart(pair))
                mirror.Split(pair);
            changed();
        }

        void Link()
        {
            other = false;
            if (mirror.Apart(pair))
                mirror.Join(pair);
            else
                mirror.Split(pair);
        }

        public void Show()
        {
            bool apart = mirror.Apart(pair);
            for (int i = 0; i < 2; i++)
            {
                var dye = i == 1 ? pair.Other : pair.One;
                bool on = !apart || dye == Dye;
                gems[i].color = ToUnity.Color(mirror.Looks[dye]);
                gems[i].Picked = on;
                words[i].color = on ? Ui.White : Ui.Hex(0x8b97bf);
            }
            chain.sprite = (apart ? Glyphs.Apart : Glyphs.Joined).Sprite;
            chain.color = apart ? Ui.Hex(0x8b97bf) : Ui.Gold;
        }
    }
}
