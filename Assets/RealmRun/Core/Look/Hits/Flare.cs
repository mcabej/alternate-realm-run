namespace RealmRun
{
    /// <summary>The light a hit throws on the stone and on everybody near it. It never covers the screen.</summary>
    sealed class Flare
    {
        const double Calm = 0.4; // seconds. One that comes sooner after another is dimmer, so nothing strobes

        Vec at;
        double age = 9,
            lasts = 1,
            bright,
            reach,
            along;
        int color;

        public void Clear() => age = 9;

        public void Burn(Vec at, double light, double reach, double along, int color)
        {
            if (light <= 0 || age == 0 && bright > light)
                return;
            bright = light * (age > 0 && age < Calm && light < 2 ? 0.6 : 1);
            this.at = at;
            this.reach = reach;
            this.along = along;
            this.color = color;
            lasts = 0.16 + light * 0.1;
            age = 0;
        }

        public void Draw(Pen pen, FrameTime time)
        {
            double t = age / lasts;
            age += time.Tick > 0 ? time.Real : time.Real * 0.4;
            if (t >= 1)
                return;
            at.Z -= along * time.Tick;
            pen.Shine(at, reach, color, bright * (1 - t) * (1 - t));
        }
    }
}
