using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>What just happened, and what it sounds like.</summary>
    public sealed partial class Ears
    {
        // ---------- What just happened ----------
        Cue Swing =>
            session.Run.Gear.Weapon == Weapon.Hammer ? Cue.SwingHammer
            : session.Run.Gear.Weapon == Weapon.Hook ? Cue.SwingHook
            : Cue.SwingSword;

        // a hammer hits lower
        double Heft =>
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
                    Say(Cue.Jump);
                    if (Chance(0.25))
                        Say(Cue.HeroEffort);
                    break;
                case EventKind.Slide:
                    Say(Cue.Slide);
                    break;
                case EventKind.Wall:
                    Say(Cue.Wall, x: run.You.X);
                    break;
                case EventKind.Kick:
                    Say(Cue.Kick, x: run.You.X);
                    break;
                case EventKind.Land:
                    if (e.Y < -3)
                        Say(Cue.Land, Clamp(-9 + -e.Y * 0.55, -9, 1.5));
                    break;
                case EventKind.Cut:
                    CutDown(e, run);
                    break;
                case EventKind.Drop:
                    Say(Cue.ChainLost);
                    break;
                case EventKind.Aim:
                    Say(Cue.BladeEffort, -4);
                    break;
                case EventKind.Power:
                    Say(Cue.Power);
                    break;
                case EventKind.Life:
                    Say(Cue.Life, delay: 0.15);
                    break;
                case EventKind.Hurt:
                    Say(Cue.Struck);
                    if (run.Health.Lives > 0)
                        Say(Cue.HeroHurt, delay: 0.04);
                    break;
                case EventKind.Lose:
                    Say(Cue.Fall, delay: 0.05);
                    break;

                // The fights
                case EventKind.Fight:
                    if (e.Flag)
                    {
                        Say(Cue.KingComes);
                        Say(Cue.KingRoar, delay: 0.5);
                    }
                    else
                    {
                        Say(Cue.Fight);
                        if (run.Fight.Foes.Exists(o => o.Kind == FoeKind.Brute))
                            Say(Cue.BruteEffort, 1, delay: 0.45);
                    }
                    break;
                case EventKind.Join:
                    Say(Cue.MinionHiss, -4);
                    break;
                case EventKind.Hit:
                    Say(Swing, -5, e.X);
                    double into =
                        e.Flag ? 0
                        : e.Pressed ? -2.5
                        : -99;
                    if (into < -50)
                        Say(Cue.Guard, 0, e.X, Heft);
                    else
                    {
                        Say(Cue.Open, into, e.X, Heft);
                        if (e.Pressed)
                            Say(Cue.Guard, -5, e.X, Heft);
                    }
                    if (e.Flag && Chance(0.4))
                        Hurt(run.Fight?.Lunge?.Foe, -3);
                    break;
                case EventKind.Parry:
                    Hush = true;
                    Say(e.Flag ? Cue.ParryPerfect : Cue.Parry, 0, e.X);
                    if (e.Far)
                        Say(Cue.Wave, -3, skip: 0.35);
                    break;
                case EventKind.Clash:
                    Say(Cue.Clash, 0, e.X);
                    if (f != null)
                        Effort(e.Foe, e.X, 1);
                    break;
                case EventKind.Dodge:
                    Say(Cue.Dodge);
                    break;
                case EventKind.Early:
                case EventKind.Late:
                case EventKind.Missed:
                    Say(Cue.Miss);
                    break;
                case EventKind.Break:
                    Hush = true;
                    Say(Cue.Break, Together(Cue.ParryPerfect) || Together(Cue.Parry) ? -5 : 0, e.X);
                    if (f?.Combo != null)
                        Hurt(f.Combo.Foe, 0);
                    break;
                case EventKind.Slash:
                    Say(
                        Cue.Slash,
                        -1,
                        e.Way == 'r' ? 1
                            : e.Way == 'l' ? -1
                            : 0,
                        Heft
                    );
                    if (e.Flag)
                        Say(Cue.Beat);
                    break;
                case EventKind.Combo:
                    if (e.Combo == null)
                    {
                        Say(Cue.Miss);
                        break;
                    }
                    Say(e.Flag ? Cue.ComboSharp : Cue.Combo, -1, e.X, Heft / 2);
                    if (f != null)
                        Hurt(f.Foes.Find(o => !o.Dead && o.X == e.X && o.Z == e.Z), 0);
                    break;
                case EventKind.Stage:
                    Say(Cue.KingRoar, delay: 0.3);
                    break;
                case EventKind.Kill:
                    Died(e);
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
                    Say(Cue.CutPlate, 0, e.X, Heft);
                    Say(Cue.Bones, 0, e.X, delay: 0.03);
                    break;
                case Lancer _:
                    Say(Cue.CutPlate, 1, e.X, Heft - 1);
                    Say(Cue.BladeDie, -1, e.X, 1, 0.03);
                    break;
                case Climber _:
                    Say(Cue.Cut, 0, e.X, Heft + 1.5);
                    Say(Cue.MinionDie, 0, e.X, delay: 0.02);
                    break;
                default:
                    Say(Cue.Cut, 0, e.X, Heft);
                    if (Chance(0.55))
                        Say(Cue.GruntDie, 0, e.X, delay: 0.02);
                    break;
            }
        }

        void Died(GameEvent e)
        {
            switch (e.Foe)
            {
                case FoeKind.Goon:
                    Say(Cue.Cut, 1, e.X, Heft);
                    Say(Cue.GruntDie, 2, e.X, delay: 0.03);
                    break;
                case FoeKind.Blade:
                    Say(Cue.BladeDie, 1, e.X, delay: 0.05);
                    break;
                case FoeKind.Twin:
                    Say(Cue.TwinDie, 1, e.X, delay: 0.05);
                    break;
                case FoeKind.Brute:
                    Say(Cue.BruteDie, 0, e.X, delay: 0.08);
                    break;
                case FoeKind.King:
                    Hush = true;
                    Say(Cue.KingDie, delay: 0.1);
                    break;
            }
        }

        // The big two have one throat each: no grunt over a cry, and nothing over a roar
        bool Busy(FoeKind foe, bool cry) =>
            foe == FoeKind.King
                ? clock - last[(int)Cue.KingRoar] < 1 || !cry && clock - last[(int)Cue.KingHurt] < 0.5
                : foe == FoeKind.Brute && !cry && clock - last[(int)Cue.BruteHurt] < 0.5;

        void Hurt(Foe foe, double louder)
        {
            if (foe == null || foe.Dead || Busy(foe.Kind, true))
                return;
            if (foe.Kind == FoeKind.Brute)
                Say(Cue.BruteHurt, louder, foe.X);
            else if (foe.Kind == FoeKind.King)
                Say(Cue.KingHurt, louder, foe.X);
            else if (foe.Kind == FoeKind.Blade)
                Say(Cue.BladeEffort, louder, foe.X, 1);
        }

        void Effort(FoeKind foe, double x, double often)
        {
            if (Busy(foe, false))
                return;
            switch (foe)
            {
                case FoeKind.Goon:
                    if (Chance(0.4 * often))
                        Say(Cue.GruntEffort, 0, x);
                    break;
                case FoeKind.Blade:
                    if (Chance(0.7 * often))
                        Say(Cue.BladeEffort, 0, x);
                    break;
                case FoeKind.Twin:
                    if (Chance(0.6 * often))
                        Say(Cue.TwinEffort, 0, x);
                    break;
                case FoeKind.Brute:
                    if (Chance(0.8 * often))
                        Say(Cue.BruteEffort, 0, x);
                    break;
                case FoeKind.King:
                    if (Chance(0.75 * often))
                        Say(Cue.KingEffort, 0, x);
                    break;
            }
        }
    }
}
