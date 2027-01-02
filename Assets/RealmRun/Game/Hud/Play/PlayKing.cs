using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace RealmRun
{
    /// <summary>The king you fight: his face, his name, his health, his guard and his stage.</summary>
    sealed class PlayKing : PlayPart
    {
        readonly Image face;
        readonly Text title,
            stage;
        readonly Forged health,
            guard;
        readonly Image best; // a notch in his health, where you got him down to at your best
        Foe shown;
        int shownStage = -1;
        float was; // his health a moment ago

        public PlayKing(Session session, Transform parent)
            : base(session, Ui.Group("King bars", parent).Row(64, 62))
        {
            var frame = Ui.Portrait("King face", Body, out face);
            frame.Light = Ui.Red;
            frame.Bright = 0.8f;
            var corner = frame.rectTransform;
            corner.anchorMin = corner.anchorMax = corner.pivot = Vector2.one;
            corner.sizeDelta = new Vector2(62, 62);
            corner.anchoredPosition = Vector2.zero;
            title = Ui.Title("King", Body, 24, Ui.White).Row(-3, 28, 4, 68);
            stage = Ui.Words("Stage", Body, 14, Ui.Ink, true, TextAnchor.UpperRight).Row(5, 20, 0, 72).Lift();
            health = Ui.Track("Health", Body, Ui.Red, 3).Row(26, 19, 0, 66);
            best = Ui.Block("Best", health.transform, Ui.Gold);
            best.gameObject.AddComponent<Outline>().effectColor = Ui.Paper;
            best.rectTransform.sizeDelta = new Vector2(4, -2);
            best.rectTransform.localRotation = Quaternion.Euler(0, 0, -18); // bars lean
            guard = Ui.Track("Guard", Body, Ui.Gold).Row(48, 11, 0, 72);
        }

        Foe King => Run.Fight?.Boss;
        protected override bool Now => (Running || Fallen) && King != null;

        public override void Renew()
        {
            shownStage = -1;
            float left = (Reach.All - Session.Furthest) / (float)(Reach.All - Reach.King);
            Ui.On(best, left > 0 && left < 1);
            best.rectTransform.anchorMin = new Vector2(left, 0);
            best.rectTransform.anchorMax = new Vector2(left, 1);
            var ahead = Run.Course.Items.OfType<Arena>().LastOrDefault(a => a.Boss)?.Foes[0];
            if (ahead == null)
                return;
            title.text = "The " + ahead.Name;
            face.sprite = Ui.FaceOf(ahead.Face);
        }

        protected override void Show(float dt)
        {
            var king = King;
            if (king != shown)
            {
                shown = king;
                was = 1;
            }
            float left = (float)(king.Hp / king.MaxHp);
            was = left > was ? left : Mathf.MoveTowards(was, left, dt * 0.25f);
            health.Part = left;
            health.Was = was;
            guard.Part = (float)(king.Guard / king.MaxGuard);
            if (king.Stage == shownStage)
                return;
            shownStage = king.Stage;
            stage.text = $"Stage {king.Stage + 1} of {king.Stages}";
        }
    }
}
