using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>What you hear of whatever happens on the run.</summary>
    sealed class RunSounds
    {
        readonly Ears ears;

        public RunSounds(Ears ears) => this.ears = ears;

        public void Hear(Run run, GameEvent e)
        {
            switch (e.Kind)
            {
                case EventKind.Jump:
                    ears.Say(Cues.Jump);
                    if (ears.Chance(0.25))
                        ears.Say(Cues.HeroEffort);
                    break;
                case EventKind.Slide:
                    ears.Say(Cues.Slide);
                    break;
                case EventKind.Wall:
                    ears.Say(Cues.Wall, x: run.You.X);
                    break;
                case EventKind.Kick:
                    ears.Say(Cues.Kick, x: run.You.X);
                    break;
                case EventKind.Land:
                    if (e.Y < -3)
                        ears.Say(Cues.Land, Clamp(-9 + -e.Y * 0.55, -9, 1.5));
                    break;
                case EventKind.Cut:
                    ears.Say(WeaponSound.Of(run.Gear.Weapon).Swing, -4, e.X);
                    e.Mob.Dies(ears, e.X);
                    break;
                case EventKind.Drop:
                    ears.Say(Cues.ChainLost);
                    break;
                case EventKind.Aim:
                    e.Mob.Aims(ears);
                    break;
                case EventKind.Trap:
                    e.Item.Springs(ears);
                    break;
                case EventKind.Power:
                    ears.Say(Cues.Power);
                    break;
                case EventKind.Life:
                    ears.Say(Cues.Life, delay: 0.15);
                    break;
                case EventKind.Hurt:
                    ears.Say(Cues.Struck);
                    if (run.Health.Lives > 0)
                        ears.Say(Cues.HeroHurt, delay: 0.04);
                    break;
                case EventKind.Lose:
                    ears.Say(Cues.Fall, delay: 0.05);
                    break;
            }
        }
    }
}
