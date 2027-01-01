using System;
using System.Collections.Generic;
using static RealmRun.Maths;
using static RealmRun.Tuning;

namespace RealmRun
{
    /// <summary>
    /// Listens to the game and decides what you hear. It hears every event, and looks ahead at the blows on their way, so the loudest
    /// moment of a swing is the moment it lands. That is what you parry by. It knows nothing of Unity: whoever plays the sounds takes Plays and
    /// the levels once a frame.
    /// </summary>
    public sealed class Ears
    {
        /// <summary>Play this take now, or after Delay seconds. Skip: start this far into it. Volume is a factor and Pitch a speed, both 1 as recorded. Pan: -1 to 1.</summary>
        public struct Play { public Cue Cue; public int Take; public double Volume, Pitch, Pan, Delay, Skip; }

        public readonly List<Play> Plays = new List<Play>();
        public bool Hush;                                      // set when a blow is called off, so its swing should be cut short
        public readonly double[] Buses = new double[Cues.Mix.Length], Loops = new double[5]; // how loud each is, as a factor
        public double SawPan { get; private set; }
        public double Music { get; private set; } = 1;         // the same for all the music
        public readonly Band Band = new Band();

        readonly Session session; readonly Random dice; readonly double[] last = new double[Cues.All.Length]; readonly int[][] order = new int[Cues.All.Length][]; readonly int[] turn = new int[Cues.All.Length];
        readonly double[] loops = new double[5];
        double clock, duck, duckTime = 1, hush; // duck: decibels, back to 0 in duckTime

        public Ears(Session session, int seed = 1)
        {
            this.session = session; dice = new Random(seed); session.Happened += Heard; for (int i = 0; i < last.Length; i++) last[i] = -99; Remember();
        }

        // ---------- Playing one ----------
        /// <summary>Plays a cue, a different take from last time. Louder is in decibels, higher in semitones. Gives back whether it did: a cue that was only just heard stays quiet.</summary>
        public bool Say(Cue cue, double louder = 0, double x = 0, double higher = 0, double delay = 0, double skip = 0)
        {
            var t = Cues.Of(cue); int n = (int)cue; if (clock + delay - last[n] < t.Gap) return false; last[n] = clock + delay;
            Plays.Add(new Play { Cue = cue, Take = Next(n, t.Takes), Volume = Cues.Gain(t.Volume + louder - dice.NextDouble() * t.Vary), Pitch = Math.Pow(2, (higher + (dice.NextDouble() * 2 - 1) * t.Bend) / 12), Pan = Clamp(x / HalfWidth, -1, 1) * 0.45, Delay = delay, Skip = skip });
            if (t.Duck < duck) { duck = t.Duck; duckTime = t.DuckTime; }
            return true;
        }

        // Goes through all the takes in a shuffled order before any comes round again, and never the same one twice running
        int Next(int cue, int takes)
        {
            var o = order[cue]; if (o == null) { o = order[cue] = new int[takes]; for (int i = 0; i < takes; i++) o[i] = i; turn[cue] = takes; }
            if (turn[cue] >= takes) { int was = o[takes - 1]; for (int i = takes - 1; i > 0; i--) { int k = dice.Next(i + 1); (o[i], o[k]) = (o[k], o[i]); } if (takes > 1 && o[0] == was) (o[0], o[takes - 1]) = (o[takes - 1], o[0]); turn[cue] = 0; }
            return o[turn[cue]++];
        }
        bool Together(Cue other) => clock - last[(int)other] < 0.05; // two big ones at once are louder than either was meant to be
        bool Chance(double p) => dice.NextDouble() < p;

        // ---------- What just happened ----------
        Cue Swing => session.Run.Weapon == Weapon.Hammer ? Cue.SwingHammer : session.Run.Weapon == Weapon.Hook ? Cue.SwingHook : Cue.SwingSword;
        double Heft => session.Run.Weapon == Weapon.Hammer ? -2.5 : session.Run.Weapon == Weapon.Hook ? 1 : 0; // a hammer hits lower

