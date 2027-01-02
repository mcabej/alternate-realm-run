using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RealmRun
{
    /// <summary>Anybody there is, for the tools that look at one of them: one of those you can start from, or one of your enemies.</summary>
    sealed class Somebody
    {
        static readonly Rack rack = new Rack();
        readonly Suit suit;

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

        public static Somebody Called(string name)
        {
            var start = Starts.All.FirstOrDefault(s => s.Name == name);
            return start != null
                ? new Somebody(name, start.Looks)
                : new Somebody(
                    Hostile.FirstOrDefault(r => r.Name == name) ?? throw new ArgumentException("There is nobody called " + name)
                );
        }

        /// <summary>What he is drawn with in a studio: the light of the game without its mist and its torches.</summary>
        public Material[] Cloth() =>
            Array.ConvertAll(
                suit == null ? new[] { Role.Name } : suit.Pictures,
                picture =>
                {
                    var m = new Material(Resources.Load<Material>("Figure"))
                    {
                        mainTexture = Resources.Load<Texture2D>("Textures/" + picture),
                        enableInstancing = false,
                    };
                    m.SetColor("_Shade", new Color(0.96f, 0.98f, 1.08f));
                    m.SetFloat("_Fire", 0.45f);
                    m.SetVector("_FogRange", new Vector4(900, 1000));
                    m.SetVector("_Torch", new Vector4(50, 50, 10));
                    return m;
                }
            );

        public Puppet Puppet(Material[] cloth, Transform home) =>
            new Puppet(Role, suit == null ? new Doll(Role, cloth, home) : new Doll(suit, cloth, home));
    }
}
