namespace RealmRun
{
    /// <summary>The light a hit throws on the stone and on everybody near it. It never covers the screen.</summary>
    sealed class Flare
    {
        // One that comes within so many seconds of another is dimmer, so nothing strobes, unless it is so many times as strong
        const double Calm = 0.4,
            Heavier = 1.15;

        Vec at;
        double age = 9,
            lasts = 1,
            bright,
            full, // what it would have been without another before it
            reach,
            along;
        int color;

        public void Clear() => age = 9;

        double Left => age < lasts ? bright * (1 - age / lasts) * (1 - age / lasts) : 0;

        /// <summary>Of two lights you see the brightest.</summary>
        public void Burn(Vec at, double light, double reach, double along, int color)
        {
            double comes = light * (age > 0 && age < Calm && light <= full * Heavier ? 0.6 : 1);
            if (comes <= Left)
                return;
            bright = comes;
            full = light;
            this.at = at;
            this.reach = reach;
            this.along = along;
            this.color = color;
            lasts = 0.16 + light * 0.1;
            age = 0;
        }

        public void Draw(Pen pen, FrameTime time)
        {
            double left = Left;
            age += time.Tick > 0 ? time.Real : time.Real * 0.4;
            if (left <= 0)
                return;
            at.Z -= along * time.Tick;
            pen.Shine(at, reach, color, left);
        }
    }
}
