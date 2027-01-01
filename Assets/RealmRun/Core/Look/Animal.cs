namespace RealmRun
{
    /// <summary>A figure with a skeleton of its own kind, that Beast bends.</summary>
    public sealed class Animal : Figure
    {
        public Vec Watches; // which way it turns its head, whatever its body does. The longer, up to 1, the more of it

        internal override void Clear()
        {
            base.Clear();
            Watches = default;
        }
    }
}
