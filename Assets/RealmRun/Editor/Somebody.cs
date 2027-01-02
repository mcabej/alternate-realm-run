using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace RealmRun
{
    /// <summary>Anybody there is, for the tools that look at one of them: one of those you can start from, or one of your enemies.</summary>
    sealed class Somebody : IDisposable
    {
        static readonly Rack rack = new Rack();
        readonly Suit suit;
        readonly List<Material> cloth = new List<Material>();

        public readonly string Name;
        public readonly PersonRole Role;

        /// <summary>As it was made, before anybody moves.</summary>
        public readonly GameObject Model;

        public Somebody(string name, Looks looks)
        {
            Name = name;
            Role = Roles.Hero;
            suit = new Suit(looks, rack, null);
            Model = suit.Model;
        }

        public Somebody(PersonRole role)
        {
            Name = role.Name;
            Role = role;
            Model = Resources.Load<GameObject>("Models/" + role.Name);
        }

        public static IEnumerable<PersonRole> Hostile =>
            Realms.All.SelectMany(r => r.Everybody).Select(c => c.Role).OfType<PersonRole>().Distinct();

        public static string Everyone => string.Join(",", Starts.All.Select(s => s.Name));

        /// <summary>name: an enemy, or somebody to start from, whose slides can stand elsewhere, as in Giant:Build=100:Legs=-100.</summary>
        public static Somebody Called(string name)
        {
            string[] said = name.Split(':');
            var start = Starts.All.FirstOrDefault(s => s.Name == said[0]);
            if (start == null)
                return new Somebody(
                    Hostile.FirstOrDefault(r => r.Name == name) ?? throw new ArgumentException("There is nobody called " + name)
                );
            var looks = start.Looks.Copy();
            foreach (string set in said.Skip(1))
            {
                string[] parts = set.Split('=');
                looks[Slides.All.First(s => s.Id == parts[0])] = int.Parse(parts[1], CultureInfo.InvariantCulture);
            }
            return new Somebody(name, looks);
        }

        /// <summary>What he is drawn with in a studio. It is gone when he is.</summary>
        public Material[] Cloth()
        {
            var made = Array.ConvertAll(suit == null ? new[] { Role.Name } : suit.Pictures, Materials.Studio);
            cloth.AddRange(made);
            return made;
        }

        public Puppet Puppet(Material[] cloth, Transform home) =>
            new Puppet(Role, suit == null ? new Doll(Role, cloth, home) : new Doll(suit, cloth, home));

        public void Dispose()
        {
            suit?.Dispose();
            cloth.ForEach(Scrap.Throw);
        }
    }
}
