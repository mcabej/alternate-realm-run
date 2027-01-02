using System;
using System.Collections.Generic;
using System.Linq;
using static RealmRun.FightTuning;

namespace RealmRun
{
    /// <summary>Who is in a fight and how it stands.</summary>
    public sealed class Fight
    {
        static readonly Advice hit = new Advice("hit", "Tap to hit the one in front. The others wait their turn.", turn: 110, gentle: true),
            open = new Advice("open", "He’s open. Hit him now!", turn: 120),
            press = new Advice("press", "He’s winding up. Get a hit in, then get ready", turn: 130);

        public readonly List<Foe> Foes;
        public readonly Queue<FoeMaker> More;

        /// <summary>The boss at the end of a gate, or nothing in any other fight.</summary>
        public readonly Foe Boss;
        public readonly double FirstStrike;

        /// <summary>See Post.</summary>
        public readonly bool Crowded;

        /// <summary>The one who has stepped up to you.</summary>
        public Foe Front { get; private set; }
        public Attack Attack;
        public Combo Combo;
        public Lunge Lunge;
        public double Time,
            Wait,
            Done; // Wait: seconds to the next attack. Done: seconds left once the last one falls

        readonly Runner you;
        readonly Moment moment;

        public IEnumerable<Foe> Alive => Foes.Where(e => !e.Dead);

        internal List<Foe> Waiting() => Alive.Where(e => e != Front && e.Z < 5.8).ToList();

        internal Fight(Arena arena, double firstStrike, Runner you, Moment moment)
        {
            Foes = arena.Foes;
            Crowded = arena.Crowded;
            More = new Queue<FoeMaker>(arena.More);
            FirstStrike = firstStrike;
            Front = Foes.Find(e => e.Side == 0);
            Boss = arena.Boss ? Front : null;
            Wait = Crowded ? 0.5 : Front?.FirstWait ?? 1.1;
            this.you = you;
            this.moment = moment;
            foreach (var e in Foes)
                e.Guard = e.MaxGuard * (1 - firstStrike);
        }

        /// <summary>Your taps go to whoever is open, otherwise to the one in front.</summary>
        public Foe Target()
        {
            Foe best = null;
            foreach (var e in Foes)
                if (!e.Dead && e.Open > 0 && (best == null || e.Open > best.Open))
                    best = e;
            return best ?? (Front != null && !Front.Dead ? Front : null);
        }

        /// <summary>He is winding up and has not committed yet. A hit now counts, but stay too long and you spoil your parry.</summary>
        public bool CanPress(Foe e) =>
            Attack != null && e != null && e.Presses && Attack.Foe == e && !Attack.Now.Far && Attack.Left >= Spoil;

        /// <summary>What you need to know at this moment. What to do about the blow on its way, its BlowKind says.</summary>
        internal IEnumerable<Advice> Advice
        {
            get
            {
                if (Combo != null)
                    yield break;
                if (Attack == null && Time > 0.3)
                    yield return hit;
                if (Attack == null && Foes.Exists(e => !e.Dead && e.Open > 0.4))
                    yield return open;
                if (CanPress(Front) && Attack.Left > 0.75)
                    yield return press;
            }
        }

        /// <summary>He has jumped away down the hall, and attacks from there.</summary>
        internal bool IsAway(Foe e) => Attack != null && Attack.Foe == e && Attack.Now.Far;

        internal void StepUp(Foe e)
        {
            var old = Front;
            if (e == null || e == old)
                return;
            if (old != null && !old.Dead)
                old.Side = e.Side != 0 ? e.Side : 1;
            e.Side = 0;
            Front = e;
            moment.Add(new GameEvent { Kind = EventKind.Front, Foe = e });
        }

        // In a crowd the strong ones let the weak go first, so it ends on somebody worth it
        internal void NextUp() => StepUp(Alive.OrderBy(e => Crowded && !e.Frail).ThenBy(e => Math.Abs(e.X - you.X) + e.Z).FirstOrDefault());

        internal void Pass(double dt)
        {
            Time += dt;
            if (Lunge != null && (Lunge.Time += dt) > Lunge.Length)
                Lunge = null;
            foreach (var e in Foes)
                e.Pass(dt);
        }
    }
}
