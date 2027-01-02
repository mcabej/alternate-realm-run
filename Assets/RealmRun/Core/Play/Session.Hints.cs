using System;
using System.Collections.Generic;

namespace RealmRun
{
    public sealed class Hint
    {
        public string Words;
        internal double Time;
        internal Blow Blow;
        internal bool Slow;
    }

    /// <summary>Hints, the first times something new is ahead.</summary>
    public sealed partial class Session
    {
        // ---------- Hints, the first times something new is ahead ----------
        public Hint Hint { get; private set; }
        readonly HashSet<string> told = new HashSet<string>(); // this run

        sealed class Lesson
        {
            public readonly Advice Advice;
            public readonly Func<Session, bool> When;

            public Lesson(Advice advice, Func<Session, bool> when)
            {
                Advice = advice;
                When = when;
            }
        }

        static readonly Lesson[] lessons =
        {
            new Lesson(new Advice("steer", "Drag anywhere to steer. You cut whoever you run into."), s => s.Run.Time > 0.3),
            new Lesson(new Advice("low", "Flick up to jump"), s => s.Ahead<Barrier>()),
            new Lesson(new Advice("high", "Flick down to slide"), s => s.Ahead<Beam>()),
            new Lesson(new Advice("shield", "Shield: slide under it, or jump on it"), s => s.Ahead<Shieldman>()),
            new Lesson(new Advice("pit", "Jump the gap"), s => s.GapAhead(jumps: true)),
            new Lesson(new Advice("wall", "Too wide. Jump, then push into a side wall to run on it"), s => s.GapAhead(jumps: false)),
            new Lesson(
                new Advice("black-lancer", "Stones lift in his way. Get out of it"),
                s => s.Run.Course.Items.Exists(i => i is Lancer l && l.Charge > 0 && !l.Done)
            ),
            new Lesson(
                new Advice("black-striker", "Black blade: pass just beside him to cut him"),
                s =>
                    s.Run.Course.Items.Exists(i =>
                        i is Mob m
                        && m.Mood == Mood.Strike
                        && m.Alert
                        && !i.Done
                        && i.D > s.Run.You.D
                        && i.D - s.Run.You.D < s.Run.You.Speed
                        && Math.Abs(i.X - s.Run.You.X) < 1.6
                    )
            ),
            new Lesson(
                new Advice("clash", "He blocked you. Tap as he strikes back"),
                s => s.Run.Duels.Incoming != null && s.Run.Duels.Incoming.Bounced && s.Run.Duels.Incoming.Due < 0.8
            ),
            new Lesson(
                new Advice("duel", "He strikes back. Tap as his blade lands to parry"),
                s => s.Run.Duels.Incoming != null && !s.Run.Duels.Incoming.Bounced && s.Run.Duels.Incoming.Due < 0.8
            ),
            new Lesson(
                new Advice("hit", "Tap to hit the one in front. The others wait their turn."),
                s => s.Run.Fight != null && s.Run.Fight.Time > 0.3 && s.Run.Fight.Attack == null && s.Combo == null
            ),
            new Lesson(
                new Advice("open", "He’s open. Hit him now!"),
                s =>
                    s.Run.Fight != null
                    && s.Combo == null
                    && s.Run.Fight.Attack == null
                    && s.Run.Fight.Foes.Exists(e => !e.Dead && e.Open > 0.4)
            ),
            new Lesson(
                new Advice("press", "He’s winding up. Get a hit in, then get ready"),
                s => s.Run.Fight != null && s.Combo == null && s.Run.Fight.CanPress(s.Run.Fight.Front) && s.Run.Fight.Attack.Left > 0.75
            ),
        };

        bool Soon(double d) => d - Run.You.D > 2 && d - Run.You.D < Run.You.Speed * 1.7;

        // jumps: one you can jump over, or one you need a wall for
        bool GapAhead(bool jumps) => Run.Course.Pits.Exists(p => p.To - p.From > 6 && Soon(p.D) && CanJump(p) == jumps);

        // Without walls there are only gaps you can jump: see Piece.NeedsWall
        bool CanJump(Pit p) => !Run.Realm.Walled || Tuning.CanJump(p.Len, Run.Gate.Speed);

        // one of these is next, and it is you it stands in front of
        bool Ahead<T>()
            where T : Item => Run.Course.Items.Exists(i => i is T && !i.Done && Soon(i.D) && i.Faces(Run));

        double Teach(double dt) // gives back how fast time should go while a new hint is up
        {
            var now = Run.Fight?.Attack?.Now;
            if (Hint != null && ((Hint.Time -= dt) <= 0 || Hint.Blow != null && Hint.Blow != now))
                Hint = null;
            if (Hint == null || Hint.Blow == null && now != null)
            {
                foreach (var l in lessons)
                    if (New(l.Advice) && l.When(this))
                    {
                        bool gentle = l.Advice.Name == "steer" || l.Advice.Name == "hit";
                        Tell(l.Advice, gentle ? 2.6 : 1.5, null, !gentle);
                        return HintPace;
                    }
                var due = now != null && Combo == null ? AboutNow() : null;
                if (due != null)
                {
                    Tell(due, 4, now, true);
                    return HintPace;
                }
            }
            if (Hint == null && Run.Fight == null)
                for (int n = Run.Course.First; n < Run.Course.Items.Count; n++)
                {
                    var i = Run.Course.Items[n];
                    if (i.Done || !(i.Advice is Advice a) || !New(a))
                        continue;
                    Tell(a, 1.5, null, true);
                    break;
                }
            return HintPace;
        }

        double HintPace =>
            Hint == null || !Hint.Slow ? 1
            : Hint.Blow != null ? 0.4
            : 0.55;

        // what you have to know about the blow on its way, or nothing
        Advice AboutNow()
        {
            var hints = Run.Fight.Attack.Now.Kind.Hints;
            for (int n = 0; n < hints.Count; n++)
                if (New(hints[n].Advice) && hints[n].Fits(Run.Fight))
                    return hints[n].Advice;
            return null;
        }

        bool New(Advice advice) => Save.Known(advice.Name) < 2 && !told.Contains(advice.Name);

        void Tell(Advice advice, double time, Blow about, bool slow)
        {
            told.Add(advice.Name);
            Hint = new Hint
            {
                Words = advice.Words,
                Time = time,
                Blow = about,
                Slow = slow && Save.Known(advice.Name) == 0,
            };
            Save.Learn(advice.Name);
            Saved?.Invoke();
        }
    }
}
