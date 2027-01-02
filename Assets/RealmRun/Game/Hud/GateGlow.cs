using UnityEngine;
using UnityEngine.UI;

namespace RealmRun
{
    /// <summary>The light of the gate on all that is flat: the main buttons burn in its colour, and it washes over the screen as he goes through.</summary>
    sealed class GateGlow
    {
        const float Fading = 0.6f; // seconds
        readonly Stage stage;
        readonly Session session;
        readonly GateRoom room;
        readonly Image wash;
        Page before;
        float blaze;

        /// <summary>Make it after everything it has to wash over.</summary>
        public GateGlow(Stage stage, Session session, GateRoom room)
        {
            this.stage = stage;
            this.session = session;
            this.room = room;
            wash = Ui.Block("Through the gate", stage.Area, Ui.Clear).Fill();
        }

        public void Frame(float dt)
        {
            if (session.Page == Page.Playing && before != Page.Playing)
                blaze = 1;
            before = session.Page;
            blaze = Mathf.Max(0, blaze - dt / Fading);
            var light = session.Run != null ? GateRoom.ColorOf(session.Run.Tier) : room.Light;
            stage.Light = light;
            var glow = Color.Lerp(light, Color.white, 0.45f);
            glow.a = Mathf.Max(Mathf.InverseLerp(0.75f, 1, room.Going), blaze * blaze);
            wash.color = glow;
            Ui.On(wash, glow.a > 0);
        }
    }
}
