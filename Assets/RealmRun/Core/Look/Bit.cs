namespace RealmRun
{
    /// <summary>A small piece that flies through the air until its time is up.</summary>
    sealed class Bit
    {
        // D: metres down the hall. R: how far it has turned. V: how fast each of them changes. T: seconds left. Low: where it comes to rest
        public double X,
            Y,
            D,
            W,
            H,
            L,
            Vx,
            Vy,
            Vd,
            R,
            Vr,
            T,
            Low;
        public int Color;
        public Part Part;
    }
}
