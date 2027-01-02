using UnityEngine;
using UnityEngine.UI;

namespace RealmRun
{
    /// <summary>The red round the edges: a flash when he is hit, on the side it came from, and a slow beat on his last life.</summary>
    sealed class PlayHurt : PlayPart
    {
        readonly Image edges,
            left,
            right;

        public PlayHurt(Session session, Transform parent)
            : base(session, Ui.Group("Hurt", parent).Fill())
        {
            edges = Ui.Picture("Flash", Body, Ui.Red, Skin.Haze).Fill();
            left = Ui.Picture("Left", Body, Ui.Red, Skin.HazeLeft).Fill();
            right = Ui.Picture("Right", Body, Ui.Red, Skin.HazeLeft).Fill();
            right.transform.localScale = new Vector3(-1, 1, 1);
        }

        // a flash goes on fading when the run is over
        protected override bool Now => true;

        protected override void Show(float dt)
        {
            float flash = (float)Session.RedFlash,
                round = 0;
            if (Session.HurtFrom is double from)
            {
                // the other side stays clear, so you can still see who is next
                left.color = Ui.Hex(0xf0463a, flash * 0.65f * Mathf.InverseLerp(0.6f, -0.6f, (float)from));
                right.color = Ui.Hex(0xf0463a, flash * 0.65f * Mathf.InverseLerp(-0.6f, 0.6f, (float)from));
            }
            else
            {
                round = flash * 0.9f;
                left.color = right.color = Color.clear;
            }
            bool last = Running && Run.Active && Run.Health.Lives == 1;
            edges.color = Ui.Hex(0xf0463a, Mathf.Max(round, last ? 0.24f + 0.06f * Mathf.Sin(Time.unscaledTime * 5) : 0));
        }
    }
}
