using System;
using System.Collections.Generic;
using System.Linq;

namespace RealmRun
{
    /// <summary>A look for some kinds of Item, one for each.</summary>
    sealed class ItemLooks
    {
        readonly Dictionary<Type, ItemLook> looks;

        public ItemLooks(params ItemLook[] looks)
        {
            this.looks = looks.ToDictionary(l => l.Of);
        }

        /// <summary>How this kind of Item is drawn, or null if that is not in here.</summary>
        public ItemLook For(Type kind) => looks.TryGetValue(kind, out var look) ? look : null;
    }
}
