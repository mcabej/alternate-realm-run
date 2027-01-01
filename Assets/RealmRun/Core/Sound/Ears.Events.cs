using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>What just happened, and what it sounds like.</summary>
    public sealed partial class Ears
    {
        // ---------- What just happened ----------
        Cue Swing =>
            session.Run.Gear.Weapon == Weapon.Hammer ? Cues.SwingHammer
            : session.Run.Gear.Weapon == Weapon.Hook ? Cues.SwingHook
            : Cues.SwingSword;

        // a hammer hits lower
        internal double Heft =>
            session.Run.Gear.Weapon == Weapon.Hammer ? -2.5
            : session.Run.Gear.Weapon == Weapon.Hook ? 1
            : 0;

        void Heard(GameEvent e)
        {
            var run = session.Run;
            var f = run.Fight;
            switch (e.Kind)
            {
                // The run
                case EventKind.Jump:
                    Say(Cues.Jump);
                    if (Chance(0.25))
                        Say(Cues.HeroEffort);
                    break;
                case EventKind.Slide:
                    Say(Cues.Slide);
                    break;
                case EventKind.Wall:
                    Say(Cues.Wall, x: run.You.X);
                    break;
                case EventKind.Kick:
                    Say(Cues.Kick, x: run.You.X);
                    break;
                case EventKind.Land:
                    if (e.Y < -3)
                        Say(Cues.Land, Clamp(-9 + -e.Y * 0.55, -9, 1.5));
                    break;
                case EventKind.Cut:
                    CutDown(e, run);
                    break;
                case EventKind.Drop:
                    Say(Cues.ChainLost);
                    break;
                case EventKind.Aim:
                    Say(Cues.BladeEffort, -4);
                    break;
                case EventKind.Power:
                    Say(Cues.Power);
                    break;
                case EventKind.Life:
                    Say(Cues.Life, delay: 0.15);
                    break;
                case EventKind.Hurt:
                    Say(Cues.Struck);
                    if (run.Health.Lives > 0)
                        Say(Cues.HeroHurt, delay: 0.04);
                    break;
                case EventKind.Lose:
                    Say(Cues.Fall, delay: 0.05);
                    break;

                // The fights
                case EventKind.Fight:
                    if (f.Boss != null && f.Boss.Voice.Comes(this))
                        break;
                    Say(Cues.Fight);
                    foreach (var foe in f.Foes)
                        if (foe != f.Boss && foe.Voice.Comes(this))
                            break;
                    break;
                case EventKind.Join:
                    e.Foe.Voice.Joins(this);
                    break;
                case EventKind.Hit:
                    Say(Swing, -5, e.X);
                    double into =
                        e.Flag ? 0
                        : e.Pressed ? -2.5
                        : -99;
                    if (into < -50)
                        Say(Cues.Guard, 0, e.X, Heft);
                    else
                    {
                        Say(Cues.Open, into, e.X, Heft);
                        if (e.Pressed)
                            Say(Cues.Guard, -5, e.X, Heft);
                    }
                    if (e.Flag && Chance(0.4))
                        Hurt(run.Fight?.Lunge?.Foe, -3);
                    break;
                case EventKind.Parry:
                    Hush = true;
                    Say(e.Flag ? Cues.ParryPerfect : Cues.Parry, 0, e.X);
                    if (e.Far)
                        Say(Cues.Wave, -3, skip: 0.35);
                    break;
                case EventKind.Clash:
                    Say(Cues.Clash, 0, e.X);
                    e.Foe?.Voice.Strains(this, e.X); // nobody in a duel on the run
                    break;
                case EventKind.Dodge:
                    Say(Cues.Dodge);
                    break;
                case EventKind.Early:
                case EventKind.Late:
                case EventKind.Missed:
                    Say(Cues.Miss);
                    break;
                case EventKind.Break:
                    Hush = true;
                    Say(Cues.Break, Together(Cues.ParryPerfect) || Together(Cues.Parry) ? -5 : 0, e.X);
                    if (f?.Combo != null)
                        Hurt(f.Combo.Foe, 0);
                    break;
                case EventKind.Slash:
                    Say(
                        Cues.Slash,
                        -1,
                        e.Way == 'r' ? 1
                            : e.Way == 'l' ? -1
                            : 0,
                        Heft
                    );
                    if (e.Flag)
                        Say(Cues.Beat);
                    break;
                case EventKind.Combo:
                    if (e.Combo == null)
                    {
                        Say(Cues.Miss);
                        break;
                    }
                    Say(e.Flag ? Cues.ComboSharp : Cues.Combo, -1, e.X, Heft / 2);
                    if (f != null)
                        Hurt(f.Foes.Find(o => !o.Dead && o.X == e.X && o.Z == e.Z), 0);
                    break;
                case EventKind.Stage:
                    e.Foe.Voice.Rages(this);
                    break;
                case EventKind.Kill:
                    e.Foe.Voice.Dies(this, e.X);
                    break;
            }
        }

        // The crowd. Several a second when it goes well, so only some of them cry out
        void CutDown(GameEvent e, Run run)
        {
            Say(Swing, -4, e.X);
            switch (e.Mob)
            {
                case Shieldman _:
                    Say(Cues.CutPlate, 0, e.X, Heft);
                    Say(Cues.Bones, 0, e.X, delay: 0.03);
                    break;
                case Lancer _:
                    Say(Cues.CutPlate, 1, e.X, Heft - 1);
                    Say(Cues.BladeDie, -1, e.X, 1, 0.03);
                    break;
                case Climber _:
                    Say(Cues.Cut, 0, e.X, Heft + 1.5);
                    Say(Cues.MinionDie, 0, e.X, delay: 0.02);
                    break;
                default:
                    Say(Cues.Cut, 0, e.X, Heft);
                    if (Chance(0.55))
                        Say(Cues.GruntDie, 0, e.X, delay: 0.02);
                    break;
            }
        }

        void Hurt(Foe foe, double louder)
        {
            if (foe != null && !foe.Dead)
                foe.Voice.Hurts(this, foe.X, louder);
        }
    }
}