        void Heard(GameEvent e)
        {
            var run = session.Run; var f = run.Fight;
            switch (e.Kind)
            {
                // The run
                case EventKind.Jump: Say(Cue.Jump); if (Chance(0.25)) Say(Cue.HeroEffort); break;
                case EventKind.Slide: Say(Cue.Slide); break;
                case EventKind.Wall: Say(Cue.Wall, x: run.X); break;
                case EventKind.Kick: Say(Cue.Kick, x: run.X); break;
                case EventKind.Land: if (e.Y < -3) Say(Cue.Land, Clamp(-9 + -e.Y * 0.55, -9, 1.5)); break;
                case EventKind.Cut: CutDown(e, run); break;
                case EventKind.Drop: Say(Cue.ChainLost); break;
                case EventKind.Aim: Say(Cue.BladeEffort, -4); break;
                case EventKind.Power: Say(Cue.Power); break;
                case EventKind.Life: Say(Cue.Life, delay: 0.15); break;
                case EventKind.Hurt: Say(Cue.Struck); if (run.Lives > 0) Say(Cue.HeroHurt, delay: 0.04); break;
                case EventKind.Lose: Say(Cue.Fall, delay: 0.05); break;

                // The fights
                case EventKind.Fight: if (e.Flag) { Say(Cue.KingComes); Say(Cue.KingRoar, delay: 0.5); } else { Say(Cue.Fight); if (run.Fight.Foes.Exists(o => o.Kind == FoeKind.Brute)) Say(Cue.BruteEffort, 1, delay: 0.45); } break;
                case EventKind.Join: Say(Cue.MinionHiss, -4); break;
                case EventKind.Hit:
                    Say(Swing, -5, e.X); double into = e.Flag ? 0 : e.Pressed ? -2.5 : -99;
                    if (into < -50) Say(Cue.Guard, 0, e.X, Heft); else { Say(Cue.Open, into, e.X, Heft); if (e.Pressed) Say(Cue.Guard, -5, e.X, Heft); }
                    if (e.Flag && Chance(0.4)) Hurt(run.Lunge?.Foe, -3); break;
                case EventKind.Parry: Hush = true; Say(e.Flag ? Cue.ParryPerfect : Cue.Parry, 0, e.X); if (e.Far) Say(Cue.Wave, -3, skip: 0.35); break;
                case EventKind.Clash: Say(Cue.Clash, 0, e.X); if (f != null) Effort(e.Foe, e.X, 1); break;
                case EventKind.Dodge: Say(Cue.Dodge); break;
                case EventKind.Early: case EventKind.Late: case EventKind.Missed: Say(Cue.Miss); break;
                case EventKind.Break: Hush = true; Say(Cue.Break, Together(Cue.ParryPerfect) || Together(Cue.Parry) ? -5 : 0, e.X); if (f?.Combo != null) Hurt(f.Combo.Foe, 0); break;
                case EventKind.Slash: Say(Cue.Slash, -1, e.Way == 'r' ? 1 : e.Way == 'l' ? -1 : 0, Heft); if (e.Flag) Say(Cue.Beat); break;
                case EventKind.Combo:
                    if (e.Combo == null) { Say(Cue.Miss); break; }
                    Say(e.Flag ? Cue.ComboSharp : Cue.Combo, -1, e.X, Heft / 2); if (f != null) Hurt(f.Foes.Find(o => !o.Dead && o.X == e.X && o.Z == e.Z), 0); break;
                case EventKind.Stage: Say(Cue.KingRoar, delay: 0.3); break;
                case EventKind.Kill: Died(e); break;
            }
        }

