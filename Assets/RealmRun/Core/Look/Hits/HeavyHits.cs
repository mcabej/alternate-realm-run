using System;
using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>
    /// Every hit has its own weight, and you see it without the sound: the cut in light, sparks that fly the way the blade went, light on the
    /// stone, and a camera that is knocked that way too.
    /// </summary>
    sealed class HeavyHits : HitStyle
    {
        readonly Pen pen;
        readonly Luck luck;
        readonly Debris debris;
        readonly CameraWork camera;
        readonly Sparks sparks;
        readonly CutLight cut = new CutLight();
        readonly Flare flare = new Flare();
        readonly Wound wound = new Wound();
        Vec went = new Vec(1, 0, 0); // your last cut

        public HeavyHits(Pen pen, Luck luck, Debris debris, CameraWork camera)
        {
            this.pen = pen;
            this.luck = luck;
            this.debris = debris;
            this.camera = camera;
            sparks = new Sparks(luck);
        }

        public override double Reels => wound.Fresh ? wound.Age : -1;
        public override double? HurtFrom => wound.From;

        public override void Clear()
        {
            sparks.Clear();
            cut.Clear();
            flare.Clear();
            wound.Clear();
        }

        public override void Seen(Run s, GameEvent e, char way)
        {
            if (e.Kind == EventKind.Fight)
                camera.Seen(e);
            var weight = Weights.Of(s, e);
            if (weight == null)
                return;
            went = WayOf(way);
            switch (e.Kind)
            {
                case EventKind.Hurt:
                    Hurt(s, weight, e.Item);
                    break;
                case EventKind.Cut:
                    Land(weight, new Vec(e.X, e.Y + 1.25, -e.Z), went, s.You.Speed * 0.85, e.Y);
                    break;
                default:
                    var foe = e.Foe ?? s.Fight?.Foes.Find(o => o.X == e.X && o.Z == e.Z);
                    bool named = e.Kind == EventKind.Stage; // and nothing else
                    double x = named ? foe.X : e.X,
                        y = named ? foe.Y : e.Y,
                        d = s.You.D + (named ? foe.Z : e.Z),
                        size = foe?.Size ?? 1;
                    Land(weight, new Vec(x, y + 1.25 * size, -(d - 0.45 * size)), went, 0, 0);
                    if (e.Kind == EventKind.Stage || weight.Slow > 0)
                        debris.Blast(x, 0, d, 20, 9, 0.2);
                    break;
            }
        }

        // along: how fast it goes on down the hall
        void Land(Weight weight, Vec at, Vec way, double along, double floor)
        {
            sparks.Throw(weight.Sparks, at, way, weight.Fast, weight.Wide, along, floor, weight.Color);
            debris.Splinters(weight.Shards, at, way, weight.Fast * 0.6, along, weight.Chips);
            cut.Cut(at, way, weight.Line, along, weight.Color);
            flare.Burn(at, weight.Light, weight.Reach, along, weight.Color);
            camera.Knock.Hit(way.X * weight.Kick, way.Y * weight.Kick, -way.X * weight.Roll, weight.Zoom);
            if (weight.Shake > 0)
                camera.Shake(weight.Shake);
        }

        // It goes on through you, away from whoever did it
        void Hurt(Run s, Weight weight, Item by)
        {
            wound.Strike(s, by);
            double side = Math.Abs(wound.From) > 0.15 ? -Math.Sign(wound.From) : 1;
            var body = new Vec(s.You.X, s.You.Y + 1.2, -(s.You.D + 0.4));
            Land(weight, body, new Vec(side * 0.86, -0.5, 0), s.Fight == null ? s.You.Speed : 0, s.You.Y);
        }

        public override void Ring(Clash met, bool good, double along)
        {
            went = new Vec(-met.Hand * 0.8, 0.6, 0); // your blade throws his back to where it came from
            Land(Weights.OfSteel(met.Clean), met.At, went, along, met.At.Y - 1.5);
        }

        public override void Draw(Run s, FrameTime time)
        {
            wound.Pass(s, time.Tick);
            sparks.Draw(pen, time);
            cut.Draw(pen, time);
            flare.Draw(pen, time);
            camera.Knock.Settle(time);
        }

        /// <summary>Whoever you ran into goes down as well, so you see what hit you.</summary>
        public override Mob Downs(Run s, GameEvent e) =>
            e.Kind == EventKind.Cut ? e.Mob
            : e.Kind == EventKind.Hurt && wound.Culprit is Mob { Done: true } mob ? mob
            : null;

        public override Throw Tosses(Run s, GameEvent e)
        {
            if (e.Kind == EventKind.Hurt)
                return new Throw(wound.From * 4, 3, s.You.Speed * 0.9, s.Realm.Walled);
            var weight = Weights.Of(s, e);
            return new Throw(went.X * weight.Fast * 0.55 + luck.Off(1), 4.2 + weight.Kick * 8, s.You.Speed * 0.85, s.Realm.Walled);
        }

        public override (Downfall Fall, double Aside) Fells(Foe foe)
        {
            var fall = foe.Body.Flung;
            return (fall, went.X * fall.Aside);
        }

        /// <summary>You are there to be seen as long as you reel.</summary>
        public override bool Blinks(Run s) => !wound.Fresh && s.Health.Safe > 0 && s.Time * 16 % 2 < 0.8 && s.Active;

        static Vec WayOf(char way) =>
            way == 'l' ? new Vec(-0.94, -0.34, 0)
            : way == 'r' ? new Vec(0.94, -0.34, 0)
            : way == 'u' ? new Vec(0.2, 0.98, 0)
            : new Vec(-0.2, -0.98, 0);
    }
}
