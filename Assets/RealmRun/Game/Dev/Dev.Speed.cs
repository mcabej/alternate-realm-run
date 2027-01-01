#if UNITY_EDITOR || REALMRUN_STAGING
using System;
using UnityEngine;

namespace RealmRun
{
    // How fast it runs
    sealed partial class Dev
    {
        void SpeedPart()
        {
            Head("Speed");
            Switch("Show it while you play", "Frames a second, and the slowest one", () => counting, on => counting = on);
            var found = Ui.Words("Found", list, 15, Ui.Ink);
            rows.Add(() => found.text = Found());
            Chip(Row(46), "Measure again", () => Array.Clear(places, 0, places.Length));
        }

        struct Place
        {
            public int Frames,
                Slow;
            public float Time,
                Worst;
        }

        static readonly string[] names = { "On the run", "Fights", "The king" };
        readonly Place[] places = new Place[3];
        bool counted;
        int recent;
        float since,
            slowest,
            top;

        void Count(bool stopped)
        {
            float took = Time.unscaledDeltaTime;
            bool on = Playing && !stopped && !session.Paused && Run.Active,
                whole = on && counted && took < 0.5f;
            counted = on; // a longer one is the browser being away
            if (whole)
            {
                ref var p = ref places[
                    Run.Fight == null ? 0
                    : Run.Fight.Boss != null ? 2
                    : 1
                ];
                p.Frames++;
                p.Time += took;
                p.Worst = Mathf.Max(p.Worst, took);
                if (took > 1 / 40f)
                    p.Slow++;
            }
            bool seen = counting && Playing && !session.Paused;
            if (speed.enabled != seen)
                speed.enabled = seen;
            recent++;
            since += took;
            slowest = Mathf.Max(slowest, took);
            if (since < 0.5f)
                return;
            if (seen)
                speed.text = $"{recent / since:0} fps\n{slowest * 1000:0} ms";
            recent = 0;
            since = slowest = 0;
        }

        string Found()
        {
            string s = "";
            for (int i = 0; i < places.Length; i++)
            {
                var p = places[i];
                s +=
                    (i > 0 ? "\n" : "")
                    + names[i]
                    + ": "
                    + (
                        p.Frames < 30
                            ? "not played yet"
                            : $"{p.Frames / p.Time:0} fps, slowest {p.Worst * 1000:0} ms, {100f * p.Slow / p.Frames:0.#}% slow"
                    );
            }
            return s;
        }
    }
}
#endif