        // The crowd. Several a second when it goes well, so only some of them cry out
        void CutDown(GameEvent e, Run run)
        {
            Say(Swing, -4, e.X);
            switch (e.Item)
            {
                case ItemKind.Shield: Say(Cue.CutPlate, 0, e.X, Heft); Say(Cue.Bones, 0, e.X, delay: 0.03); break;
                case ItemKind.Lancer: Say(Cue.CutPlate, 1, e.X, Heft - 1); Say(Cue.BladeDie, -1, e.X, 1, 0.03); break;
                case ItemKind.Climber: Say(Cue.Cut, 0, e.X, Heft + 1.5); Say(Cue.MinionDie, 0, e.X, delay: 0.02); break;
                default: Say(Cue.Cut, 0, e.X, Heft); if (Chance(0.55)) Say(Cue.GruntDie, 0, e.X, delay: 0.02); break;
            }
            Say(Cue.Embers, 0, e.X, delay: 0.1);
        }

        void Died(GameEvent e)
        {
            switch (e.Foe)
            {
                case FoeKind.Goon: Say(Cue.Cut, 1, e.X, Heft); Say(Cue.GruntDie, 2, e.X, delay: 0.03); break;
                case FoeKind.Blade: Say(Cue.BladeDie, 1, e.X, delay: 0.05); break;
                case FoeKind.Twin: Say(Cue.TwinDie, 1, e.X, delay: 0.05); break;
                case FoeKind.Brute: Say(Cue.BruteDie, 0, e.X, delay: 0.08); break;
                case FoeKind.King: Hush = true; Say(Cue.KingDie, delay: 0.1); break;
            }
            Say(Cue.Embers, 4, e.X, delay: 0.5);
        }

        // The big two have one throat each: no grunt over a cry, and nothing over a roar
        bool Busy(FoeKind foe, bool cry) => foe == FoeKind.King ? clock - last[(int)Cue.KingRoar] < 1 || !cry && clock - last[(int)Cue.KingHurt] < 0.5 : foe == FoeKind.Brute && !cry && clock - last[(int)Cue.BruteHurt] < 0.5;

        void Hurt(Foe foe, double louder)
        {
            if (foe == null || foe.Dead || Busy(foe.Kind, true)) return;
            if (foe.Kind == FoeKind.Brute) Say(Cue.BruteHurt, louder, foe.X); else if (foe.Kind == FoeKind.King) Say(Cue.KingHurt, louder, foe.X); else if (foe.Kind == FoeKind.Blade) Say(Cue.BladeEffort, louder, foe.X, 1);
        }

        void Effort(FoeKind foe, double x, double often)
        {
            if (Busy(foe, false)) return;
            switch (foe)
            {
                case FoeKind.Goon: if (Chance(0.4 * often)) Say(Cue.GruntEffort, 0, x); break;
                case FoeKind.Blade: if (Chance(0.7 * often)) Say(Cue.BladeEffort, 0, x); break;
                case FoeKind.Twin: if (Chance(0.6 * often)) Say(Cue.TwinEffort, 0, x); break;
                case FoeKind.Brute: if (Chance(0.8 * often)) Say(Cue.BruteEffort, 0, x); break;
                case FoeKind.King: if (Chance(0.75 * often)) Say(Cue.KingEffort, 0, x); break;
            }
        }

        // ---------- Blows on their way ----------
        sealed class Threat { public bool Warned, Swung, Called, Landed; public double Left = 9; }
        Blow seen; Threat threat; readonly Dictionary<Item, Threat> threats = new Dictionary<Item, Threat>(); readonly List<Item> gone = new List<Item>();

        static Cue SwingOf(FoeKind k) => k == FoeKind.King ? Cue.WindKing : k == FoeKind.Brute ? Cue.WindHeavy : k == FoeKind.Blade ? Cue.WindBlade : Cue.WindLight;

        // Starts a cue so that its peak falls as the blow lands. If there is no longer time for all of it, the front is left off
        bool Ahead(Cue cue, double left, double dt, double louder, double x)
        {
            double wait = left - Cues.Of(cue).Peak; if (wait > dt) return false;
            Say(cue, louder, x, delay: Math.Max(0, wait), skip: Math.Max(0, -wait)); return true;
        }

