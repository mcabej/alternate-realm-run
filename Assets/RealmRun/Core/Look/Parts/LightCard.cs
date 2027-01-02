namespace RealmRun
{
    /// <summary>The pictures Light.shader can draw, numbered as its _Kind.</summary>
    public enum LightKind
    {
        Slash,
        Wave,
        Glint,
        Burst,
        Ring,
        Reticle,
        Sigil,
        Strip,
        Alert,
        Bar,
        Puff,
        Veil,
        Sky,
        Streak,
        Halo = 15,
        Rend,
        Pull,
        Shade,
        Sun,
        Sheath,
        Jet,
    }

    /// <summary>A flat picture made of light.</summary>
    public sealed class LightCard : Part
    {
        public readonly LightKind Kind;
        public readonly int Order;
        public readonly bool FacesYou;

        /// <param name="order">A higher one is drawn over a lower one.</param>
        /// <param name="facesYou">However it is put down, it turns to the camera.</param>
        public LightCard(LightKind kind, int order, bool facesYou = false)
            : base(kind.ToString())
        {
            Kind = kind;
            Order = order;
            FacesYou = facesYou;
        }
    }
}
