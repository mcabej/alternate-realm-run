namespace RealmRun
{
    /// <summary>Those who turn up in more than one kind of place. Anybody else is with his own kind.</summary>
    static class Creatures
    {
        public static readonly Creature Grunt = new Creature(Roles.Grunt, new GruntLook()),
            Shieldman = new Creature(Roles.Shieldman, new ShieldmanLook()),
            Lancer = new Creature(Roles.Lancer, new LancerLook()),
            Climber = new Creature(Roles.Climber, new ClimberLook()),
            Blade = new Creature(Roles.Blade),
            Twin = new Creature(Roles.Twin, cues: TwinCues.All),
            Brute = new Creature(BruteBody.Brute, cues: BruteCues.All),
            King = new Creature(KingBody.King, cues: KingCues.All);
    }
}
