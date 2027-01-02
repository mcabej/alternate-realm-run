using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RealmRun
{
    /// <summary>How far he is, with a stone on the bar for every fight ahead. The big one is the king.</summary>
    sealed class PlayDistance : PlayPart
    {
        sealed class Mark
        {
            public Image Stone;
            public double At;
        }

        readonly Forged bar;
        readonly Arrow best; // points at where you got to at your best
        readonly List<Mark> marks = new List<Mark>();

        public PlayDistance(Session session, Transform parent)
            : base(session, Ui.Group("Run bars", parent).Row(64, 12))
        {
            bar = Ui.Track("Distance", Body, Ui.Ink).Row(1, 10);
            best = Ui.Arrow("Best", Body, Ui.Gold);
            best.Bare = true;
            best.Way = 'u';
            best.transform.localScale = Vector3.one * 0.45f;
        }

        protected override bool Now => (Running || Fallen) && Run.Fight?.Boss == null;

        public override void Renew()
        {
            float furthest = Session.Furthest / (float)Reach.King;
            Ui.On(best, furthest > 0 && furthest < 1);
            best.rectTransform.anchorMin = best.rectTransform.anchorMax = new Vector2(Mathf.Lerp(0.02f, 0.98f, furthest), 0);
            best.rectTransform.anchoredPosition = new Vector2(0, -8);
            var course = Run.Course;
            int n = 0;
            foreach (var i in course.Items)
                if (i is Arena arena)
                {
                    if (n == marks.Count)
                        marks.Add(MakeMark());
                    var m = marks[n++];
                    m.At = i.D;
                    float size = arena.Boss ? 14 : 9;
                    var t = m.Stone.rectTransform;
                    t.anchorMin = t.anchorMax = new Vector2(Mathf.Lerp(0.02f, 0.98f, (float)(i.D / course.End)), 0.5f);
                    t.sizeDelta = new Vector2(size, size);
                    t.anchoredPosition = arena.Boss ? new Vector2(-9, 0) : Vector2.zero;
                }
            for (int i = 0; i < marks.Count; i++)
                Ui.On(marks[i].Stone, i < n);
        }

        Mark MakeMark()
        {
            var made = new Mark { Stone = Ui.Block("Fight", Body, Ui.Ink) };
            made.Stone.transform.localRotation = Quaternion.Euler(0, 0, 45);
            made.Stone.gameObject.AddComponent<Outline>().effectColor = Ui.Paper;
            return made;
        }

        protected override void Show(float dt)
        {
            double at = Run.You.D,
                end = Run.Course.End;
            bar.Part = (float)(at / end);
            bar.Light = Session.Defeat?.Record == true ? Ui.Gold : Ui.Ink;
            foreach (var m in marks)
                m.Stone.color =
                    at > m.At - 0.5 ? Ui.Blade
                    : m.At >= end ? Ui.Red
                    : Ui.Ink;
        }
    }
}
