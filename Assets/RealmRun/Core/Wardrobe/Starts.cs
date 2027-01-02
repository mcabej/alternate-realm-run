using System.Collections.Generic;
using System.Linq;

namespace RealmRun
{
    /// <summary>Those you can start from. The first is who you are until you look in the mirror.</summary>
    public static class Starts
    {
        public static readonly Start Hunter = new Start(
            "Hunter",
            "Keen Clear FringeWild BackWild Coat",
            "Frame=-60 Mood=-30",
            (Dyes.Skin, 0xfbe3d6),
            (Dyes.Hair, 0x17151d),
            (Dyes.Tips, 0x17151d),
            (Dyes.Brows, 0x17151d),
            (Dyes.EyeLeft, 0x3aa0ff),
            (Dyes.EyeRight, 0x3aa0ff),
            (Dyes.Cloth, 0x17161c),
            (Dyes.Under, 0x33343f),
            (Dyes.Leather, 0x4a3022),
            (Dyes.Metal, 0x565e70),
            (Dyes.Trim, 0x5ae0ff),
            (Dyes.Over, 0xb0303a),
            (Dyes.Lining, 0x2c4f9a)
        );

        public static readonly Start Ivory = new Start(
            "Ivory",
            "Soft Clear FringeSplit BackTail Coat",
            "Frame=100 Mood=-30 EyeTilt=30 EyeSize=-10",
            (Dyes.Skin, 0xfdebe2),
            (Dyes.Hair, 0x17151d),
            (Dyes.Tips, 0x2b2230),
            (Dyes.Brows, 0x17151d),
            (Dyes.EyeLeft, 0xffb43c),
            (Dyes.EyeRight, 0xffb43c),
            (Dyes.Cloth, 0xe4e2dc),
            (Dyes.Under, 0x17161c),
            (Dyes.Leather, 0x4a3022),
            (Dyes.Metal, 0xb58c45),
            (Dyes.Trim, 0xffc65c),
            (Dyes.Over, 0x6e1620),
            (Dyes.Lining, 0x6e1620)
        );

        public static readonly Start Knight = new Start(
            "Knight",
            "Soft Clear FringeCut BackBob Plate Cape",
            "Frame=100 Build=20 Mood=-20 EyeSize=-10",
            (Dyes.Skin, 0xf0d2bc),
            (Dyes.Hair, 0x9a3a1c),
            (Dyes.Tips, 0xc8502a),
            (Dyes.Brows, 0x5a3a28),
            (Dyes.EyeLeft, 0x4fc08a),
            (Dyes.EyeRight, 0x4fc08a),
            (Dyes.Cloth, 0x1d2c52),
            (Dyes.Under, 0x2c4f9a),
            (Dyes.Leather, 0x1d2c52),
            (Dyes.Metal, 0xd4d8e4),
            (Dyes.Trim, 0xffc65c),
            (Dyes.Over, 0x2c4f9a)
        );

        public static readonly Start Giant = new Start(
            "Giant",
            "Keen Clear NoFringe BackCrop BeardFull Iron",
            "Frame=-100 Build=90 Shoulders=50 Jaw=60 Chin=40 Mood=-30 EyeSize=-35",
            (Dyes.Skin, 0x9a6a4c),
            (Dyes.Hair, 0xb9c0cc),
            (Dyes.Tips, 0xf2f4fb),
            (Dyes.Brows, 0xb9c0cc),
            (Dyes.EyeLeft, 0xffb43c),
            (Dyes.EyeRight, 0xffb43c),
            (Dyes.Cloth, 0x17161c),
            (Dyes.Under, 0x33343f),
            (Dyes.Leather, 0x17161c),
            (Dyes.Metal, 0x2a2c36),
            (Dyes.Trim, 0xffc65c),
            (Dyes.Over, 0x17161c)
        );

        public static readonly Start Frost = new Start(
            "Frost",
            "Keen Slit FringeSwept BackShort Ribbed Scarf",
            "Frame=-70 Height=10 Build=-40 Mood=-30 EyeSize=-10",
            (Dyes.Skin, 0xfdebe2),
            (Dyes.Hair, 0x9aa4cc),
            (Dyes.Tips, 0xf2f4fb),
            (Dyes.Brows, 0x9aa4cc),
            (Dyes.EyeLeft, 0x8f7bff),
            (Dyes.EyeRight, 0x8f7bff),
            (Dyes.Cloth, 0x17161c),
            (Dyes.Under, 0x1d2c52),
            (Dyes.Leather, 0x17161c),
            (Dyes.Metal, 0xd4d8e4),
            (Dyes.Trim, 0x8f7bff),
            (Dyes.Over, 0x7a4ac0)
        );

        public static readonly Start Ember = new Start(
            "Ember",
            "Keen Clear FringeWild BackWild Hoodie",
            "Frame=-70 EyeSize=-10 Mood=10",
            (Dyes.Skin, 0xd2a17e),
            (Dyes.Hair, 0x38241c),
            (Dyes.Tips, 0x7d5233),
            (Dyes.Brows, 0x38241c),
            (Dyes.EyeLeft, 0xff8a3c),
            (Dyes.EyeRight, 0xff8a3c),
            (Dyes.Cloth, 0xb0303a),
            (Dyes.Under, 0x33343f),
            (Dyes.Leather, 0x4a3022),
            (Dyes.Metal, 0x565e70),
            (Dyes.Trim, 0xff8a3c),
            (Dyes.Over, 0x17161c)
        );

        public static readonly Start Night = new Start(
            "Night",
            "Soft Clear FringeSide BackLong Gown",
            "Frame=100 Height=5 Legs=10 Mood=-20",
            (Dyes.Skin, 0xfdebe2),
            (Dyes.Hair, 0x8a5fd0),
            (Dyes.Tips, 0xf2f4fb),
            (Dyes.Brows, 0x8a5fd0),
            (Dyes.EyeLeft, 0x8f7bff),
            (Dyes.EyeRight, 0x8f7bff),
            (Dyes.Cloth, 0x3a2260),
            (Dyes.Under, 0x1d2c52),
            (Dyes.Leather, 0x17161c),
            (Dyes.Metal, 0x4a5f92),
            (Dyes.Trim, 0x8f7bff),
            (Dyes.Over, 0x3a2260)
        );

        public static readonly Start Dawn = new Start(
            "Dawn",
            "Soft Clear FringeSwept BackLong Ribbed",
            "Frame=100 Height=20 Legs=20 Mood=20",
            (Dyes.Skin, 0xb98260),
            (Dyes.Hair, 0xeed59a),
            (Dyes.Tips, 0xe0708f),
            (Dyes.Brows, 0xa8764a),
            (Dyes.EyeLeft, 0x35d0c8),
            (Dyes.EyeRight, 0x35d0c8),
            (Dyes.Cloth, 0xe4e2dc),
            (Dyes.Under, 0x6e1620),
            (Dyes.Leather, 0x17161c),
            (Dyes.Metal, 0xe0b85a),
            (Dyes.Trim, 0xff6ab8),
            (Dyes.Over, 0xe4e2dc)
        );

        public static readonly IReadOnlyList<Start> Women = new[] { Ivory, Knight, Night, Dawn },
            Men = new[] { Hunter, Frost, Ember, Giant },
            All = Men.Concat(Women).ToArray();
    }
}
