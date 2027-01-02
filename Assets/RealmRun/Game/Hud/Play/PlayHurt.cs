using UnityEngine;
using UnityEngine.UI;

namespace RealmRun
{
    /// <summary>The red round the edges: a flash when he is hit, and a slow beat on his last life.</summary>
    sealed class PlayHurt : PlayPart
    {
        readonly Image edges;

        public PlayHurt(Session session, Transform parent)
            : base(session, Ui.Group("Hurt", parent).Fill())
        {
            edges = Ui.Picture("Flash", Body, Ui.Red, Skin.Haze).Fill();
        }

        // a flash goes on fading when the run is over
        protected override bool Now => true;

        protected override void Show(float dt)
        {
            bool last = Running && Run.Active && Run.Health.Lives == 1;
            edges.color = Ui.Hex(
                0xf0463a,
                Mathf.Max((float)Session.RedFlash * 0.9f, last ? 0.24f + 0.06f * Mathf.Sin(Time.unscaledTime * 5) : 0)
            );
        }
    }
}
