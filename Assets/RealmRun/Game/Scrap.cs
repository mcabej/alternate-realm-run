using UnityEngine;

namespace RealmRun
{
    /// <summary>Throws away what was made, in the game and also in a tool of the editor, where no frame ends and so nothing would ever go by itself.</summary>
    static class Scrap
    {
        public static void Throw(Object made)
        {
            if (Application.isPlaying)
                Object.Destroy(made);
            else
                Object.DestroyImmediate(made);
        }
    }
}
