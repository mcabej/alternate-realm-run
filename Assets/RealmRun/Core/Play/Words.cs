using System;
using System.Collections.Generic;
using static RealmRun.Maths;
using static RealmRun.Tuning;

namespace RealmRun
{
    public sealed class Hint { public string Words; internal double Time; internal Blow Blow; internal bool Slow; }

    public sealed partial class Session
    {
        // ---------- A word or two for what just happened ----------
        public string Call => callTime > 0 ? call : null; public bool CallBig { get; private set; }
        string call; double callTime;
        void Say(string words, double time = 0.7, bool big = false) { call = words; callTime = time; CallBig = big; }

        void Announce(GameEvent e, bool flurry)
        {
            switch (e.Kind)
            {
                case EventKind.Parry: Say(e.Flag ? "Perfect parry" : "Parry", 0.5, e.Flag); break;
                case EventKind.Clash: Say("Blocked", 0.6); break;
                case EventKind.Early: Say("Too early", 0.6); break;
                case EventKind.Late: Say("Too late"); break;
                case EventKind.Break: if (!flurry) Say("Guard broken. Flick a combo", 1.1, true); break;
                case EventKind.Combo: Say(e.Combo != null ? FightTuning.Of(e.Combo.Value).Name + (e.Flag ? ", on the beat" : "") : "Dropped it", 0.8, e.Flag); break;
                case EventKind.Missed: Say("Too slow"); break;
                case EventKind.Stage: Say(e.Number == 1 ? "Stage 2: he jumps away" : "Last stage: he goes wild", 1.5, true); break;
                case EventKind.Wind: if (e.IsFlurry) Say("Parry all five", 1.1, true); break;
                case EventKind.Flurry: Say("Parried them all", 1.1, true); break;
                case EventKind.Life: Say("Life back", 0.9, true); break;
                case EventKind.Fight: Say(e.Number > 5 ? $"First strike: {e.Number}% off their guard" : e.Flag ? "The king" : "Fight", 1.2, true); break;
                case EventKind.Dodge: if (e.Blow != BlowKind.Cut && e.Flag) Say("He’s open"); break;
            }
        }

        // ---------- Hints, the first times something new is ahead ----------
        public Hint Hint { get; private set; }
        readonly HashSet<string> told = new HashSet<string>(); // this run

        sealed class Lesson
        {
            public string Name, Words; public Func<Session, bool> When; public bool AboutBlow;
            public Lesson(string name, Func<Session, bool> when, string words, bool aboutBlow = false) { Name = name; When = when; Words = words; AboutBlow = aboutBlow; }
        }

        static readonly Lesson[] lessons =
        {
            new Lesson("steer", s => s.Run.Time > 0.3, "Drag anywhere to steer. You cut whoever you run into."),
            new Lesson("low", s => s.Ahead(ItemKind.Low), "Flick up to jump"),
            new Lesson("high", s => s.Ahead(ItemKind.High), "Flick down to slide"),
            new Lesson("shield", s => s.Ahead(ItemKind.Shield), "Shield: slide under it, or jump on it"),
            new Lesson("pit", s => s.Run.Pits.Exists(p => p.To - p.From > 6 && p.Len < 10 && s.Soon(p.D)), "Jump the gap"),
            new Lesson("wall", s => s.Run.Pits.Exists(p => p.To - p.From > 6 && p.Len > 10 && s.Soon(p.D)), "Too wide. Jump, then push into a side wall to run on it"),
            new Lesson("lancer", s => s.Run.Items.Exists(i => i.Kind == ItemKind.Lancer && i.Charge > 0 && !i.Done), "Get off the red line"),
            new Lesson("striker", s => s.Run.Items.Exists(i => i.Mood == Mood.Strike && i.Alert && !i.Done && i.D > s.Run.D && i.D - s.Run.D < s.Run.Speed && Math.Abs(i.X - s.Run.X) < 1.6), "Red swing: pass just beside him to cut him"),
            new Lesson("clash", s => s.Run.Incoming != null && s.Run.Incoming.Bounced && s.Run.Incoming.Due < 0.8, "He blocked you. Tap as he strikes back"),
            new Lesson("duel", s => s.Run.Incoming != null && !s.Run.Incoming.Bounced && s.Run.Incoming.Due < 0.8, "He strikes back. Tap as his blade lands to parry"),
            new Lesson("hit", s => s.Run.Fight != null && s.Run.Fight.Time > 0.3 && s.Run.Fight.Attack == null && s.Combo == null, "Tap to hit the one in front. The pale ones are waiting."),
            new Lesson("open", s => s.Run.Fight != null && s.Combo == null && s.Run.Fight.Attack == null && s.Run.Fight.Foes.Exists(e => !e.Dead && e.Open > 0.4), "He’s open. Hit him now!"),
            new Lesson("press", s => s.Run.Fight != null && s.Combo == null && s.Run.CanPress(s.Run.Fight.Front) && s.Run.Fight.Attack.Left > 0.75, "He’s winding up. Get a hit in, then get ready"),
            new Lesson("wave", s => s.Due(BlowKind.Cut, 0.6) && s.Run.Fight.Attack.Now.Far, "A white wave can be parried. Send it back!", true),
            new Lesson("side", s => s.Due(BlowKind.Cut, 0.6) && s.Run.Fight.Attack.Foe != s.Run.Fight.Front, "One cuts in from the side. Tap as it lands", true),
            new Lesson("parry", s => s.Due(BlowKind.Cut, 0.5), "Tap as the blow lands to parry", true),
            new Lesson("by-low", s => s.Due(BlowKind.Low, 0.75), "Red can’t be parried. Flick up!", true),
            new Lesson("by-high", s => s.Due(BlowKind.High, 0.75), "Red can’t be parried. Flick down!", true),
            new Lesson("by-slam", s => s.Due(BlowKind.Slam, 0.9), "Drag off the red floor", true),
        };

