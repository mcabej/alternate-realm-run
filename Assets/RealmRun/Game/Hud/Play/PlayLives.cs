using System.Collections.Generic;
using UnityEngine;

namespace RealmRun
{
    /// <summary>His face and the lives he has left.</summary>
    sealed class PlayLives : PlayPart
    {
        readonly Forged face;
        readonly Transform row;
        readonly List<Forged> hearts = new List<Forged>();
        int shownLeft = -1,
            shownMost = -1;
        float lost;

        public PlayLives(Session session, Transform parent, HeroFace hero)
            : base(session, Ui.Group("His lives", parent).Fill())
        {
            face = Ui.Portrait("Hero face", Body, out var picture).Put(0, 0, 54, 54);
            hero.Put(picture);
            row = Ui.Group("Lives", Body).Put(63, 1, 200, 26);
        }

        protected override bool Now => Running;

        public override void Renew() => shownLeft = -1;

        protected override void Show(float dt)
        {
            var health = Run.Health;
            if (health.Lives != shownLeft || health.Max != shownMost)
                Count(health.Lives, health.Max);
            Pop(dt);
        }

        void Count(int left, int most)
        {
            if (left < shownLeft)
                lost = 1;
            shownLeft = left;
            shownMost = most;
            while (hearts.Count < most)
            {
                var heart = Ui.Life("Life", row).Put(hearts.Count * 28, 0, 26, 26);
                heart.rectTransform.pivot = Vector2.one / 2;
                heart.rectTransform.anchoredPosition += new Vector2(13, -13);
                heart.Bright = 0.7f;
                hearts.Add(heart);
            }
            for (int i = 0; i < hearts.Count; i++)
            {
                Ui.On(hearts[i], i < most);
                hearts[i].Part = i < left ? 1 : 0;
            }
            face.Light = left == 1 ? Ui.Red : Ui.Blade;
            face.Bright = left == 1 ? 1 : 0.35f;
        }

        // The one just lost swells as it goes out, and the last one left beats
        void Pop(float dt)
        {
            lost = Mathf.Max(0, lost - dt * 3);
            for (int i = 0; i < hearts.Count; i++)
                hearts[i].transform.localScale =
                    Vector3.one
                    * (
                        i == shownLeft ? 1 + lost * 0.6f
                        : i == 0 && shownLeft == 1 ? 1.06f + 0.1f * Mathf.Sin(Time.unscaledTime * 10)
                        : 1
                    );
        }
    }
}
