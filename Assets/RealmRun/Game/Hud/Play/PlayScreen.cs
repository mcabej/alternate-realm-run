using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace RealmRun
{
    /// <summary>What lies over a run and a fight. Each part shows itself when it is time.</summary>
    sealed class PlayScreen
    {
        readonly Stage stage;
        readonly Session session;
        readonly Image shade;
        readonly RectTransform top;
        readonly PlayPart[] parts;

        public PlayScreen(Stage stage, Session session, Sprite you)
        {
            this.stage = stage;
            this.session = session;
            shade = Ui.Picture("Top shade", stage.Area, Ui.Hex(0x0d1122, 0.75f), Skin.Fade).Row(0, 190);
            shade.transform.localScale = new Vector3(1, -1, 1);
            shade.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            // three layers: behind it all, in the corners clear of the phone's own edges, and over them
            var behind = Ui.Group("Behind", stage.Area).Fill();
            top = Ui.Group("Play", stage.Area);
            var over = Ui.Group("Over", stage.Area).Fill();
            parts = new PlayPart[]
            {
                new PlayHurt(session, behind),
                new PlayLives(session, top, you),
                new PlayStop(session, top),
                new PlayDistance(session, top),
                new PlayKing(session, top),
                new PlayTally(session, top),
                new PlayChoices(session, over),
                new PlayCombos(session, over),
                new PlayWords(session, over),
            };
        }

        public void Fit()
        {
            top.Fill(16, stage.Top, 16);
            foreach (var part in parts)
                part.Fit(stage);
        }

        public void Renew()
        {
            if (session.Page != Page.Playing)
                return;
            foreach (var part in parts)
                part.Renew();
        }

        public void Frame(float dt)
        {
            Ui.On(shade, session.Page == Page.Playing || session.Defeat != null);
            foreach (var part in parts)
                part.Frame(dt);
        }

        /// <summary>Whether a button is under this spot, in pixels.</summary>
        public bool Covers(Vector2 at) => parts.Any(part => part.Covers(at));
    }
}
