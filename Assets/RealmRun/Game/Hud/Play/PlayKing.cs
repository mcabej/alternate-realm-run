using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace RealmRun
{
    /// <summary>The king you fight: his name, his health, his guard and his stage.</summary>
    sealed class PlayKing : PlayPart
    {
        readonly Text title,
            stage;
        readonly Forged health,
            guard;
        Foe shown;
        int shownStage = -1;
        float was; // his health a moment ago

        public PlayKing(Session session, Transform parent)
            : base(session, Ui.Group("King bars", parent).Row(50, 54))
        {
            title = Ui.Title("King", Body, 24, Ui.White).Row(-3, 28, 4);
            stage = Ui.Words("Stage", Body, 14, Ui.Ink, true, TextAnchor.UpperRight).Row(5, 20).Lift();
            health = Ui.Track("Health", Body, Ui.Red, 3).Row(26, 19);
            guard = Ui.Track("Guard", Body, Ui.Gold).Row(48, 11);
        }

        Foe King => Run.Fight?.Boss;
        protected override bool Now => Running && King != null;

        public override void Renew()
        {
            shownStage = -1;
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
            guard.Part = (float)(king.Guard / king.MaxGuard);
            if (king.Stage == shownStage)
                return;
            shownStage = king.Stage;
            stage.text = $"Stage {king.Stage + 1} of {king.Stages}";
        }
    }
}
