using System;

namespace RealmRun
{
    /// <summary>How one kind of Item is drawn.</summary>
    abstract class ItemLook
    {
        internal abstract Type Of { get; }

        internal abstract void Draw(Look look, Run s, Item i);
    }

    /// <summary>Write one of these for each kind of Item. Look has what they share, such as Flat and Stand.</summary>
    abstract class ItemLook<T> : ItemLook
        where T : Item
    {
        internal override Type Of => typeof(T);

        internal override void Draw(Look look, Run s, Item i) => Draw(look, look.Pen, s, (T)i);

        protected abstract void Draw(Look look, Pen pen, Run s, T i);
    }
}
