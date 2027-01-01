#if UNITY_EDITOR || REALMRUN_STAGING
namespace RealmRun
{
    // Slower, or one frame at a time
    sealed partial class Dev
    {
        void TimePart()
        {
            Head("Time");
            var paces = Row(46);
            foreach (var (name, k) in new[] { ("Normal", 1.0), ("1/2", 0.5), ("1/4", 0.25), ("1/10", 0.1) })
            {
                double to = k;
                Chip(paces, name, () => pace = to, () => pace == to);
            }
            Chip(
                Row(46),
                "Freeze, then step frame by frame",
                () =>
                {
                    if (!Playing)
                        return;
                    frozen = true;
                    steps = 0;
                    Close();
                },
                () => frozen,
                () => Playing
            );
        }
    }
}
#endif
