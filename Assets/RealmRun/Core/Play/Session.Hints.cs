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
            public string Name,
                Words;
            public Func<Session, bool> When;
            public bool AboutBlow;

            public Lesson(string name, Func<Session, bool> when, string words, bool aboutBlow = false)
            {
                Name = name;
                When = when;
                Words = words;
                AboutBlow = aboutBlow;
            }
        }

        static readonly Lesson[] lessons =
        {
            new Lesson("steer", s => s.Run.Time > 0.3, "Drag anywhere to steer. You cut whoever you run into."),
            new Lesson("low", s => s.Ahead<Barrier>(), "Flick up to jump"),
            new Lesson("high", s => s.Ahead<Beam>(), "Flick down to slide"),
            new Lesson("shield", s => s.Ahead<Shieldman>(), "Shield: slide under it, or jump on it"),
            new Lesson("pit", s => s.GapAhead(jumps: true), "Jump the gap"),
            new Lesson("wall", s => s.GapAhead(jumps: false), "Too wide. Jump, then push into a side wall to run on it"),
            new Lesson("lancer", s => s.Run.Course.Items.Exists(i => i is Lancer l && l.Charge > 0 && !l.Done), "Get off the red line"),
            new Lesson(
                "striker",
                s =>
                    s.Run.Course.Items.Exists(i =>
                        i is Grunt g
                        && g.Mood == Mood.Strike
                        && g.Alert
                        && !i.Done
                        && i.D > s.Run.You.D
                        && i.D - s.Run.You.D < s.Run.You.Speed
                        && Math.Abs(i.X - s.Run.You.X) < 1.6
                    ),
                "Red swing: pass just beside him to cut him"
            ),
            new Lesson(
                "clash",
                s => s.Run.Duels.Incoming != null && s.Run.Duels.Incoming.Bounced && s.Run.Duels.Incoming.Due < 0.8,
                "He blocked you. Tap as he strikes back"
            ),
            new Lesson(
                "duel",
                s => s.Run.Duels.Incoming != null && !s.Run.Duels.Incoming.Bounced && s.Run.Duels.Incoming.Due < 0.8,
                "He strikes back. Tap as his blade lands to parry"
            ),
            new Lesson(
                "hit",
                s => s.Run.Fight != null && s.Run.Fight.Time > 0.3 && s.Run.Fight.Attack == null && s.Combo == null,
                "Tap to hit the one in front. The pale ones are waiting."
            ),
            new Lesson(
                "open",
                s =>
                    s.Run.Fight != null
                    && s.Combo == null
                    && s.Run.Fight.Attack == null
                    && s.Run.Fight.Foes.Exists(e => !e.Dead && e.Open > 0.4),
                "He’s open. Hit him now!"
            ),
            new Lesson(
                "press",
                s => s.Run.Fight != null && s.Combo == null && s.Run.Fight.CanPress(s.Run.Fight.Front) && s.Run.Fight.Attack.Left > 0.75,
                "He’s winding up. Get a hit in, then get ready"
            ),
            new Lesson(
                "wave",
                s => s.Due(BlowKind.Cut, 0.6) && s.Run.Fight.Attack.Now.Far,
                "A white wave can be parried. Send it back!",
                true
            ),
            new Lesson(
                "side",
                s => s.Due(BlowKind.Cut, 0.6) && s.Run.Fight.Attack.Foe != s.Run.Fight.Front,
                "One cuts in from the side. Tap as it lands",
                true
            ),
            new Lesson("parry", s => s.Due(BlowKind.Cut, 0.5), "Tap as the blow lands to parry", true),
            new Lesson("by-low", s => s.Due(BlowKind.Low, 0.75), "Red can’t be parried. Flick up!", true),
            new Lesson("by-high", s => s.Due(BlowKind.High, 0.75), "Red can’t be parried. Flick down!", true),
            new Lesson("by-slam", s => s.Due(BlowKind.Slam, 0.9), "Drag off the red floor", true),
        };

        bool Due(BlowKind kind, double within)
        {
            var a = Run.Fight?.Attack;
            return a != null && a.Now.Kind == kind && a.Left < within && Combo == null;
        }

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
                    if (New(l.Name) && l.When(this))
                    {
                        bool gentle = l.Name == "steer" || l.Name == "hit";
                        Tell(
                            l.Name,
                            l.Words,
                            l.AboutBlow ? 4
                                : gentle ? 2.6
                                : 1.5,
                            l.AboutBlow ? now : null,
                            !gentle
                        );
                        return HintPace;
                    }
            }
            if (Hint == null && Run.Fight == null)
                for (int n = Run.Course.First; n < Run.Course.Items.Count; n++)
                {
                    var i = Run.Course.Items[n];
                    if (i.Done || !(i.Advice is Advice a) || !New(a.Name))
                        continue;
                    Tell(a.Name, a.Words, 1.5, null, true);
                    break;
                }
            return HintPace;
        }

        double HintPace =>
            Hint == null || !Hint.Slow ? 1
            : Hint.Blow != null ? 0.4
            : 0.55;

        bool New(string name) => Save.Known(name) < 2 && !told.Contains(name);

        void Tell(string name, string words, double time, Blow about, bool slow)
        {
            told.Add(name);
            Hint = new Hint
            {
                Words = words,
                Time = time,
                Blow = about,
                Slow = slow && Save.Known(name) == 0,
            };
            Save.Learn(name);
            Saved?.Invoke();
        }
    }
}