        bool Due(BlowKind kind, double within) { var a = Run.Fight?.Attack; return a != null && a.Now.Kind == kind && a.Left < within && Combo == null; }
        bool Soon(double d) => d - Run.D > 2 && d - Run.D < Run.Speed * 1.7;
        bool Ahead(ItemKind kind) => Run.Items.Exists(i => i.Kind == kind && !i.Done && Soon(i.D) && (kind == ItemKind.Shield ? Math.Abs(i.X - Run.X) < 1.6 && !Run.Smashes : Run.X > i.From - 0.5 && Run.X < i.To + 0.5));

        double Teach(double dt) // gives back how fast time should go while a new hint is up
        {
            var now = Run.Fight?.Attack?.Now;
            if (Hint != null && ((Hint.Time -= dt) <= 0 || Hint.Blow != null && Hint.Blow != now)) Hint = null;
            if (Hint == null || Hint.Blow == null && now != null) foreach (var l in lessons)
            {
                if (Save.Known(l.Name) >= 2 || told.Contains(l.Name) || !l.When(this)) continue;
                bool gentle = l.Name == "steer" || l.Name == "hit"; told.Add(l.Name);
                Hint = new Hint { Words = l.Words, Time = l.AboutBlow ? 4 : gentle ? 2.6 : 1.5, Blow = l.AboutBlow ? now : null, Slow = Save.Known(l.Name) == 0 && !gentle };
                Save.Learn(l.Name); Saved?.Invoke(); break;
            }
            return Hint != null && Hint.Slow ? Hint.Blow != null ? 0.4 : 0.55 : 1;
        }

        // ---------- What the screens say ----------
        public string GateWords
        {
            get
            {
                if (locked >= 0) return $"{Gates[locked].Title} is closed. Beat the king of {In(locked - 1)} to open it.";
                var t = Gates[Save.gate]; int best = Save.paid[Save.gate], lives = t.Lives + Save.MakeHunter().ExtraLives;
                return $"{t.Title}, for level {t.For} and up. {lives} lives{(t.NoHeal ? ", and kills give none back" : "")}. {(best > 0 ? $"Best pay {best} of {t.Worth}." : $"Pays up to {t.Worth}.")}";
            }
        }
        public string WeaponWords => Of((Weapon)Save.weapon).Text;
        public string FirstStrikeWords => Run.Fight != null ? "" : $"First strike {Math.Floor(Run.Charge / FullCharge * Run.Gate.First * 100 + 0.5)}%";
        public double NextPayTimes => PayTimes[Math.Min(PayTimes.Length, Run.Depth + 1) - 1];
        public string EndTitle => Run.Mode != Mode.Win ? "You fell" : Gain.Rank >= 0 ? RankName(Gain.Rank) : "King down";
        public string EndPay
        {
            get
            {
                if (Run.Mode == Mode.Win) return $"{Run.BasePay} of {Run.Gate.Worth} coins";
                var f = Run.Fight; return f != null && f.Boss ? $"King at {Math.Ceiling(f.Foes[0].Hp / f.Foes[0].MaxHp * 100)}%" : $"{Math.Min(100, Math.Floor(Run.D / Run.End * 100 + 0.5))}% of the way";
            }
        }
        public string EndWords => Run.Mode == Mode.Win
            ? $"{(Run.Pot != Run.BasePay ? $"That makes {Run.Pot} so far. " : "")}{(Gain.Opened >= 0 ? $"{Gates[Gain.Opened].Title} is open. " : "")}Take the coins now, or run {In(Math.Min(Gates.Length - 1, Run.Tier + 1))} for {NextPayTimes}× pay. Fall there and you lose the coins."
            : why[(int)Run.Why] + (Run.Pot > 0 ? $" You lost {Run.Pot} coins." : "");

        static readonly string[] why = // in the order of HurtBy
        {
            "You fell down a pit.", "You hit a low bar. Flick up to jump it.", "You hit a high bar. Flick down to slide under it.", "You ran into a wall.", "You ran into a shield. Slide under it or jump on it.",
            "A lancer ran you down. Get off the red line.", "You ran into a saw.", "You ran straight into a red swing. Pass beside him and you cut him.",
            "You were cut. Tap just as the blow lands to parry it.", "A low red blow caught you. Flick up to jump it.",
            "A high red blow caught you. Flick down to slide under it.", "A slam caught you. Drag off the red floor.",
        };
    }
}
