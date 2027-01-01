namespace RealmRun
{
    /// <summary>The hero, and those who turn up in more than one kind of place. Anybody else is with his own kind.</summary>
    public static class Roles
    {
        public static readonly Role Hero = Role.Hero("Hero"),
            Grunt = Role.Enemy("Grunt", 8),
            Shieldman = Role.Enemy("Shieldman", 2),
            Lancer = Role.Enemy("Lancer", 2),
            Climber = Role.Enemy("Climber", 2),
            Blade = Role.Enemy("Blade", 4),
            Twin = Role.Enemy("Twin", 3);
    }
}
