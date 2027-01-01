#if UNITY_EDITOR || REALMRUN_STAGING
using System;
using System.Collections.Generic;

namespace RealmRun
{
    // Who you are: the hero, or one of the line-up
    sealed partial class Dev
    {
        /// <summary>Who runs: the hero, or one of the line-up in Models/Cast.</summary>
        public string Who { get; private set; } = nameof(Role.Hero);
        static readonly string[] cast = { "Ivory", "Knight", "Giant", "Frost", "Ember", "Night" };

        void WhoPart()
        {
            Head("Who you are");
            var people = new List<string>(cast);
            people.Insert(0, nameof(Role.Hero));
            for (int i = 0; i < people.Count; i += 4)
            {
                var row = Row(46);
                for (int k = i; k < Math.Min(i + 4, people.Count); k++)
                {
                    string n = people[k],
                        model = k == 0 ? n : "Cast/" + n;
                    Chip(row, n, () => Who = model, () => Who == model);
                }
            }
        }
    }
}
#endif
