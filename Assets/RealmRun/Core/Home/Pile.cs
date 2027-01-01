using System;
using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>Everything you can hold an amount of. The save keeps these names, so never change one.</summary>
    public static class Goods
    {
        public const string Coins = "Coins";
    }

    /// <summary>How many you have of each thing.</summary>
    [Serializable]
    public sealed class Pile
    {
        [Serializable]
        public sealed class Heap
        {
            public string name;
            public int count;
        }

        public List<Heap> all = new List<Heap>();

        public int Of(string name)
        {
            foreach (var h in all)
                if (h.name == name)
                    return h.count;
            return 0;
        }

        public void Set(string name, int count)
        {
            var h = all.Find(x => x.name == name);
            if (h == null)
                all.Add(h = new Heap { name = name });
            h.count = Math.Max(0, count);
        }

        public void Add(string name, int more) => Set(name, (int)Math.Min(int.MaxValue, (long)Of(name) + more));

        /// <summary>Takes that many, or nothing at all if there are not enough.</summary>
        public bool Take(string name, int count)
        {
            int have = Of(name);
            if (count < 0 || have < count)
                return false;
            if (count > 0)
                Set(name, have - count);
            return true;
        }

        public void Repair()
        {
            if (all == null)
                all = new List<Heap>();
            var names = new HashSet<string>();
            all.RemoveAll(h => h == null || string.IsNullOrEmpty(h.name) || !names.Add(h.name));
            foreach (var h in all)
                h.count = Math.Max(0, h.count);
        }
    }
}
