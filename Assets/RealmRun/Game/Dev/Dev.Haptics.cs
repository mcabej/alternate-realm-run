#if UNITY_EDITOR || REALMRUN_STAGING
namespace RealmRun
{
    // What the phone does in your hand
    sealed partial class Dev
    {
        void HapticsPart()
        {
            Head("Haptics");
            var buzz1 = Row(46);
            Chip(buzz1, "Parry", () => Haptics.Play(Feel.Parry));
            Chip(buzz1, "Perfect", () => Haptics.Play(Feel.PerfectParry));
            Chip(buzz1, "Clash", () => Haptics.Play(Feel.Clash));
            var buzz2 = Row(46);
            Chip(buzz2, "Break", () => Haptics.Play(Feel.Break));
            Chip(buzz2, "Hurt", () => Haptics.Play(Feel.Hurt));
            Chip(buzz2, "Boss", () => Haptics.Play(Feel.Boss));
            var felt = Ui.Words("Felt", list, 14, Ui.Soft);
            rows.Add(() => felt.text = Haptics.Status());
        }
    }
}
#endif