        void Watch(Fight f, double dt)
        {
            var b = f.Attack?.Now;
            if (b != seen) { if (threat != null && threat.Swung && threat.Left > 0.08) Hush = true; seen = b; threat = b != null ? new Threat() : null; }
            if (b == null || f.Attack.Parried) return;
            double left = f.Attack.Left / session.Pace, x = b.Foe.X; if (left > threat.Left + 0.1 && threat.Left < 9) { Hush |= threat.Swung || threat.Warned; threat = new Threat(); } threat.Left = left; // a lesson has just slowed time down, so his swing starts again
            bool red = b.Kind != BlowKind.Cut, leap = b.Far && b.Kind == BlowKind.Slam;
            if (red && !threat.Warned) threat.Warned = Ahead(Cue.Warn, left, dt, 0, 0);
            if (!threat.Called && left < 0.46) { threat.Called = true; Effort(b.Foe.Kind, x, f.Attack.Flurry > 0 ? 0.6 : 1); }
            if (!threat.Swung) threat.Swung = Ahead(b.Far && !leap ? Cue.Wave : SwingOf(b.Foe.Kind), left, dt, red && !b.Far ? -3 : 0, x);
            if (b.Kind == BlowKind.Slam && !threat.Landed && left < dt) { threat.Landed = true; Say(leap ? Cue.KingLand : Cue.Slam, 0, x, delay: Math.Max(0, left)); }
        }

        // The same for the crowd: the duels you can parry, the ones who swing at you in red, the small ones that leap and the lancers
        void Watch(Run run, double dt)
        {
            double saw = 0, pan = 0;
            for (int n = run.First; n < run.Items.Count; n++)
            {
                var i = run.Items[n]; double away = i.D - run.D; if (away > 60) break; if (i.Done) continue;
                if (i.Kind == ItemKind.Saw) { double near = Clamp(1 - Math.Abs(away) / (away > 0 ? 26 : 9), 0, 1); near *= near; if (near > saw) { saw = near; pan = Clamp((i.X - run.X) / HalfWidth, -1, 1) * 0.6; } continue; }
                if (away < -3 || i.Kind > ItemKind.Climber) continue;
                threats.TryGetValue(i, out var t);
                if (i.Coming)
                {
                    if (t == null || i.Due > t.Left + 0.1) threats[i] = t = new Threat(); double left = t.Left = i.Due / session.Pace; if (left < 0.4 && !t.Called) { t.Called = true; if (i.Kind == ItemKind.Enemy) Effort(FoeKind.Goon, i.X, 0.5); }
                    if (!t.Swung) t.Swung = Ahead(Cue.WindLight, left, dt, 1, i.X - run.X);
                }
                else if (i.Swung > 0 && i.Beaten <= 0 && !i.Past && t == null) { threats[i] = new Threat { Swung = true }; if (Math.Abs(i.X - run.X) < 2.6) { if (i.Kind == ItemKind.Climber) Say(Cue.MinionHiss, 0, i.X); else Say(Cue.WindLight, -2, i.X - run.X, -2); } }
                else if (i.Kind == ItemKind.Lancer && i.Charge == 2 && t == null) { threats[i] = new Threat(); Say(Cue.Charge, 0, i.X); }
            }
            sawNear = saw; if (saw > 0) SawPan = pan;
            if (threats.Count > 12) { foreach (var i in threats.Keys) if (i.Done || i.D < run.D - 4) gone.Add(i); foreach (var i in gone) threats.Remove(i); gone.Clear(); }
        }
        double sawNear;

        // ---------- Once a frame ----------
        double walked, wasX, wasZ; Run was; int foot;

