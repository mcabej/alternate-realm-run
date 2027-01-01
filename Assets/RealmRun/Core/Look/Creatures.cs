namespace RealmRun
{
    /// <summary>Those who turn up in more than one realm. One that lives in a single realm is with its own files.</summary>
    static class Creatures
    {
        public static readonly Creature Blade = new Creature(Roles.Blade),
            Twin = new Creature(Roles.Twin, cues: TwinCues.All),
            Grunt = new Creature(Roles.Grunt, new GruntLook(), guises: new[] { Blade, Twin }),
            Shieldman = new Creature(Roles.Shieldman, new ShieldmanLook()),
            Lancer = new Creature(Roles.Lancer, new LancerLook()),
            Climber = new Creature(Roles.Climber, new ClimberLook()),
            Brute = new Creature(BruteBody.Brute, cues: BruteCues.All),
            King = new Creature(KingBody.King, cues: KingCues.All);
    }
}
