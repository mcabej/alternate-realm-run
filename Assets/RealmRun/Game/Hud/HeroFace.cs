using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RealmRun
{
    /// <summary>The face of whoever you run as, on every picture that shows it.</summary>
    sealed class HeroFace
    {
        readonly List<Image> pictures = new List<Image>();
        public Sprite Now { get; private set; } = Ui.FaceOf(Roles.Hero.Name);

        /// <summary>From now on this picture is his.</summary>
        public void Put(Image picture)
        {
            picture.sprite = Now;
            pictures.Add(picture);
        }

        public void Wear(PersonRole who)
        {
            var face = Ui.FaceOf(who.Name);
            if (face == null)
                return;
            Now = face;
            foreach (var picture in pictures)
                picture.sprite = face;
        }
    }
}