        /// <summary>Once a frame, after the session's. Now: the sound card's clock. Going: 0 to 1 while he runs into the gate on the menu. Ready: whether a song is loaded.</summary>
        public void Frame(double dt, double going, double now, Func<Song, bool> ready)
        {
            clock += dt; var run = session.Run; var f = run?.Fight; bool live = session.Page == Page.Playing && !session.Paused, moving = live && run.Active;
            if (run != was) { was = run; seen = null; threat = null; threats.Clear(); foot = (int)Math.Floor(session.Look.Steps * 2); }
            if (moving)
            {
                int feet = (int)Math.Floor(session.Look.Steps * 2); if (feet != foot) { foot = feet; Say(Cue.Step, Clamp((run.Speed - 16) * 0.25, -3, 1.5), feet % 2 == 0 ? 0.5 : -0.5); }
                if (f == null) { seen = null; threat = null; Watch(run, dt); } else { sawNear = 0; if (f.Done == 0) { Watch(f, dt); Walk(f); } }
            }
            else sawNear = 0;
            Screens(going);
            Levels(run, f, live, going, dt); Conduct(run, f, going, now, dt, ready);
        }

        // The brute and the king are heavy enough to hear as they move. The king you can also hear breathe
        void Walk(Fight f)
        {
            var big = f.Front; if (big == null || big.Dead || big.Kind < FoeKind.Brute) return;
            if (big.Y < 0.05 && big.Thrown <= 0) walked += Math.Min(0.5, Math.Abs(big.X - wasX) + Math.Abs(big.Z - wasZ)); wasX = big.X; wasZ = big.Z;
            if (walked > 1.25) { walked = 0; Say(Cue.GiantStep, big.Kind == FoeKind.King ? 1 : 0, big.X, big.Kind == FoeKind.King ? -1 : 0.5); }
            if (big.Kind == FoeKind.King && (f.Attack == null || f.Attack.Left > 1.2) && clock - last[(int)Cue.KingRoar] > 4) Say(Cue.KingBreath, 0, big.X);
        }

        // ---------- The pages: what changed since the last frame ----------
        int coins, points, gate, count, locked; Weapon weapon; string refused; bool wasGoing; Page page; int moves;
        void Remember() { var s = session.Save; coins = s.Coins; points = s.Points; weapon = s.Weapon; gate = s.Gate; refused = session.Room?.Refused; page = session.Page; locked = session.Locked; moves = s.carried.Count; }

        void Screens(double going)
        {
            var s = session.Save;
            if (going > 0 && !wasGoing) Say(Cue.Portal, skip: 0.35); wasGoing = going > 0; // he is through 0.55 seconds after the tap, as it lets go
            if (session.Paused && session.CountDown != count && session.CountDown > 0) Say(Cue.Count, higher: session.CountDown == 1 ? 3 : 0); count = session.CountDown;
            if (s.Coins < coins) Say(Cue.Buy); else if (s.Coins > coins) Say(Cue.Bank);
            else if (session.Room?.Refused != null && session.Room.Refused != refused || session.Locked >= 0 && session.Locked != locked) Say(Cue.Locked);
            else if (s.Weapon != weapon) Say(s.Weapon == Weapon.Hammer ? Cue.TakeHammer : s.Weapon == Weapon.Hook ? Cue.TakeHook : Cue.TakeSword);
            else if (session.Page == Page.Hunter && page == Page.Hunter && s.Points < points) Say(Cue.Raise);
            else if ((s.Gate != gate || session.Locked < 0 && locked >= 0) && session.Page == Page.Menu || s.carried.Count != moves) Say(Cue.Choose);
            Remember();
        }
        /// <summary>Any button.</summary>
        public void Tapped() => Say(Cue.Tap);

