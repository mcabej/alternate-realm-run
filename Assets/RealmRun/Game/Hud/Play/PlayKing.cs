using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace RealmRun
{
    /// <summary>The king you fight: his name, his health, his guard and his stage.</summary>
    sealed class PlayKing : PlayPart
    {
        const float At = 50,
            HealthAt = 26,
            HealthTall = 19;

        /// <summary>How far below the top of the play screen his health ends, which is all that stays up once you fell.</summary>
        public const float HealthEnd = At + HealthAt + HealthTall;

        readonly Text title,
            stage;
        readonly Forged health,
            guard;
        readonly Image best; // a notch in his health, where you got him down to at your best
        Foe shown;
        int shownStage = -1;
        float was; // his health a moment ago

        public PlayKing(Session session, Transform parent)
            : base(session, Ui.Group("King bars", parent).Row(At, 54))
        {
            title = Ui.Title("King", Body, 24, Ui.White).Row(-3, 28, 4);
            stage = Ui.Words("Stage", Body, 14, Ui.Ink, true, TextAnchor.UpperRight).Row(5, 20).Lift();
            health = Ui.Track("Health", Body, Ui.Red, 3).Row(HealthAt, HealthTall);
            best = Ui.Block("Best", health.transform, Ui.Gold);
            best.gameObject.AddComponent<Outline>().effectColor = Ui.Paper;
            best.rectTransform.sizeDelta = new Vector2(4, -2);
            best.rectTransform.localRotation = Quaternion.Euler(0, 0, -18); // bars lean
            guard = Ui.Track("Guard", Body, Ui.Gold).Row(48, 11);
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
            if (ahead != null)
                title.text = "The " + ahead.Name;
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
            Ui.On(guard, Running);
            guard.Part = (float)(king.Guard / king.MaxGuard);
            if (king.Stage == shownStage)
                return;
            shownStage = king.Stage;
            stage.text = $"Stage {king.Stage + 1} of {king.Stages}";
        }
    }
}
