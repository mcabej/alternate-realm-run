namespace RealmRun
{
    /// <summary>The hero, and those who turn up in more than one kind of place. Anybody else is with his own kind.</summary>
    public static class Roles
    {
        public static readonly PersonRole Hero = new PersonRole("Hero", 1, Finish.Ice, null, face: 0.52),
            Grunt = new PersonRole("Grunt", 8),
            Shieldman = new PersonRole("Shieldman", 2),
            Lancer = new PersonRole("Lancer", 2),
            Climber = new PersonRole("Climber", 2),
            Blade = new PersonRole("Blade", 4),
            Twin = new PersonRole("Twin", 3);
    }
}
