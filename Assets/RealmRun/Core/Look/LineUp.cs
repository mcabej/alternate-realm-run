using System;

namespace RealmRun
{
    /// <summary>Those the hero can look like.</summary>
    public static class LineUp
    {
        public static readonly PersonRole[] All = Array.ConvertAll(
            new[] { "Ivory", "Knight", "Giant", "Frost", "Ember", "Night" },
            name => new PersonRole("Cast/" + name, 1, Finish.Ice, null, face: 0.50)
        );
    }
}
