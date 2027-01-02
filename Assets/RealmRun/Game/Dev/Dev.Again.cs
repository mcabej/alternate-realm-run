#if UNITY_EDITOR || REALMRUN_STAGING
using UnityEngine;

namespace RealmRun
{
    // Starting over
    sealed partial class Dev
    {
        void AgainPart()
        {
            Head("Start over");
            Chip(Row(46), "Show the hints again", () => Save.known.Clear(), () => Save.known.Count == 0);
            var wipe = Chip(
                Row(46),
                "",
                () =>
                {
                    if (sure)
                        Wipe();
                    else
                        sure = true;
                }
            );
            rows.Add(() => wipe.text = sure ? "Tap again to lose it all" : "Be a brand new player");
            Ui.Words("Apart", list, 14, Ui.Soft, text: "This copy has a save of its own. Your real progress is not touched.");
        }

        void Wipe()
        {
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(new SaveData()), Save);
            Save.Repair();
            session.Home.Mirror.Anew();
            undying = weak = quiet = OldLight = false;
            Rouse();
            lives = 0;
            pace = 1;
            Close();
            session.ShowMenu();
        }
    }
}
#endif
