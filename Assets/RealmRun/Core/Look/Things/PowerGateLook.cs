namespace RealmRun
{
    /// <summary>An archway with a veil of light in it, blue on the left and violet on the right.</summary>
    sealed class PowerGateLook : ItemLook<PowerGate>
    {
        protected override void Draw(Look look, Pen pen, Run s, PowerGate gate)
        {
            pen.Home();
            pen.Put(Part.Archway, gate.Side * Edges.Room / 2, 0, -gate.D);
            pen.Put(
                Part.Veil,
                gate.Side * Edges.Room / 2,
                1.9,
                -gate.D,
                Edges.Room - 0.4,
                3.7,
                1,
                0,
                0,
                0,
                gate.Side < 0 ? 0x5a8cff : 0xa066ff,
                0.7
            );
            pen.Box(Palette.ManDark, gate.Side * Edges.Room * 0.97, 2, -gate.D, 0.2, 4, 0.4);
            pen.Box(Palette.ManDark, 0, 2, -gate.D, 0.24, 4, 0.4);
            pen.Box(Palette.ManDark, gate.Side * Edges.Room / 2, 4, -gate.D, Edges.Room, 0.3, 0.4);
            pen.Box(Palette.White, gate.Side * Edges.Room / 2, 0.03, -gate.D, Edges.Room - 0.5, 0.03, 1.2);
        }
    }
}
