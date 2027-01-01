using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>Figures of one kind, used again every frame.</summary>
    sealed class Figures<T>
        where T : Figure, new()
    {
        readonly List<T> all = new List<T>();
        int used;

        /// <summary>One that nobody has had this frame.</summary>
        public T Next()
        {
            if (used == all.Count)
                all.Add(new T());
            var f = all[used++];
            f.Clear();
            return f;
        }

        /// <summary>A new frame: all of them are free again.</summary>
        public void Free() => used = 0;
    }
}
