using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RealmRun
{
    /// <summary>A list of slides. What stands at the end he leans to is lit.</summary>
    sealed class SlideDrawer : Drawer
    {
        const float Least = 46,
            Most = 56; // how high one is

        sealed class Line
        {
            public Slide Slide;
            public SlideBar Bar;
            public Text Low,
                Most;
        }

        readonly List<Line> lines = new List<Line>();
        readonly RectTransform content;

        public SlideDrawer(Mirror mirror, string name, IReadOnlyList<Slide> slides, Transform parent)
            : base(mirror, name, parent)
        {
            var window = Ui.Block("Slides", Box, Ui.Clear).Fill();
            window.raycastTarget = true;
            window.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int(0, 12);
            content = Ui.Group("List", window.transform);
            var s = window.gameObject.AddComponent<ScrollRect>();
            content.Row(0, 0);
            s.content = content;
            s.viewport = window.rectTransform;
            s.horizontal = false;
            s.scrollSensitivity = 30;
            foreach (var slide in slides)
                lines.Add(Make(slide));
        }

        Line Make(Slide slide)
        {
            var bar = Ui.Group(slide.Id, content).gameObject.AddComponent<SlideBar>();
            var line = new Line { Slide = slide, Bar = bar };
            Ui.Words("Name", bar.transform, 16, Ui.White, true, TextAnchor.UpperCenter, slide.Name).Row(1, 20);
            line.Low = Ui.Words("Low", bar.transform, 14, Ui.Soft, false, TextAnchor.UpperLeft, slide.Low).Row(3, 18, 10);
            line.Most = Ui.Words("High", bar.transform, 14, Ui.Soft, false, TextAnchor.UpperRight, slide.High).Row(3, 18, 0, 10);
            bar.Moved = to =>
            {
                Mirror.Drag(slide, to);
                Light(line, to);
            };
            bar.LetGo = Mirror.LetGo;
            return line;
        }

        static void Light(Line l, int at)
        {
            Color faint = Ui.Hex(0x8b97bf);
            l.Low.color = Color.Lerp(faint, Ui.Blade, -at / 60f);
            l.Most.color = Color.Lerp(faint, Ui.Blade, at / 60f);
        }

        public override void Fit(float high)
        {
            float tall = Least;
            while (tall < Most && (high / tall % 1 < 0.35f || high / tall % 1 > 0.8f)) // the last one in sight is cut off, so you see that there are more
                tall++;
            for (int i = 0; i < lines.Count; i++)
                lines[i].Bar.Row(4 + i * tall, tall, 12, 12);
            content.sizeDelta = new Vector2(0, lines.Count * tall + 8);
        }

        public override void Show(bool fresh)
        {
            if (fresh)
                content.anchoredPosition = Vector2.zero;
            foreach (var l in lines)
            {
                l.Bar.Value = Mirror.Looks[l.Slide];
                Light(l, l.Bar.Value);
                if (fresh)
                    l.Bar.Settle();
            }
        }
    }
}
