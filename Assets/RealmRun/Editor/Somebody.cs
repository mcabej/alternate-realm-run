using System.Collections.Generic;
using System.Linq;

namespace RealmRun
{
    /// <summary>Everybody there is, for the tools that look at one of them.</summary>
    static class Somebody
    {
        public static IEnumerable<PersonRole> Hostile =>
            Realms.All.SelectMany(r => r.Everybody).Select(c => c.Role).OfType<PersonRole>().Distinct();

        public static PersonRole Called(string name) => LineUp.All.Concat(Hostile).Append(Roles.Hero).First(r => r.Name == name);
    }
}
