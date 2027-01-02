using System;

namespace RealmRun
{
    /// <summary>How one kind of Item is drawn.</summary>
    abstract class ItemLook
    {
        internal abstract Type Of { get; }

        internal abstract void Draw(Cast cast, Pen pen, Run s, Item i);

        /// <summary>What it throws up this frame, such as dust where it lands, and how that shakes the camera. Not asked while he is drawn as a Duellist.</summary>
        internal abstract void Stir(Cast cast, Debris debris, CameraWork camera, Run s, Item i);

        /// <summary>How he fights if he is a real fighter in a duel, which is then drawn instead. Null if he is not in one.</summary>
        internal abstract Duellist InDuel(Mob man);

        /// <summary>It is a trap, and it has just gone off.</summary>
        internal abstract void Sprung(Debris debris, CameraWork camera, GameEvent e);
    }

    /// <summary>Write one of these for each kind of Item. The same one draws all of them in every run, so whatever it has to remember of one is his Stance in the Cast.</summary>
    abstract class ItemLook<T> : ItemLook
        where T : Item
    {
        internal sealed override Type Of => typeof(T);

        internal sealed override void Draw(Cast cast, Pen pen, Run s, Item i) => Draw(cast, pen, s, (T)i);

        internal sealed override void Stir(Cast cast, Debris debris, CameraWork camera, Run s, Item i) =>
            Stir(cast, debris, camera, s, (T)i);

        internal sealed override void Sprung(Debris debris, CameraWork camera, GameEvent e) => Sprung(debris, camera, (T)e.Item, e);

        internal sealed override Duellist InDuel(Mob man) => InDuel((T)(Item)man);

        protected abstract void Draw(Cast cast, Pen pen, Run s, T i);

        protected virtual void Stir(Cast cast, Debris debris, CameraWork camera, Run s, T i) { }

        protected virtual void Sprung(Debris debris, CameraWork camera, T trap, GameEvent e) { }

        protected virtual Duellist InDuel(T i) => null;
    }
}
