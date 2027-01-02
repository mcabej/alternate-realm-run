using System;
using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>Where the camera is this frame, in the same space as the Pen. Back points from the scene to the camera.</summary>
    public struct Shot
    {
        public Vec Position,
            Right,
            Up,
            Back;
        public double Fov;
    }

    /// <summary>
    /// Turns a Run into models, figures and a camera. Nothing in the rules knows about it. It only says who draws, and in which order.
    /// Prototype/parity compares the rules and the words, not the drawing.
    /// </summary>
    public sealed class Look
    {
        public const double ViewDistance = 78,
            FogStart = 38;
        const double behind = 9;

        public readonly Pen Pen = new Pen();
        readonly Cast cast = new Cast();
        readonly CameraWork camera;
        readonly Debris debris;
        readonly Hits hits;
        readonly Clash clash;
        readonly HeroLook hero;
        readonly DuelLook duels;
        readonly FallenMobs fallen;
        readonly FoesLook foes;
        readonly ItemLooks everywhere;
        Scenery scenery;
        LostBlades lost;

        /// <summary>random: cosmetic only, so it never touches the run's own chance.</summary>
        public Look(Func<double> random = null)
        {
            var luck = new Luck(random ?? new Random().NextDouble);
            camera = new CameraWork(luck);
            debris = new Debris(luck);
            hits = new Hits(Pen, luck, debris, camera);
            clash = new Clash(hits);
            hero = new HeroLook(Pen, cast, debris, camera, clash, hits);
            duels = new DuelLook(Pen, cast, luck, debris, clash);
            fallen = new FallenMobs(cast, debris, hits);
            foes = new FoesLook(Pen, cast, debris, camera, clash, hero, hits);
            everywhere = new ItemLooks(new ArenaLook(foes), new PowerGateLook());
        }

        /// <summary>Everybody in sight this frame.</summary>
        public List<Figure> Cast => cast.Figures;
        public Shot Shot => camera.Shot;

        /// <summary>How wide the screen is for its height.</summary>
        public double Aspect
        {
            get => camera.Aspect;
            set => camera.Aspect = value;
        }

        /// <summary>How often a foot of yours came down on the run. Even: the left one.</summary>
        public int Steps => hero.Steps;

        /// <summary>The side the last one that hurt you came from: -1 left, 1 right, 0 from ahead. Nothing: there is no saying.</summary>
        public double? HurtFrom => hits.Now.HurtFrom;

        /// <summary>Another run begins.</summary>
        public void Clear()
        {
            cast.Forget();
            camera.Clear();
            debris.Clear();
            hits.Clear();
            hero.Clear();
            fallen.Clear();
            foes.Clear();
            scenery = null;
            lost = null;
        }

        /// <summary>Something just happened. Each takes from it what is his to show.</summary>
        public void Seen(Run s, GameEvent e)
        {
            clash.Seen(e);
            hero.Seen(s, e);
            hits.Now.Seen(s, e, hero.Way);
            fallen.Seen(s, e);
            foes.Seen(s, e);
            if (e.Kind == EventKind.Trap)
                LookOf(s.Realm, Around(s), e.Item.GetType()).Sprung(debris, camera, e);
        }

        /// <summary>One frame. pace: how fast the game is going, so the bodies slow down along with the rules.</summary>
        public void Draw(Run s, double dt, double pace = 1)
        {
            var time = new FrameTime(dt, pace, still: s.Moment.Freeze > 0 && s.Active); // the bodies hold still for the moment a blow lands
            Pen.Clear();
            Pen.Eye = camera.Shot.Position;
            cast.Begin(time);
            camera.Settle(dt);
            Around(s).Draw(Pen, s.You.D - behind, s.You.D + ViewDistance, s.Time);
            lost.Draw(Pen, s.You.D - behind, s.You.D + ViewDistance, s.Tier);
            DrawItems(s);
            foes.Draw(s);
            hits.Now.Draw(s, time);
            hero.Draw(s);
            fallen.Draw(s);
            debris.Draw(Pen, s.Realm, time.Tick);
            camera.Follow(s, hero, dt);
        }

        /// <summary>The scenery of this run.</summary>
        Scenery Around(Run s)
        {
            if (scenery?.Course != s.Course)
            {
                scenery = s.Realm.Dress(s.Course);
                lost = new LostBlades(s.Course, s.Realm);
            }
            return scenery;
        }

        void DrawItems(Run s)
        {
            for (int n = s.Course.First; n < s.Course.Items.Count; n++)
            {
                var i = s.Course.Items[n];
                if (i.D - s.You.D > ViewDistance)
                    break;
                if (!i.Done && i.D + i.Len > s.You.D - behind)
                    Draw(s, i);
            }
        }

        void Draw(Run s, Item i)
        {
            var look =
                LookOf(s.Realm, scenery, i.GetType())
                ?? throw new InvalidOperationException(
                    $"{s.Realm.GetType().Name} has no look for a {i.GetType().Name}: its Creature is not in the Cast, or it is a danger the Scenery does not draw"
                );
            if (i is Mob man && look.InDuel(man) is Duellist duellist)
            {
                duels.Draw(s, man, duellist);
                return;
            }
            look.Draw(cast, Pen, s, i);
            look.Stir(cast, debris, camera, s, i);
        }

        /// <summary>How a kind of Item is drawn in this realm: as a danger or a creature of its own, or as it is everywhere. Null if it cannot be.</summary>
        internal ItemLook LookOf(Realm realm, Scenery scenery, Type kind) =>
            scenery.Things.For(kind) ?? realm.LookOf(kind) ?? everywhere.For(kind);
    }
}
