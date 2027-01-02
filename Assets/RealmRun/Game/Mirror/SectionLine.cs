using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RealmRun
{
    /// <summary>The words of one tab in a row, in the old letters. The one that lies open burns, and a word about a colour carries a stone of it.</summary>
    sealed class SectionLine
    {
        const float Size = 17;

        sealed class Word
        {
            public Section Section;
            public RectTransform Box;
            public Text Text;
            public Jewel Stone;
            public Image Under;
            public float X,
                Wide;
        }

        readonly Mirror mirror;
        readonly SideRow row;
        readonly float gap;
        readonly List<Word> words = new List<Word>();

        public SectionLine(Mirror mirror, Tab tab, Transform parent, Action<Section> picked)
        {
            this.mirror = mirror;
            gap = tab.Letters + 1;
            row = SideRow.Make(tab.Name, parent);
            foreach (var section in tab.Sections)
            {
                var button = Ui.Bare(section.Name, row.Content, () => picked(section));
                var w = new Word { Section = section, Box = (RectTransform)button.transform };
                float left = 0;
                if (section.Dye != null)
                {
                    w.Stone = Ui.Group("Stone", w.Box).gameObject.AddComponent<Jewel>();
                    w.Stone.raycastTarget = false;
                    left = Size + 7;
                }
                w.Text = Ui.Title("Word", w.Box, tab.Letters, Ui.White, TextAnchor.MiddleLeft, section.Name).Fill(left);
                w.Text.horizontalOverflow = HorizontalWrapMode.Overflow;
                w.Wide = left + Mathf.Ceil(w.Text.preferredWidth);
                w.Under = Ui.Picture("Glow", w.Box, Ui.Blade, Skin.Glow);
                words.Add(w);
            }
        }

        public RectTransform Box => row.Box;

        public void Show(Section open, float high, bool fresh)
        {
            float all = -gap;
            foreach (var w in words)
            {
                bool on = w.Section.Wanted(mirror.Looks);
                w.Box.gameObject.SetActive(on);
                if (on)
                    all += w.Wide + gap;
            }
            float x = row.Fit(all);
            foreach (var w in words)
            {
                if (!w.Box.gameObject.activeSelf)
                    continue;
                bool on = w.Section == open;
                w.Box.Put(x - gap / 2, 0, w.Wide + gap, high);
                w.Text.rectTransform.offsetMin = new Vector2(gap / 2 + (w.Stone != null ? Size + 7 : 0), 0);
                w.Text.color = on ? Ui.White : Ui.Hex(0x8f9cc8);
                if (w.Stone != null)
                {
                    w.Stone.Put(gap / 2, (high - Size) / 2 + 1, Size, Size);
                    w.Stone.color = ToUnity.Color(mirror.Looks[w.Section.Dye]);
                }
                w.Under.enabled = on && words.Count > 1;
                w.Under.Put(gap / 2 - 12, high - 9, w.Wide + 24, 10);
                if (on)
                    row.Reach(x, x + w.Wide, !fresh);
                x += w.Wide + gap;
            }
        }
    }
}
