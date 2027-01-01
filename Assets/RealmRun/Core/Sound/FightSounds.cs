namespace RealmRun
{
    /// <summary>What you hear as blades meet, in a fight or in a duel on the run.</summary>
    sealed class FightSounds
    {
        readonly Ears ears;

        public FightSounds(Ears ears) => this.ears = ears;

        public void Hear(Run run, GameEvent e)
        {
            var fight = run.Fight; // null in a duel on the run
            var weapon = WeaponSound.Of(run.Gear.Weapon);
            switch (e.Kind)
            {
                case EventKind.Fight:
                    Begin(fight);
                    break;
                case EventKind.Join:
                    e.Foe.Voice.Joins(ears);
                    break;
                case EventKind.Hit:
                    ears.Say(weapon.Swing, -5, e.X);
                    Hit(e, weapon.Heft);
                    if (e.Flag && ears.Chance(0.4))
                        Hurt(fight?.Lunge?.Foe, -3);
                    break;
                case EventKind.Parry:
                    ears.Hush = true;
                    ears.Say(e.Flag ? Cues.ParryPerfect : Cues.Parry, 0, e.X);
                    if (e.Far)
                        ears.Say(Cues.Wave, -3, skip: 0.35);
                    break;
                case EventKind.Clash:
                    ears.Say(Cues.Clash, 0, e.X);
                    e.Foe?.Voice.Strains(ears, e.X); // nobody in a duel on the run
                    break;
                case EventKind.Dodge:
                    ears.Say(Cues.Dodge);
                    break;
                case EventKind.Early:
                case EventKind.Late:
                case EventKind.Missed:
                    ears.Say(Cues.Miss);
                    break;
                case EventKind.Break:
                    ears.Hush = true;
                    ears.Say(Cues.Break, WithThis(Cues.ParryPerfect) || WithThis(Cues.Parry) ? -5 : 0, e.X);
                    Hurt(fight?.Combo?.Foe, 0);
                    break;
                case EventKind.Slash:
                    ears.Say(
                        Cues.Slash,
                        -1,
                        e.Way == 'r' ? 1
                            : e.Way == 'l' ? -1
                            : 0,
                        weapon.Heft
                    );
                    if (e.Flag)
                        ears.Say(Cues.Beat);
                    break;
                case EventKind.Combo:
                    if (e.Combo == null)
                    {
                        ears.Say(Cues.Miss);
                        break;
                    }
                    ears.Say(e.Flag ? Cues.ComboSharp : Cues.Combo, -1, e.X, weapon.Heft / 2);
                    Hurt(fight?.Foes.Find(o => !o.Dead && o.X == e.X && o.Z == e.Z), 0);
                    break;
                case EventKind.Stage:
                    e.Foe.Voice.Rages(ears);
                    break;
                case EventKind.Kill:
                    e.Foe.Voice.Dies(ears, e.X);
                    break;
            }
        }

        // The first of them who has something to say is the only one who says it
        void Begin(Fight fight)
        {
            if (fight.Boss != null && fight.Boss.Voice.Comes(ears))
                return;
            ears.Say(Cues.Fight);
            foreach (var foe in fight.Foes)
                if (foe != fight.Boss && foe.Voice.Comes(ears))
                    return;
        }

        void Hit(GameEvent e, double higher)
        {
            bool open = e.Flag;
            if (open || e.Pressed)
                ears.Say(Cues.Open, open ? 0 : -2.5, e.X, higher);
            if (e.Pressed)
                ears.Say(Cues.Guard, -5, e.X, higher);
            else if (!open)
                ears.Say(Cues.Guard, 0, e.X, higher);
        }

        void Hurt(Foe foe, double louder)
        {
            if (foe != null && !foe.Dead)
                foe.Voice.Hurts(ears, foe.X, louder);
        }

        // Two big ones at once are louder than either was meant to be
        bool WithThis(Cue other) => ears.Lately(other, 0.05);
    }
}
