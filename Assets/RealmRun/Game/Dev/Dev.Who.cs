#if UNITY_EDITOR || REALMRUN_STAGING
using System;
using System.Collections.Generic;

namespace RealmRun
{
    // Who you are: the hero, or one of the line-up
    sealed partial class Dev
    {
        /// <summary>Who runs: the hero, or one of the line-up.</summary>
        public PersonRole Who { get; private set; } = Roles.Hero;

        void WhoPart()
        {
            Head("Who you are");
            var people = new List<PersonRole>(LineUp.All);
            people.Insert(0, Roles.Hero);
            for (int i = 0; i < people.Count; i += 4)
            {
                var row = Row(46);
                for (int k = i; k < Math.Min(i + 4, people.Count); k++)
                {
                    var one = people[k];
                    Chip(row, one.Name.Replace("Cast/", ""), () => Who = one, () => Who == one);
                }
            }
        }
    }
}
#endif
