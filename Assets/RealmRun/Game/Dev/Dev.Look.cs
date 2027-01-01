#if UNITY_EDITOR || REALMRUN_STAGING
namespace RealmRun
{
    // The light, and clean pictures
    sealed partial class Dev
    {
        void LookPart()
        {
            Head("Look");
            var light = Row(46);
            Chip(light, "New light", () => OldLight = false, () => !OldLight);
            Chip(light, "Old light", () => OldLight = true, () => OldLight);
            Chip(
                Row(46),
                "Hide everything on the screen",
                () =>
                {
                    if (!Playing)
                        return;
                    bare = true;
                    Close();
                },
                () => bare,
                () => Playing
            );
            Ui.Words("How back", list, 14, Ui.Soft, text: "For clean pictures, in a run. Tap the spot where DEV was to get it all back.");
        }
    }
}
#endif
