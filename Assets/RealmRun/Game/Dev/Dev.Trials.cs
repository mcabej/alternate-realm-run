#if UNITY_EDITOR || REALMRUN_STAGING
namespace RealmRun
{
    // What is new and waits for a verdict
    sealed partial class Dev
    {
        void TrialsPart()
        {
            Head("With and without");
            Ui.Words("When", list, 14, Ui.Soft, text: "New and not judged yet. A switch counts from your next run on.");
            foreach (var trial in Trials.All)
                Switch(trial.Name, trial.What, () => trial.On, on => trial.On = on);
        }
    }
}
#endif