        // ---------- How loud everything is ----------
        void Levels(Run run, Fight f, bool live, double going, double dt)
        {
            duck *= Math.Exp(-dt * 2.3 / duckTime); if (duck > -0.05) duck = 0; var s = session.Save; double sound = s.soundOff ? 0 : 1;
            for (int b = 0; b < Buses.Length; b++) Buses[b] = sound * Cues.Gain(Cues.Master + Cues.Mix[b] + duck * Cues.Gives[b]);
            bool menu = run == null; double fast = live && f == null && run.Active ? Clamp((run.Speed - 9) / 13, 0, 1) : 0;
            Ease(Loop.Hall, live ? f != null ? 0.8 : 1 : menu ? 0.5 : 0.35, 0.5, dt); Ease(Loop.Wind, live && f == null ? (0.15 + 0.85 * fast * fast) * (run.Grounded ? 1 : 1.25) : 0, 0.3, dt); Ease(Loop.Saw, live ? sawNear : 0, 0.08, dt);
            Ease(Loop.Portal, menu ? session.Page == Page.Menu ? 0.8 + going : 0.35 : 0, 0.4, dt); Ease(Loop.Heart, live && run.Active && run.Lives == 1 && run.MaxLives > 1 ? 1 : 0, 0.3, dt);
            for (int l = 0; l < loops.Length; l++) Loops[l] = sound * loops[l] * Cues.Gain(Cues.Master + Cues.LoopMix + duck * Cues.LoopsGive);
            hush = session.Paused ? Math.Max(-10, hush - dt * 50) : Math.Min(0, hush + dt * 25); Music = s.musicOff ? 0 : Cues.Gain(Cues.Master + duck * Cues.MusicGives + hush);
        }
        void Ease(Loop l, double to, double slow, double dt) => loops[(int)l] += (to - loops[(int)l]) * (1 - Math.Exp(-dt / slow));

        // ---------- The music ----------
        double over, drums; // over: seconds since the gate was won or lost
        void Conduct(Run run, Fight f, double going, double now, double dt, Func<Song, bool> ready)
        {
            Song want = Song.Menu; double fade = 1.2, first = 1 - going, second = 0; over = run != null && !run.Active ? over + dt : 0;
            if (run != null && run.Active)
            {
                drums += (Clamp(run.Chain / 14.0, 0, 1) - drums) * (1 - Math.Exp(-dt / 1.5)); // the drums come in with your chain
                if (f != null && f.Boss)
                {
                    bool final = f.Stage >= 2; want = final ? Song.Last : Song.King; fade = 0.25; first = final ? 1 : Cues.Gain(f.Stage == 0 ? -4 : 0); second = Cues.Gain(f.Stage == 0 ? -2.5 : 0); if (f.Done != 0) { want = Song.None; fade = 0.5; }
                }
                else { want = Song.Run; fade = 0.35; first = Cues.Gain(f != null ? -5 : 0); second = f != null ? 1 : Cues.Gain(-9 + 9 * drums); }
            }
            else if (run != null) // let him fall in silence, then say how it ended
            {
                bool won = run.Mode == Mode.Win; double wait = won ? 0.5 : 0.7; first = 1; if (over < wait) { want = Song.None; fade = 0.5; } else if (over < wait + (won ? 9.5 : 7.5)) { want = won ? Song.Win : Song.Lose; fade = 0.03; } else { want = Song.Menu; fade = 3; first = 0.6; }
            }
            if (run == null || !run.Active) drums = 0; Band.Frame(now, dt, want, fade, first, second, ready);
            foreach (var s in Band.Starts) if (s.Song == Song.Last && s.From > 0 && Band.IsOn(Song.King)) Say(Cue.Fight, -3, delay: s.At - now); // a blow on the drums carries one over into the other
        }

        /// <summary>Whether a song is on or may be wanted soon, so it should be loaded.</summary>
        public bool Needs(Song s)
        {
            if (Band.IsOn(s)) return true; var run = session.Run; double far = run != null && run.End > 0 ? run.D / run.End : 0;
            switch (s)
            {
                case Song.Menu: return run == null || !run.Active; case Song.Run: return run == null || !(run.Fight?.Boss ?? false);
                case Song.King: return run != null && run.Active && far > 0.4 && (run.Fight?.Stage ?? 0) < 2; case Song.Last: return run != null && run.Active && far > 0.9;
                case Song.Win: return run != null && (run.Mode == Mode.Win || run.Active && far > 0.9); case Song.Lose: return run != null && run.Mode != Mode.Win; default: return false;
            }
        }
    }
}
